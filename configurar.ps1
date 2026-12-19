# Configura o ThunderPets depois de um clone.
# Grava porta, credenciais do MySQL e chaves das APIs somente no user-secrets
# desta maquina. Nao altera o servidor MySQL, nao cria banco e nao apaga dados.
#
# Uso:
#   powershell -ExecutionPolicy Bypass -File .\configurar.ps1
#   powershell -ExecutionPolicy Bypass -File .\configurar.ps1 -Porta 3306
#   powershell -ExecutionPolicy Bypass -File .\configurar.ps1 -Porta 3309
#   powershell -ExecutionPolicy Bypass -File .\configurar.ps1 -Ajuda

[CmdletBinding()]
param(
    [ValidateSet(0, 3306, 3309)]
    [int]$Porta = 0,
    [string]$Servidor = "127.0.0.1",
    [string]$Banco = "pets_db",
    [string]$Usuario = "",
    [switch]$Ajuda
)

$ErrorActionPreference = "Stop"

function Mostrar-Ajuda {
    Write-Output "ThunderPets - configuracao inicial desta maquina"
    Write-Output ""
    Write-Output "Este script pergunta a porta do MySQL, as credenciais locais e as chaves"
    Write-Output "TheDogAPI e TheCatAPI. Os valores ficam no user-secrets do projeto"
    Write-Output "PetsAPI, fora do Git. Cada computador guarda a propria configuracao."
    Write-Output ""
    Write-Output "Portas:"
    Write-Output "  3306  computador pessoal (sugestao padrao)"
    Write-Output "  3309  laboratorio SENAI"
    Write-Output ""
    Write-Output "O script nao muda a porta do MySQL, nao cria outro banco, nao roda"
    Write-Output "migration e nao apaga registros. Se pets_db ja tiver dados, eles permanecem."
    Write-Output ""
    Write-Output "Exemplos:"
    Write-Output "  powershell -ExecutionPolicy Bypass -File .\configurar.ps1"
    Write-Output "  powershell -ExecutionPolicy Bypass -File .\configurar.ps1 -Porta 3306"
    Write-Output "  powershell -ExecutionPolicy Bypass -File .\configurar.ps1 -Porta 3309"
}

function Porta-Aberta([string]$HostName, [int]$Numero) {
    $cliente = New-Object System.Net.Sockets.TcpClient
    try {
        $tarefa = $cliente.ConnectAsync($HostName, $Numero)
        if (-not $tarefa.Wait(800)) { return $false }
        return $cliente.Connected
    }
    catch { return $false }
    finally { $cliente.Dispose() }
}

function Ler-TextoProtegido([string]$Rotulo) {
    $seguro = Read-Host $Rotulo -AsSecureString
    $ponteiro = [Runtime.InteropServices.Marshal]::SecureStringToBSTR($seguro)
    try {
        return [Runtime.InteropServices.Marshal]::PtrToStringBSTR($ponteiro)
    }
    finally {
        [Runtime.InteropServices.Marshal]::ZeroFreeBSTR($ponteiro)
    }
}

function Escape-ValorConexao([string]$Valor) {
    if ($null -eq $Valor) { return "" }
    if ($Valor -match '[;="]') {
        return '"' + ($Valor.Replace('"', '""')) + '"'
    }
    return $Valor
}

function Find-Mysql {
    $comando = Get-Command mysql.exe -ErrorAction SilentlyContinue
    if ($comando) { return $comando.Source }
    foreach ($pasta in @("C:\Program Files\MySQL", "C:\Program Files (x86)\MySQL")) {
        if (-not (Test-Path $pasta)) { continue }
        $achado = Get-ChildItem $pasta -Filter mysql.exe -Recurse -ErrorAction SilentlyContinue | Select-Object -First 1
        if ($achado) { return $achado.FullName }
    }
    return $null
}

function Invoke-MysqlLeitura {
    param(
        [string]$Exe,
        [string]$HostName,
        [int]$NumeroPorta,
        [string]$NomeUsuario,
        [string]$Senha,
        [string]$NomeBanco,
        [string]$Comando
    )
    $env:MYSQL_PWD = $Senha
    try {
        $argumentos = @(
            "--protocol=TCP",
            "-h", $HostName,
            "-P", "$NumeroPorta",
            "-u", $NomeUsuario,
            "--batch",
            "--skip-column-names"
        )
        if ($NomeBanco) { $argumentos += $NomeBanco }
        $argumentos += @("-e", $Comando)
        $saida = & $Exe @argumentos 2>$null
        if ($LASTEXITCODE -ne 0) { return $null }
        return $saida
    }
    finally {
        Remove-Item Env:MYSQL_PWD -ErrorAction SilentlyContinue
    }
}

