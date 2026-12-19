# Importa os 7 usuarios originais depois de Update-Database.
# Le a connection string no user-secrets desta maquina (porta 3306 ou 3309).
# Nao altera a porta do MySQL, nao recria o banco, nao aplica migration,
# nao apaga animais nem solicitacoes e nao imprime hashes, senhas ou e-mails.
#
# Uso:
#   powershell -ExecutionPolicy Bypass -File .\importar-dados.ps1
#   powershell -ExecutionPolicy Bypass -File .\importar-dados.ps1 -PastaDados "C:\caminho\dos\json"
#   powershell -ExecutionPolicy Bypass -File .\importar-dados.ps1 -Ajuda

[CmdletBinding()]
param(
    [string]$PastaDados = "",
    [string]$PastaBackup = "",
    [switch]$Ajuda
)

$ErrorActionPreference = "Stop"

function Mostrar-Ajuda {
    Write-Output "ThunderPets - importacao dos 7 usuarios originais"
    Write-Output ""
    Write-Output "Rode este script DEPOIS de Update-Database, quando pets_db ja tiver"
    Write-Output "a carga de demonstracao. Ele troca os 7 usuarios @exemplo.local pelos"
    Write-Output "7 usuarios do JSON privado, mantendo os mesmos IDs 1 a 7."
    Write-Output ""
    Write-Output "O JSON usuarios.json fica fora do Git. Nao copie hashes, e-mails,"
    Write-Output "nomes, senhas nem o proprio JSON para o repositorio."
    Write-Output ""
    Write-Output "A porta, o usuario e a senha do MySQL vem de ConnectionStrings:ConexaoBanco"
    Write-Output "no user-secrets desta maquina. Computador pessoal costuma usar 3306."
    Write-Output "Laboratorio SENAI costuma usar 3309. O script nao muda a porta do servidor."
    Write-Output ""
    Write-Output "Antes de gravar, o script faz backup de pets_db fora do Git, em"
    Write-Output "Documentos\ThunderPets\backup. A troca ocorre em uma transacao."
    Write-Output "Se a validacao falhar, a transacao e desfeita."
    Write-Output ""
    Write-Output "Se os IDs 1 a 7 ja forem os usuarios originais, nada e reescrito."
    Write-Output "Contas extras, como um cadastro local de ID 8, sao preservadas."
    Write-Output "Animais e solicitacoes nao sao apagados."
    Write-Output ""
    Write-Output "Exemplos:"
    Write-Output "  powershell -ExecutionPolicy Bypass -File .\importar-dados.ps1"
    Write-Output "  powershell -ExecutionPolicy Bypass -File .\importar-dados.ps1 -PastaDados `"C:\caminho\dos\json`""
}

function Sql-Texto($Valor) {
    if ($null -eq $Valor) { return "NULL" }
    $texto = [string]$Valor
    if ($texto -eq "") { return "NULL" }
    $texto = $texto.Replace("\", "\\").Replace("'", "''")
    return "'$texto'"
}

function Sql-TextoObrigatorio($Valor) {
    if ($null -eq $Valor) { return "NULL" }
    $texto = [string]$Valor
    $texto = $texto.Replace("\", "\\").Replace("'", "''")
    return "'$texto'"
}

function Sql-Booleano($Valor) {
    if ($Valor -eq $true -or "$Valor" -eq "1" -or "$Valor" -eq "True") { return "1" }
    return "0"
}

function Texto-OuVazio($Valor) {
    if ($null -eq $Valor) { return "" }
    return [string]$Valor
}

function Find-MysqlTool([string]$NomeExe) {
    $comando = Get-Command $NomeExe -ErrorAction SilentlyContinue
    if ($comando) { return $comando.Source }
    foreach ($pasta in @("C:\Program Files\MySQL", "C:\Program Files (x86)\MySQL")) {
        if (-not (Test-Path $pasta)) { continue }
        $achado = Get-ChildItem $pasta -Filter $NomeExe -Recurse -ErrorAction SilentlyContinue | Select-Object -First 1
        if ($achado) { return $achado.FullName }
    }
    return $null
}

function Parse-ConnectionString([string]$Cs) {
    $mapa = @{}
    if ([string]::IsNullOrWhiteSpace($Cs)) { return $mapa }
    foreach ($parte in ($Cs -split ";")) {
        if ($parte -match "^\s*([^=]+)=(.*)$") {
            $chave = $matches[1].Trim().ToLowerInvariant()
            $valor = $matches[2].Trim()
            if ($valor.StartsWith('"') -and $valor.EndsWith('"') -and $valor.Length -ge 2) {
                $valor = $valor.Substring(1, $valor.Length - 2).Replace('""', '"')
            }
            $mapa[$chave] = $valor
        }
    }
    return $mapa
}

function Ler-ConexaoUserSecrets([string]$Projeto) {
    $dotnet = Get-Command dotnet -ErrorAction SilentlyContinue
    if (-not $dotnet) {
        throw "dotnet nao foi encontrado. Instale o SDK do .NET e tente de novo."
    }
    $linhas = & dotnet user-secrets list --project $Projeto 2>$null
    if ($LASTEXITCODE -ne 0) {
        throw "Nao foi possivel ler o user-secrets. Rode .\configurar.ps1 nesta maquina."
    }
    $conexao = $null
    foreach ($linha in @($linhas)) {
        $texto = "$linha"
        $igual = $texto.IndexOf("=")
        if ($igual -lt 1) { continue }
        $chave = $texto.Substring(0, $igual).Trim()
        if ($chave -eq "ConnectionStrings:ConexaoBanco") {
            $conexao = $texto.Substring($igual + 1).Trim()
        }
    }
    if ([string]::IsNullOrWhiteSpace($conexao)) {
        throw "ConnectionStrings:ConexaoBanco nao esta no user-secrets. Rode .\configurar.ps1."
    }
    return $conexao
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
            "--skip-column-names",
            "--default-character-set=utf8mb4"
        )
        if ($NomeBanco) { $argumentos += $NomeBanco }
        $argumentos += @("-e", $Comando)
        $preferenciaAnterior = $ErrorActionPreference
        $ErrorActionPreference = "Continue"
        $saida = & $Exe @argumentos 2>$null
        $ErrorActionPreference = $preferenciaAnterior
        if ($LASTEXITCODE -ne 0) {
            throw "Nao foi possivel consultar o MySQL local."
        }
        return $saida
    }
    finally {
        Remove-Item Env:MYSQL_PWD -ErrorAction SilentlyContinue
    }
}

function Invoke-MysqlArquivo {
    param(
        [string]$Exe,
        [string]$HostName,
        [int]$NumeroPorta,
        [string]$NomeUsuario,
        [string]$Senha,
        [string]$NomeBanco,
        [string]$ArquivoSql
    )
    $env:MYSQL_PWD = $Senha
    $preferenciaAnterior = $ErrorActionPreference
    $ErrorActionPreference = "Continue"
    try {
        $argumentos = @(
            "--protocol=TCP",
            "-h", $HostName,
            "-P", "$NumeroPorta",
            "-u", $NomeUsuario,
            "--batch",
            "--skip-column-names",
            "--default-character-set=utf8mb4",
            $NomeBanco
        )
        $saida = Get-Content -LiteralPath $ArquivoSql -Raw -Encoding UTF8 | & $Exe @argumentos 2>&1
        if ($LASTEXITCODE -ne 0) {
            throw "O MySQL recusou a transacao de importacao."
        }
        return $saida
    }
    finally {
        $ErrorActionPreference = $preferenciaAnterior
        Remove-Item Env:MYSQL_PWD -ErrorAction SilentlyContinue
    }
}

function Get-MysqlValor($Contexto, [string]$Comando) {
    $saida = Invoke-MysqlLeitura -Exe $Contexto.Exe -HostName $Contexto.Servidor -NumeroPorta $Contexto.Porta -NomeUsuario $Contexto.Usuario -Senha $Contexto.Senha -NomeBanco $Contexto.Banco -Comando $Comando
    $linhas = @($saida | ForEach-Object { "$_".Trim() } | Where-Object { $_ -ne "" })
    if ($linhas.Count -eq 0) { return "" }
    return $linhas[0]
}

function Get-MysqlLinhas($Contexto, [string]$Comando) {
    $saida = Invoke-MysqlLeitura -Exe $Contexto.Exe -HostName $Contexto.Servidor -NumeroPorta $Contexto.Porta -NomeUsuario $Contexto.Usuario -Senha $Contexto.Senha -NomeBanco $Contexto.Banco -Comando $Comando
    return @($saida | ForEach-Object { "$_".Trim() } | Where-Object { $_ -ne "" })
}

function Sql-ConfereUsuario($UsuarioJson) {
    $id = [int]$UsuarioJson.Id
    $nome = Sql-TextoObrigatorio $UsuarioJson.Nome
    $email = Sql-TextoObrigatorio $UsuarioJson.Email
    $telefone = Texto-OuVazio $UsuarioJson.Telefone
    $perfil = Sql-TextoObrigatorio $UsuarioJson.Perfil
    $foto = Texto-OuVazio $UsuarioJson.FotoUrl
    $data = Sql-TextoObrigatorio $UsuarioJson.DataCadastro
    $ativo = Sql-Booleano $UsuarioJson.Ativo
    $hash = Sql-TextoObrigatorio $UsuarioJson.SenhaHash
    return @"
SELECT CONCAT_WS('|',
  Id,
  (Nome = $nome),
  (Email = $email),
  (IFNULL(Telefone, '') = $(Sql-TextoObrigatorio $telefone)),
  (Perfil = $perfil),
  (IFNULL(FotoUrl, '') = $(Sql-TextoObrigatorio $foto)),
  (DATE_FORMAT(DataCadastro, '%Y-%m-%d %H:%i:%s.%f') = $data),
  (Ativo = $ativo),
  (SenhaHash = $hash)
)
FROM Usuarios
WHERE Id = $id;
"@
}

function Usuario-ConfereJson($Contexto, $UsuarioJson) {
    $linha = Get-MysqlValor $Contexto (Sql-ConfereUsuario $UsuarioJson)
    if ([string]::IsNullOrWhiteSpace($linha)) { return $false }
    $partes = $linha.Split("|")
    if ($partes.Count -ne 9) { return $false }
    for ($i = 1; $i -le 8; $i++) {
        if ($partes[$i] -ne "1") { return $false }
    }
    return ($partes[0] -eq "$([int]$UsuarioJson.Id)")
}

function Relatorio-ConfereJson($Contexto, $UsuarioJson) {
    $id = [int]$UsuarioJson.Id
    $linha = Get-MysqlValor $Contexto (Sql-ConfereUsuario $UsuarioJson)
    if ([string]::IsNullOrWhiteSpace($linha)) {
        Write-Host "ID=$id HASH_EQ=False DEMAIS_CAMPOS=False"
        return $false
    }
    $partes = $linha.Split("|")
    if ($partes.Count -ne 9) {
        Write-Host "ID=$id HASH_EQ=False DEMAIS_CAMPOS=False"
        return $false
    }
    $idOk = ($partes[0] -eq "$id")
    $nomeOk = ($partes[1] -eq "1")
    $emailOk = ($partes[2] -eq "1")
    $telOk = ($partes[3] -eq "1")
    $perfilOk = ($partes[4] -eq "1")
    $fotoOk = ($partes[5] -eq "1")
    $dataOk = ($partes[6] -eq "1")
    $ativoOk = ($partes[7] -eq "1")
    $hashOk = ($partes[8] -eq "1")
    $demais = $idOk -and $nomeOk -and $emailOk -and $telOk -and $perfilOk -and $fotoOk -and $dataOk -and $ativoOk
    Write-Host ("ID=$id ID_OK=$idOk NOME_OK=$nomeOk EMAIL_OK=$emailOk TELEFONE_OK=$telOk PERFIL_OK=$perfilOk FOTO_OK=$fotoOk DATA_OK=$dataOk ATIVO_OK=$ativoOk HASH_EQ=$hashOk")
    return ($demais -and $hashOk)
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

if ([string]::IsNullOrWhiteSpace($PastaDados)) {
    $padrao = Join-Path $raiz "DadosPetAPI"
    $jsonPadrao = Join-Path $padrao "usuarios.json"
    if (Test-Path -LiteralPath $jsonPadrao) {
        $PastaDados = $padrao
    }
    else {
        Write-Error "Informe -PastaDados com a pasta do usuarios.json privado. O arquivo nao entra no Git."
        exit 1
    }
}

$PastaDados = [System.IO.Path]::GetFullPath($PastaDados)
$arquivoUsuarios = Join-Path $PastaDados "usuarios.json"
if (-not (Test-Path -LiteralPath $arquivoUsuarios)) {
    Write-Error "usuarios.json nao foi encontrado em $PastaDados. Nada foi alterado."
    exit 1
}

if ([string]::IsNullOrWhiteSpace($PastaBackup)) {
    $PastaBackup = Join-Path ([Environment]::GetFolderPath("MyDocuments")) "ThunderPets\backup"
}

$conexao = $null
$senhaMysql = $null
$arquivoSqlTemp = $null
$contexto = $null

try {
    $conexao = Ler-ConexaoUserSecrets $projeto
    $mapa = Parse-ConnectionString $conexao
    $conexao = $null

    $servidor = $mapa["server"]
    if (-not $servidor) { $servidor = $mapa["host"] }
    if (-not $servidor) { $servidor = $mapa["data source"] }
    $portaTexto = $mapa["port"]
    $banco = $mapa["database"]
    if (-not $banco) { $banco = $mapa["initial catalog"] }
    $usuarioMysql = $mapa["user"]
    if (-not $usuarioMysql) { $usuarioMysql = $mapa["uid"] }
    if (-not $usuarioMysql) { $usuarioMysql = $mapa["user id"] }
    $senhaMysql = $mapa["password"]
    if (-not $senhaMysql) { $senhaMysql = $mapa["pwd"] }
    $mapa["password"] = $null
    $mapa["pwd"] = $null

    if ([string]::IsNullOrWhiteSpace($servidor) -or [string]::IsNullOrWhiteSpace($portaTexto) -or
        [string]::IsNullOrWhiteSpace($banco) -or [string]::IsNullOrWhiteSpace($usuarioMysql) -or
        [string]::IsNullOrWhiteSpace($senhaMysql)) {
        throw "A connection string do user-secrets esta incompleta. Rode .\configurar.ps1."
    }

    $porta = 0
    if (-not [int]::TryParse($portaTexto, [ref]$porta)) {
        throw "A porta do user-secrets nao e um numero. Nada foi alterado."
    }

    if ($banco -ne "pets_db") {
        throw "Este script usa somente o banco pets_db da connection string local. Nada foi alterado."
    }

    Write-Output "ThunderPets - importacao dos usuarios originais"
    Write-Output "Servidor local: $servidor  Porta do user-secrets: $porta  Banco: pets_db"
    Write-Output "A porta do MySQL nao sera alterada. Hashes e dados pessoais nao serao exibidos."
    Write-Output ""

    $mysql = Find-MysqlTool "mysql.exe"
    $mysqldump = Find-MysqlTool "mysqldump.exe"
    if (-not $mysql) { throw "mysql.exe nao foi encontrado." }
    if (-not $mysqldump) { throw "mysqldump.exe nao foi encontrado." }

    $contexto = @{
        Exe      = $mysql
        Servidor = $servidor
        Porta    = $porta
        Usuario  = $usuarioMysql
        Senha    = $senhaMysql
        Banco    = $banco
    }

    $jsonTexto = [System.IO.File]::ReadAllText($arquivoUsuarios)
    $lido = ConvertFrom-Json -InputObject $jsonTexto
    $jsonTexto = $null
    $usuariosJson = @($lido)
    if ($usuariosJson.Count -eq 1 -and $usuariosJson[0] -is [System.Array]) {
        $usuariosJson = @($usuariosJson[0])
    }
    if ($usuariosJson.Count -ne 7) {
        throw "O JSON privado precisa ter exatamente 7 usuarios. Nada foi alterado."
    }

    $idsJson = @{}
    $emailsJson = @{}
    foreach ($usuario in $usuariosJson) {
        $id = [int]$usuario.Id
        if ($id -lt 1 -or $id -gt 7) {
            throw "O JSON privado precisa ter os IDs 1 a 7. Nada foi alterado."
        }
        if ($idsJson.ContainsKey($id)) {
            throw "O JSON privado tem ID repetido. Nada foi alterado."
        }
        $idsJson[$id] = $true
        $email = [string]$usuario.Email
        $hash = [string]$usuario.SenhaHash
        if ([string]::IsNullOrWhiteSpace($email) -or [string]::IsNullOrWhiteSpace([string]$usuario.Nome)) {
            throw "Ha usuario original sem nome ou e-mail. Nada foi alterado."
        }
        if ($email -like "*@exemplo.local") {
            throw "O JSON informado contem contas de demonstracao. Use o usuarios.json original. Nada foi alterado."
        }
        if ($hash.Length -lt 20) {
            throw "Ha usuario original sem o hash. Nada foi alterado."
        }
        $emailChave = $email.ToLowerInvariant()
        if ($emailsJson.ContainsKey($emailChave)) {
            throw "O JSON privado tem e-mail repetido. Nada foi alterado."
        }
        $emailsJson[$emailChave] = $id
        if ([string]::IsNullOrWhiteSpace([string]$usuario.DataCadastro) -or [string]::IsNullOrWhiteSpace([string]$usuario.Perfil)) {
            throw "Ha usuario original sem data ou perfil. Nada foi alterado."
        }
    }
    foreach ($idEsperado in 1..7) {
        if (-not $idsJson.ContainsKey($idEsperado)) {
            throw "O JSON privado precisa ter os IDs 1 a 7. Nada foi alterado."
        }
    }

    $portaSessao = Get-MysqlValor $contexto "SELECT @@port;"
    if ($portaSessao -ne "$porta") {
        throw "A sessao MySQL nao esta na porta configurada no user-secrets. Nada foi alterado."
    }

    $qtdUsuarios = [int](Get-MysqlValor $contexto "SELECT COUNT(*) FROM Usuarios;")
    $qtdPets = [int](Get-MysqlValor $contexto "SELECT COUNT(*) FROM Pets;")
    $qtdSolicitacoes = [int](Get-MysqlValor $contexto "SELECT COUNT(*) FROM SolicitacoesAdocao;")
    $qtdDepoimentos = [int](Get-MysqlValor $contexto "SELECT COUNT(*) FROM Depoimentos;")
    Write-Output "Estado atual: $qtdUsuarios usuarios, $qtdPets animais, $qtdSolicitacoes solicitacoes, $qtdDepoimentos depoimentos."

    if ($qtdUsuarios -lt 7) {
        throw "pets_db ainda nao tem os 7 usuarios da carga inicial. Rode Update-Database antes. Nada foi alterado."
    }

    $idsAtuais = @(Get-MysqlLinhas $contexto "SELECT Id FROM Usuarios ORDER BY Id;" | ForEach-Object { [int]$_ })
    $idsExtras = @($idsAtuais | Where-Object { $_ -gt 7 })
    Write-Output ("IDs extras preservados: " + ($(if ($idsExtras.Count -eq 0) { "nenhum" } else { $idsExtras -join "," })))

    $originaisOk = 0
    foreach ($usuario in $usuariosJson) {
        if (Usuario-ConfereJson $contexto $usuario) { $originaisOk++ }
    }

    if ($originaisOk -eq 7) {
        Write-Output "Os IDs 1 a 7 ja sao os usuarios originais do JSON. Nada foi reescrito."
        foreach ($usuario in $usuariosJson) {
            [void](Relatorio-ConfereJson $contexto $usuario)
        }
        $dup = [int](Get-MysqlValor $contexto "SELECT COUNT(*) FROM (SELECT Email FROM Usuarios GROUP BY Email HAVING COUNT(*) > 1) t;")
        Write-Output "E-mails duplicados: $dup"
        Write-Output "Animais e solicitacoes permanecem como estavam."
        exit 0
    }

    $idsDemo = 0
    foreach ($id in 1..7) {
        $existe = Get-MysqlValor $contexto "SELECT COUNT(*) FROM Usuarios WHERE Id = $id;"
        if ($existe -ne "1") {
            throw "O ID $id nao existe em Usuarios. Nada foi alterado."
        }
        $ehDemo = Get-MysqlValor $contexto "SELECT (Email LIKE '%@exemplo.local') FROM Usuarios WHERE Id = $id;"
        if ($ehDemo -eq "1") {
            $idsDemo++
        }
    }

    if ($idsDemo -ne 7) {
        throw "Os IDs 1 a 7 nao sao todos de demonstracao e tambem nao conferem com o JSON original. Nada foi alterado."
    }

    foreach ($usuario in $usuariosJson) {
        $id = [int]$usuario.Id
        $emailSql = Sql-TextoObrigatorio $usuario.Email
        $outro = Get-MysqlValor $contexto "SELECT COUNT(*) FROM Usuarios WHERE Email = $emailSql AND Id <> $id;"
        if ($outro -ne "0") {
            throw "Um e-mail original ja existe em outro ID. A importacao parou para nao duplicar usuarios."
        }
    }

    if (-not (Test-Path -LiteralPath $PastaBackup)) {
        New-Item -ItemType Directory -Path $PastaBackup -Force | Out-Null
    }
    $carimbo = Get-Date -Format "yyyyMMdd_HHmmss"
    $arquivoBackup = Join-Path $PastaBackup "pets_db_antes_importacao_$carimbo.sql"
    Write-Output "Criando backup completo de pets_db fora do Git..."
    $env:MYSQL_PWD = $senhaMysql
    try {
        $dumpArgs = @(
            "--protocol=TCP",
            "-h", $servidor,
            "-P", "$porta",
            "-u", $usuarioMysql,
            "--default-character-set=utf8mb4",
            "--single-transaction",
            "--routines",
            "--triggers",
            "--events",
            "--hex-blob",
            "--no-tablespaces",
            "--result-file=$arquivoBackup",
            "pets_db"
        )
        & $mysqldump @dumpArgs
        if ($LASTEXITCODE -ne 0) {
            throw "O mysqldump falhou. Nada foi alterado."
        }
    }
    finally {
        Remove-Item Env:MYSQL_PWD -ErrorAction SilentlyContinue
    }

    if (-not (Test-Path -LiteralPath $arquivoBackup)) {
        throw "O arquivo de backup nao foi criado. Nada foi alterado."
    }
    $infoBackup = Get-Item -LiteralPath $arquivoBackup
    if ($infoBackup.Length -lt 500) {
        throw "O backup ficou pequeno demais. Nada foi alterado."
    }
    $dumpOk = Select-String -LiteralPath $arquivoBackup -Pattern "Dump completed" -Quiet
    $temUsuarios = Select-String -LiteralPath $arquivoBackup -Pattern "CREATE TABLE ``Usuarios``" -Quiet
    $temPets = Select-String -LiteralPath $arquivoBackup -Pattern "CREATE TABLE ``Pets``" -Quiet
    $temSolicitacoes = Select-String -LiteralPath $arquivoBackup -Pattern "CREATE TABLE ``SolicitacoesAdocao``" -Quiet
    if (-not $dumpOk -or -not $temUsuarios -or -not $temPets -or -not $temSolicitacoes) {
        throw "O backup nao passou na validacao. Nada foi alterado."
    }
    Write-Output "Backup validado: $arquivoBackup"

    $arquivoSqlTemp = Join-Path $PastaBackup "importacao_usuarios_$carimbo.sql"
    $sql = New-Object System.Text.StringBuilder
    [void]$sql.AppendLine("SET NAMES utf8mb4;")
    [void]$sql.AppendLine("DROP PROCEDURE IF EXISTS thunderpets_importar_usuarios;")
    [void]$sql.AppendLine('DELIMITER $$')
    [void]$sql.AppendLine("CREATE PROCEDURE thunderpets_importar_usuarios()")
    [void]$sql.AppendLine("BEGIN")
    [void]$sql.AppendLine("  DECLARE falhou INT DEFAULT 0;")
    [void]$sql.AppendLine("  DECLARE EXIT HANDLER FOR SQLEXCEPTION")
    [void]$sql.AppendLine("  BEGIN")
    [void]$sql.AppendLine("    ROLLBACK;")
    [void]$sql.AppendLine("    RESIGNAL;")
    [void]$sql.AppendLine("  END;")
    [void]$sql.AppendLine("  START TRANSACTION;")
    foreach ($usuario in ($usuariosJson | Sort-Object { [int]$_.Id })) {
        $id = [int]$usuario.Id
        [void]$sql.AppendLine(("  UPDATE Usuarios SET Nome = {0}, Email = {1}, SenhaHash = {2}, Telefone = {3}, Perfil = {4}, FotoUrl = {5}, DataCadastro = {6}, Ativo = {7} WHERE Id = {8} AND Email LIKE '%@exemplo.local';" -f `
            (Sql-TextoObrigatorio $usuario.Nome),
            (Sql-TextoObrigatorio $usuario.Email),
            (Sql-TextoObrigatorio $usuario.SenhaHash),
            (Sql-Texto $usuario.Telefone),
            (Sql-TextoObrigatorio $usuario.Perfil),
            (Sql-Texto $usuario.FotoUrl),
            (Sql-TextoObrigatorio $usuario.DataCadastro),
            (Sql-Booleano $usuario.Ativo),
            $id))
        [void]$sql.AppendLine("  IF ROW_COUNT() <> 1 THEN SET falhou = 1; END IF;")
    }
    foreach ($usuario in $usuariosJson) {
        $id = [int]$usuario.Id
        $nome = Sql-TextoObrigatorio $usuario.Nome
        $email = Sql-TextoObrigatorio $usuario.Email
        $telefone = Texto-OuVazio $usuario.Telefone
        $perfil = Sql-TextoObrigatorio $usuario.Perfil
        $foto = Texto-OuVazio $usuario.FotoUrl
        $data = Sql-TextoObrigatorio $usuario.DataCadastro
        $ativo = Sql-Booleano $usuario.Ativo
        $hash = Sql-TextoObrigatorio $usuario.SenhaHash
        [void]$sql.AppendLine("  IF (SELECT COUNT(*) FROM Usuarios WHERE Id = $id AND Nome = $nome AND Email = $email AND IFNULL(Telefone, '') = $(Sql-TextoObrigatorio $telefone) AND Perfil = $perfil AND IFNULL(FotoUrl, '') = $(Sql-TextoObrigatorio $foto) AND DATE_FORMAT(DataCadastro, '%Y-%m-%d %H:%i:%s.%f') = $data AND Ativo = $ativo AND SenhaHash = $hash) <> 1 THEN SET falhou = 1; END IF;")
    }
    [void]$sql.AppendLine("  IF (SELECT COUNT(*) FROM (SELECT Email FROM Usuarios GROUP BY Email HAVING COUNT(*) > 1) t) <> 0 THEN SET falhou = 1; END IF;")
    [void]$sql.AppendLine("  IF (SELECT COUNT(*) FROM Pets) <> $qtdPets THEN SET falhou = 1; END IF;")
    [void]$sql.AppendLine("  IF (SELECT COUNT(*) FROM SolicitacoesAdocao) <> $qtdSolicitacoes THEN SET falhou = 1; END IF;")
    [void]$sql.AppendLine("  IF (SELECT COUNT(*) FROM Depoimentos) <> $qtdDepoimentos THEN SET falhou = 1; END IF;")
    [void]$sql.AppendLine("  IF (SELECT COUNT(*) FROM Pets p LEFT JOIN Usuarios u ON u.Id = p.DoadorId WHERE u.Id IS NULL) <> 0 THEN SET falhou = 1; END IF;")
    [void]$sql.AppendLine("  IF (SELECT COUNT(*) FROM SolicitacoesAdocao s LEFT JOIN Usuarios a ON a.Id = s.AdotanteId LEFT JOIN Pets p ON p.Id = s.PetId LEFT JOIN Usuarios m ON m.Id = s.MediadorId WHERE a.Id IS NULL OR p.Id IS NULL OR (s.MediadorId IS NOT NULL AND m.Id IS NULL)) <> 0 THEN SET falhou = 1; END IF;")
    [void]$sql.AppendLine("  IF (SELECT COUNT(*) FROM Usuarios WHERE Id BETWEEN 1 AND 7 AND Email LIKE '%@exemplo.local') <> 0 THEN SET falhou = 1; END IF;")
    foreach ($idExtra in $idsExtras) {
        [void]$sql.AppendLine("  IF (SELECT COUNT(*) FROM Usuarios WHERE Id = $idExtra) <> 1 THEN SET falhou = 1; END IF;")
    }
    [void]$sql.AppendLine("  IF falhou = 1 THEN")
    [void]$sql.AppendLine("    ROLLBACK;")
    [void]$sql.AppendLine("    SIGNAL SQLSTATE '45000' SET MESSAGE_TEXT = 'Validacao da importacao falhou';")
    [void]$sql.AppendLine("  ELSE")
    [void]$sql.AppendLine("    COMMIT;")
    [void]$sql.AppendLine("  END IF;")
    [void]$sql.AppendLine('END$$')
    [void]$sql.AppendLine("DELIMITER ;")
    [void]$sql.AppendLine("CALL thunderpets_importar_usuarios();")
    [void]$sql.AppendLine("DROP PROCEDURE IF EXISTS thunderpets_importar_usuarios;")

    $utf8 = New-Object System.Text.UTF8Encoding $false
    [System.IO.File]::WriteAllText($arquivoSqlTemp, $sql.ToString(), $utf8)
    $sql = $null

    Write-Output "Aplicando a troca em uma unica transacao..."
    try {
        [void](Invoke-MysqlArquivo -Exe $mysql -HostName $servidor -NumeroPorta $porta -NomeUsuario $usuarioMysql -Senha $senhaMysql -NomeBanco $banco -ArquivoSql $arquivoSqlTemp)
    }
    catch {
        try {
            [void](Invoke-MysqlLeitura -Exe $mysql -HostName $servidor -NumeroPorta $porta -NomeUsuario $usuarioMysql -Senha $senhaMysql -NomeBanco $banco -Comando "DROP PROCEDURE IF EXISTS thunderpets_importar_usuarios;")
        }
        catch { }
        throw
    }

    Write-Output "Validando o resultado depois do COMMIT..."
    $falhou = $false
    foreach ($usuario in $usuariosJson) {
        if (-not (Relatorio-ConfereJson $contexto $usuario)) { $falhou = $true }
    }

    $dup = [int](Get-MysqlValor $contexto "SELECT COUNT(*) FROM (SELECT Email FROM Usuarios GROUP BY Email HAVING COUNT(*) > 1) t;")
    $petsDepois = [int](Get-MysqlValor $contexto "SELECT COUNT(*) FROM Pets;")
    $solDepois = [int](Get-MysqlValor $contexto "SELECT COUNT(*) FROM SolicitacoesAdocao;")
    $depDepois = [int](Get-MysqlValor $contexto "SELECT COUNT(*) FROM Depoimentos;")
    $orfaosPets = [int](Get-MysqlValor $contexto "SELECT COUNT(*) FROM Pets p LEFT JOIN Usuarios u ON u.Id = p.DoadorId WHERE u.Id IS NULL;")
    $orfaosSol = [int](Get-MysqlValor $contexto "SELECT COUNT(*) FROM SolicitacoesAdocao s LEFT JOIN Usuarios a ON a.Id = s.AdotanteId LEFT JOIN Pets p ON p.Id = s.PetId LEFT JOIN Usuarios m ON m.Id = s.MediadorId WHERE a.Id IS NULL OR p.Id IS NULL OR (s.MediadorId IS NOT NULL AND m.Id IS NULL);")
    $demoRestante = [int](Get-MysqlValor $contexto "SELECT COUNT(*) FROM Usuarios WHERE Id BETWEEN 1 AND 7 AND Email LIKE '%@exemplo.local';")
    $idsDepois = @(Get-MysqlLinhas $contexto "SELECT Id FROM Usuarios WHERE Id > 7 ORDER BY Id;" | ForEach-Object { [int]$_ })

    Write-Output "E-mails duplicados: $dup"
    Write-Output "Animais antes/depois: $qtdPets / $petsDepois"
    Write-Output "Solicitacoes antes/depois: $qtdSolicitacoes / $solDepois"
    Write-Output "Depoimentos antes/depois: $qtdDepoimentos / $depDepois"
    Write-Output "Animais sem doador: $orfaosPets"
    Write-Output "Solicitacoes com relacionamento invalido: $orfaosSol"
    Write-Output "Usuarios de demonstracao restantes nos IDs 1 a 7: $demoRestante"

    $extrasOk = $true
    foreach ($idExtra in $idsExtras) {
        if ($idsDepois -notcontains $idExtra) { $extrasOk = $false }
    }
    Write-Output "Contas extras preservadas: $extrasOk"

    if ($falhou -or $dup -ne 0 -or $petsDepois -ne $qtdPets -or $solDepois -ne $qtdSolicitacoes -or
        $depDepois -ne $qtdDepoimentos -or $orfaosPets -ne 0 -or $orfaosSol -ne 0 -or
        $demoRestante -ne 0 -or -not $extrasOk) {
        throw "A validacao posterior falhou. Confira o backup antes de qualquer nova tentativa."
    }

    Write-Output "COMMIT concluido. Os 7 usuarios de demonstracao foram substituidos pelos originais."
    Write-Output "Animais e solicitacoes foram preservados."
    Write-Output "Backup: $arquivoBackup"
}
catch {
    Write-Error $_.Exception.Message
    exit 1
}
finally {
    $senhaMysql = $null
    $conexao = $null
    $usuariosJson = $null
    if ($contexto) { $contexto.Senha = $null }
    if ($arquivoSqlTemp -and (Test-Path -LiteralPath $arquivoSqlTemp)) {
        Remove-Item -LiteralPath $arquivoSqlTemp -Force -ErrorAction SilentlyContinue
    }
}