function Nomes-UserSecrets([string]$Projeto) {
    $nomes = @()
    $linhas = & dotnet user-secrets list --project $Projeto 2>$null
    if ($LASTEXITCODE -ne 0) { return $nomes }
    foreach ($linha in @($linhas)) {
        if ("$linha" -match '^([^=]+)=') {
            $nomes += $matches[1].Trim()
        }
    }
    return $nomes
}

function Tem-UserSecret([string[]]$Nomes, [string]$Chave) {
    return @($Nomes | Where-Object { $_ -eq $Chave }).Count -gt 0
}

function Gravar-UserSecret([string]$Projeto, [string]$Chave, [string]$Valor) {
    & dotnet user-secrets set $Chave $Valor --project $Projeto | Out-Null
    if ($LASTEXITCODE -ne 0) {
        throw "Nao foi possivel gravar $Chave no user-secrets."
    }
}

if ($Ajuda -or $args -contains "-?" -or $args -contains "/?") {
    Mostrar-Ajuda
    exit 0
}

$raiz = $PSScriptRoot
$projeto = Join-Path $raiz "PetsAPI\PetsAPI.csproj"
if (-not (Test-Path -LiteralPath $projeto)) {
    Write-Error "PetsAPI\PetsAPI.csproj nao foi encontrado. Execute o script na raiz do repositorio."
    exit 1
}

$dotnet = Get-Command dotnet -ErrorAction SilentlyContinue
if (-not $dotnet) {
    Write-Error "dotnet nao foi encontrado. Instale o SDK do .NET e tente de novo."
    exit 1
}

Write-Output "ThunderPets - configuracao inicial desta maquina"
Write-Output "Os valores digitados ficam so no user-secrets local. Nada sera gravado no Git."
Write-Output "O MySQL, o banco pets_db e os registros existentes nao serao alterados."
Write-Output ""

if ($Porta -eq 0) {
    Write-Output "Escolha a porta do MySQL ja instalado nesta maquina."
    Write-Output "  3306 = computador pessoal (padrao)"
    Write-Output "  3309 = SENAI"
    $escolha = Read-Host "Porta [3306]"
    if ([string]::IsNullOrWhiteSpace($escolha)) {
        $Porta = 3306
    }
    elseif ($escolha -eq "3306" -or $escolha -eq "3309") {
        $Porta = [int]$escolha
    }
    else {
        Write-Error "Selecione a porta 3306 ou 3309. Nada foi gravado."
        exit 1
    }
}

if ($Porta -ne 3306 -and $Porta -ne 3309) {
    Write-Error "Selecione a porta 3306 ou 3309. Nada foi gravado."
    exit 1
}

$servidorInformado = Read-Host "Servidor MySQL [$Servidor]"
if (-not [string]::IsNullOrWhiteSpace($servidorInformado)) {
    $Servidor = $servidorInformado.Trim()
}

$bancoInformado = Read-Host "Banco [$Banco]"
if (-not [string]::IsNullOrWhiteSpace($bancoInformado)) {
    $Banco = $bancoInformado.Trim()
}

if ($Banco -ne "pets_db") {
    Write-Error "Este projeto usa somente o banco pets_db. Nada foi gravado."
    exit 1
}

if ([string]::IsNullOrWhiteSpace($Usuario)) {
    $Usuario = Read-Host "Usuario do MySQL"
}
else {
    $usuarioInformado = Read-Host "Usuario do MySQL [$Usuario]"
    if (-not [string]::IsNullOrWhiteSpace($usuarioInformado)) {
        $Usuario = $usuarioInformado.Trim()
    }
}

if ([string]::IsNullOrWhiteSpace($Usuario)) {
    Write-Error "Informe o usuario do MySQL. Nada foi gravado."
    exit 1
}

$senha = Ler-TextoProtegido "Senha do MySQL"
if ([string]::IsNullOrEmpty($senha)) {
    Write-Error "Informe a senha do MySQL. Nada foi gravado."
    exit 1
}

Write-Output ""
Write-Output "Testando TCP em ${Servidor}:${Porta}..."
$portaRespondeu = Porta-Aberta $Servidor $Porta
if ($portaRespondeu) {
    Write-Output "A porta $Porta respondeu."
}
else {
    Write-Output "Aviso: nada respondeu em ${Servidor}:${Porta}. A configuracao ainda pode ser gravada."
}

$mysql = Find-Mysql
if ($mysql -and $portaRespondeu) {
    $existe = Invoke-MysqlLeitura -Exe $mysql -HostName $Servidor -NumeroPorta $Porta -NomeUsuario $Usuario -Senha $senha -NomeBanco "" -Comando "SELECT COUNT(*) FROM information_schema.schemata WHERE schema_name = 'pets_db';"
    if ($null -eq $existe) {
        Write-Output "Aviso: nao foi possivel autenticar no MySQL com o usuario informado. A connection string ainda sera gravada."
    }
    elseif ("$existe".Trim() -ne "1") {
        Write-Output "Aviso: o banco pets_db nao foi encontrado nesta porta. O script nao cria banco."
    }
    else {
        $tabela = Invoke-MysqlLeitura -Exe $mysql -HostName $Servidor -NumeroPorta $Porta -NomeUsuario $Usuario -Senha $senha -NomeBanco "pets_db" -Comando "SELECT COUNT(*) FROM information_schema.tables WHERE table_schema = 'pets_db' AND table_name = 'Usuarios';"
        if ("$tabela".Trim() -eq "1") {
            $quantidade = Invoke-MysqlLeitura -Exe $mysql -HostName $Servidor -NumeroPorta $Porta -NomeUsuario $Usuario -Senha $senha -NomeBanco "pets_db" -Comando "SELECT COUNT(*) FROM Usuarios;"
            if ($null -ne $quantidade -and [int]"$quantidade".Trim() -gt 0) {
                Write-Output "pets_db ja possui registros. Nenhum dado sera alterado."
            }
            else {
                Write-Output "pets_db existe e ainda nao tem usuarios. Este script nao aplica migration."
            }
        }
        else {
            Write-Output "pets_db existe. Este script nao cria tabelas e nao aplica migration."
        }
    }
}

$nomesSecrets = Nomes-UserSecrets $projeto
$dogJaExiste = Tem-UserSecret $nomesSecrets "Apis:DogApiKey"
$catJaExiste = Tem-UserSecret $nomesSecrets "Apis:CatApiKey"

Write-Output ""
Write-Output "Chaves TheDogAPI e TheCatAPI. A digitacao fica oculta."
if ($dogJaExiste) {
    $dogApiKey = Ler-TextoProtegido "DogApiKey (Enter para manter a chave ja gravada nesta maquina)"
}
else {
    $dogApiKey = Ler-TextoProtegido "DogApiKey"
}

if ($catJaExiste) {
    $catApiKey = Ler-TextoProtegido "CatApiKey (Enter para manter a chave ja gravada nesta maquina)"
}
else {
    $catApiKey = Ler-TextoProtegido "CatApiKey"
}

if ([string]::IsNullOrWhiteSpace($dogApiKey) -and -not $dogJaExiste) {
    Write-Error "Informe a DogApiKey ou grave-a antes no user-secrets. Nada foi gravado."
    $senha = $null
    exit 1
}

if ([string]::IsNullOrWhiteSpace($catApiKey) -and -not $catJaExiste) {
    Write-Error "Informe a CatApiKey ou grave-a antes no user-secrets. Nada foi gravado."
    $senha = $null
    $dogApiKey = $null
    exit 1
}

$conexao = "Server=$(Escape-ValorConexao $Servidor);Port=$Porta;Database=$(Escape-ValorConexao $Banco);User=$(Escape-ValorConexao $Usuario);Password=$(Escape-ValorConexao $senha);Connection Timeout=5"

try {
    Gravar-UserSecret $projeto "Database:Provider" "MySql"
    Gravar-UserSecret $projeto "ConnectionStrings:ConexaoBanco" $conexao
    if (-not [string]::IsNullOrWhiteSpace($dogApiKey)) {
        Gravar-UserSecret $projeto "Apis:DogApiKey" $dogApiKey
    }
    if (-not [string]::IsNullOrWhiteSpace($catApiKey)) {
        Gravar-UserSecret $projeto "Apis:CatApiKey" $catApiKey
    }
}
finally {
    $senha = $null
    $dogApiKey = $null
    $catApiKey = $null
    $conexao = $null
}

Write-Output ""
Write-Output "Configuracao gravada no user-secrets desta maquina."
Write-Output "Chaves atualizadas: Database:Provider, ConnectionStrings:ConexaoBanco, Apis:DogApiKey, Apis:CatApiKey."
Write-Output "Outros segredos ja existentes, como Jwt, foram preservados."
Write-Output "Porta escolhida: $Porta. Banco: pets_db. Nenhum registro foi alterado."
Write-Output "Nao copie o user-secrets para o Git, o README ou o appsettings.json."
Write-Output ""
Write-Output "Para iniciar a API:"
Write-Output "  cd PetsAPI"
Write-Output "  dotnet run --launch-profile https"
Write-Output "Swagger: https://localhost:7032/swagger"
Write-Output ""
Write-Output "Depois de Update-Database, se tiver o usuarios.json privado:"
Write-Output "  powershell -ExecutionPolicy Bypass -File .\importar-dados.ps1"
Write-Output "  powershell -ExecutionPolicy Bypass -File .\importar-dados.ps1 -PastaDados `"C:\caminho\dos\json`""
