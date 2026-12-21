# Prepara o MySQL local nas portas 3306 ou 3309.
# Se pets_db ja tiver registros, migrations ou estado incerto, nada e alterado.
# Um banco vazio recebe as migrations e o HasData.
# Os JSON originais sao opcionais, via -PastaDados, e nao entram no GitHub.
# Usa o dotnet-ef local do repositorio. Nao instala nem altera a ferramenta global.

param(
    [string]$PastaDados = "",
    [string]$Servidor = "127.0.0.1",
    [int]$Porta = 0,
    [string]$Administrador = "root"
)

$ErrorActionPreference = "Stop"

function Porta-Aberta([int]$Numero) {
    $cliente = New-Object System.Net.Sockets.TcpClient
    try {
        $tarefa = $cliente.ConnectAsync($Servidor, $Numero)
        if (-not $tarefa.Wait(400)) { return $false }
        return $cliente.Connected
    }
    catch { return $false }
    finally { $cliente.Dispose() }
}

function Test-PetsApiEmExecucao {
    $processos = @(Get-CimInstance Win32_Process -ErrorAction SilentlyContinue | Where-Object {
        $_.Name -match '^(PetsAPI|dotnet)\.exe$' -and
        $_.CommandLine -and
        $_.CommandLine -match 'PetsAPI(\.dll)?'
    })
    if ($processos.Count -gt 0) { return $true }

    foreach ($portaApi in @(7032, 5007)) {
        $escuta = Get-NetTCPConnection -LocalPort $portaApi -State Listen -ErrorAction SilentlyContinue
        if ($escuta) { return $true }
    }

    return $false
}

function Convert-ContagemMysql($Saida) {
    $texto = (@($Saida) | ForEach-Object { "$_".Trim() } | Where-Object { $_ }) -join ""
    $numero = 0
    if (-not [int]::TryParse($texto, [ref]$numero)) {
        throw "Nao foi possivel ler a contagem do MySQL. Nada foi alterado."
    }
    return $numero
}

if ($Porta -eq 0) {
    if (Porta-Aberta 3309) { $Porta = 3309 }
    elseif (Porta-Aberta 3306) { $Porta = 3306 }
    else {
        Write-Error "Nenhum MySQL respondeu nas portas 3306 e 3309. Nada foi alterado."
        exit 1
    }
}

if ($Porta -ne 3306 -and $Porta -ne 3309) {
    Write-Error "Selecione a porta 3306 ou 3309. Nada foi alterado."
    exit 1
}

$raiz = Split-Path -Parent $PSScriptRoot
$projeto = Join-Path $raiz "PetsAPI\PetsAPI.csproj"
$senhaApp = "PetsTeste-2026"
$importarJson = -not [string]::IsNullOrWhiteSpace($PastaDados)

function Sql-Texto($Valor) {
    if ($null -eq $Valor) { return "NULL" }
    $texto = [string]$Valor
    $texto = $texto.Replace("\", "\\").Replace("'", "''")
    return "'$texto'"
}

function Sql-Inteiro($Valor) {
    if ($null -eq $Valor -or "$Valor" -eq "") { return "NULL" }
    return [string]([int]$Valor)
}

function Sql-Booleano($Valor) {
    if ($null -eq $Valor -or "$Valor" -eq "") { return "NULL" }
    if ("$Valor" -eq "1" -or "$Valor" -eq "True") { return "1" }
    return "0"
}

function Juntar-Linhas($Linhas) {
    return (($Linhas -join ",`r`n") + ";")
}

function Find-Mysql {
    $comando = Get-Command mysql.exe -ErrorAction SilentlyContinue
    if ($comando) { return $comando.Source }
    foreach ($pasta in @("C:\Program Files\MySQL", "C:\Program Files (x86)\MySQL")) {
        if (-not (Test-Path $pasta)) { continue }
        $achado = Get-ChildItem $pasta -Filter mysql.exe -Recurse -ErrorAction SilentlyContinue | Select-Object -First 1
        if ($achado) { return $achado.FullName }
    }
    throw "mysql.exe nao foi encontrado."
}

function Invoke-Mysql {
    param([string]$Exe, [string]$Usuario, [string]$Senha, [string]$Comando, [string]$Banco)
    if ($Porta -ne 3306 -and $Porta -ne 3309) { throw "Porta nao permitida." }
    $env:MYSQL_PWD = $Senha
    try {
        $argumentos = @("--protocol=TCP", "-h", $Servidor, "-P", "$Porta", "-u", $Usuario, "--batch", "--skip-column-names")
        if ($Banco) { $argumentos += $Banco }
        $argumentos += @("-e", $Comando)
        $saida = & $Exe @argumentos
        if ($LASTEXITCODE -ne 0) { throw "O MySQL recusou o comando." }
        return $saida
    }
    finally {
        Remove-Item Env:MYSQL_PWD -ErrorAction SilentlyContinue
    }
}

function Test-SomenteSemente {
    param([string]$Usuario, [string]$Senha)
    $texto = Invoke-Mysql -Exe $mysql -Usuario $Usuario -Senha $Senha -Banco "pets_db" -Comando "SELECT Email FROM Usuarios;"
    $lista = @("$texto" -split "\r?\n" | ForEach-Object { $_.Trim() } | Where-Object { $_ })
    if ($lista.Count -eq 0) { return $false }
    return @($lista | Where-Object { $_ -notlike "*@exemplo.local" }).Count -eq 0
}

$sql = $null
if ($importarJson) {
    $arquivos = @(
        "usuarios.json",
        "pets.json",
        "solicitacoesadocao.json",
        "depoimentos.json"
    )

    foreach ($arquivo in $arquivos) {
        $caminho = Join-Path $PastaDados $arquivo
        if (-not (Test-Path -LiteralPath $caminho)) {
            Write-Error "Arquivo original ausente: $caminho. Informe -PastaDados com os quatro JSON exportados."
            exit 1
        }
    }

    Add-Type -AssemblyName System.Web.Extensions
    $serializador = New-Object System.Web.Script.Serialization.JavaScriptSerializer
    $serializador.MaxJsonLength = 20000000

    function Ler-Json([string]$Nome) {
        $texto = [System.IO.File]::ReadAllText((Join-Path $PastaDados $Nome))
        $dados = $serializador.DeserializeObject($texto)
        if ($null -eq $dados) { return @() }
        return @($dados)
    }

    $usuarios = Ler-Json "usuarios.json"
    $pets = Ler-Json "pets.json"
    $solicitacoes = Ler-Json "solicitacoesadocao.json"
    $depoimentos = Ler-Json "depoimentos.json"

    if ($usuarios.Count -ne 7 -or $pets.Count -ne 15 -or $solicitacoes.Count -ne 5) {
        Write-Error "A pasta precisa conter 7 usuarios, 15 animais e 5 solicitacoes. Nada foi importado."
        exit 1
    }

    $idsUsuarios = @{}
    foreach ($usuario in $usuarios) {
        $id = [int]$usuario["Id"]
        $idsUsuarios[$id] = $true
        $hash = [string]$usuario["SenhaHash"]
        if ($hash.Length -lt 20) {
            Write-Error "Ha usuario sem o hash original. Nada foi importado."
            exit 1
        }
        if ([string]$usuario["Email"] -like "*thunderpets.local") {
            Write-Error "A pasta contem contas ficticias. Use os JSON originais. Nada foi importado."
            exit 1
        }
    }

    $idsPets = @{}
    foreach ($pet in $pets) {
        $id = [int]$pet["Id"]
        $idsPets[$id] = $true
        if (-not $idsUsuarios.ContainsKey([int]$pet["DoadorId"])) {
            Write-Error "Ha animal com doador inexistente. Nada foi importado."
            exit 1
        }
    }

    foreach ($solicitacao in $solicitacoes) {
        if (-not $idsPets.ContainsKey([int]$solicitacao["PetId"]) -or
            -not $idsUsuarios.ContainsKey([int]$solicitacao["AdotanteId"]) -or
            -not $idsUsuarios.ContainsKey([int]$solicitacao["MediadorId"])) {
            Write-Error "Ha solicitacao com relacionamento invalido. Nada foi importado."
            exit 1
        }
    }

    foreach ($depoimento in $depoimentos) {
        if (-not $idsUsuarios.ContainsKey([int]$depoimento["UsuarioId"])) {
            Write-Error "Ha depoimento com usuario inexistente. Nada foi importado."
            exit 1
        }
        if ($null -ne $depoimento["MediadorId"] -and "$($depoimento['MediadorId'])" -ne "" -and
            -not $idsUsuarios.ContainsKey([int]$depoimento["MediadorId"])) {
            Write-Error "Ha depoimento com mediador inexistente. Nada foi importado."
            exit 1
        }
    }

    $sql = New-Object System.Text.StringBuilder
    [void]$sql.AppendLine("USE pets_db;")
    [void]$sql.AppendLine("SET NAMES utf8mb4;")
    [void]$sql.AppendLine("INSERT INTO Usuarios (Id, Nome, Email, SenhaHash, Telefone, Perfil, FotoUrl, DataCadastro, Ativo) VALUES")
    $linhas = @()
    foreach ($usuario in $usuarios) {
        $linhas += ("  ({0}, {1}, {2}, {3}, {4}, {5}, {6}, {7}, {8})" -f `
            (Sql-Inteiro $usuario["Id"]), (Sql-Texto $usuario["Nome"]), (Sql-Texto $usuario["Email"]), `
            (Sql-Texto $usuario["SenhaHash"]), (Sql-Texto $usuario["Telefone"]), (Sql-Texto $usuario["Perfil"]), `
            (Sql-Texto $usuario["FotoUrl"]), (Sql-Texto $usuario["DataCadastro"]), (Sql-Booleano $usuario["Ativo"]))
    }
    [void]$sql.AppendLine((Juntar-Linhas $linhas))
    [void]$sql.AppendLine("INSERT INTO Pets (Id, Nome, Especie, Raca, IdadeMeses, Porte, Energia, Personalidade, Descricao, BeneficioEmocional, CaracteristicasPositivas, Historia, CasaIdeal, Saude, Cuidados, Vacinado, Vermifugado, Castrado, NecessidadesEspeciais, FotoUrl, Localizacao, Status, Adotado, DataCadastro, DoadorId) VALUES")
    $linhas = @()
    foreach ($pet in $pets) {
        $linhas += ("  ({0}, {1}, {2}, {3}, {4}, {5}, {6}, {7}, {8}, {9}, {10}, {11}, {12}, {13}, {14}, {15}, {16}, {17}, {18}, {19}, {20}, {21}, {22}, {23}, {24})" -f `
            (Sql-Inteiro $pet["Id"]), (Sql-Texto $pet["Nome"]), (Sql-Texto $pet["Especie"]), (Sql-Texto $pet["Raca"]), `
            (Sql-Inteiro $pet["IdadeMeses"]), (Sql-Texto $pet["Porte"]), (Sql-Texto $pet["Energia"]), `
            (Sql-Texto $pet["Personalidade"]), (Sql-Texto $pet["Descricao"]), (Sql-Texto $pet["BeneficioEmocional"]), `
            (Sql-Texto $pet["CaracteristicasPositivas"]), (Sql-Texto $pet["Historia"]), (Sql-Texto $pet["CasaIdeal"]), `
            (Sql-Texto $pet["Saude"]), (Sql-Texto $pet["Cuidados"]), (Sql-Booleano $pet["Vacinado"]), `
            (Sql-Booleano $pet["Vermifugado"]), (Sql-Booleano $pet["Castrado"]), (Sql-Texto $pet["NecessidadesEspeciais"]), `
            (Sql-Texto $pet["FotoUrl"]), (Sql-Texto $pet["Localizacao"]), (Sql-Texto $pet["Status"]), `
            (Sql-Booleano $pet["Adotado"]), (Sql-Texto $pet["DataCadastro"]), (Sql-Inteiro $pet["DoadorId"]))
    }
    [void]$sql.AppendLine((Juntar-Linhas $linhas))
    if ($depoimentos.Count -gt 0) {
        [void]$sql.AppendLine("INSERT INTO Depoimentos (Id, UsuarioId, Comentario, Avaliacao, DataCadastro, Status, MediadorId, DataAvaliacao) VALUES")
        $linhas = @()
        foreach ($depoimento in $depoimentos) {
            $linhas += ("  ({0}, {1}, {2}, {3}, {4}, {5}, {6}, {7})" -f `
                (Sql-Inteiro $depoimento["Id"]), (Sql-Inteiro $depoimento["UsuarioId"]), (Sql-Texto $depoimento["Comentario"]), `
                (Sql-Inteiro $depoimento["Avaliacao"]), (Sql-Texto $depoimento["DataCadastro"]), (Sql-Texto $depoimento["Status"]), `
                (Sql-Inteiro $depoimento["MediadorId"]), (Sql-Texto $depoimento["DataAvaliacao"]))
        }
        [void]$sql.AppendLine((Juntar-Linhas $linhas))
    }
    [void]$sql.AppendLine("INSERT INTO SolicitacoesAdocao (Id, PetId, AdotanteId, Motivacao, Status, DataSolicitacao, MediadorId, DataAvaliacao, Observacao) VALUES")
    $linhas = @()
    foreach ($solicitacao in $solicitacoes) {
        $linhas += ("  ({0}, {1}, {2}, {3}, {4}, {5}, {6}, {7}, {8})" -f `
            (Sql-Inteiro $solicitacao["Id"]), (Sql-Inteiro $solicitacao["PetId"]), (Sql-Inteiro $solicitacao["AdotanteId"]), `
            (Sql-Texto $solicitacao["Motivacao"]), (Sql-Texto $solicitacao["Status"]), (Sql-Texto $solicitacao["DataSolicitacao"]), `
            (Sql-Inteiro $solicitacao["MediadorId"]), (Sql-Texto $solicitacao["DataAvaliacao"]), (Sql-Texto $solicitacao["Observacao"]))
    }
    [void]$sql.AppendLine((Juntar-Linhas $linhas))
    [void]$sql.AppendLine(("ALTER TABLE Usuarios AUTO_INCREMENT = {0};" -f ((@($usuarios | ForEach-Object { [int]$_["Id"] }) | Measure-Object -Maximum).Maximum + 1)))
    [void]$sql.AppendLine(("ALTER TABLE Pets AUTO_INCREMENT = {0};" -f ((@($pets | ForEach-Object { [int]$_["Id"] }) | Measure-Object -Maximum).Maximum + 1)))
    [void]$sql.AppendLine(("ALTER TABLE SolicitacoesAdocao AUTO_INCREMENT = {0};" -f ((@($solicitacoes | ForEach-Object { [int]$_["Id"] }) | Measure-Object -Maximum).Maximum + 1)))

}

if (Test-PetsApiEmExecucao) {
    Write-Error "A PetsAPI esta em execucao e bloqueia a compilacao. Encerre a API e o F5 do Visual Studio e rode o script de novo. Nada foi alterado."
    exit 1
}

$mysql = Find-Mysql
if (-not [string]::IsNullOrEmpty($env:PETSAPI_MYSQL_ADMIN)) {
    $senhaAdmin = $env:PETSAPI_MYSQL_ADMIN
}
else {
    $senhaAdminSegura = Read-Host "Senha do administrador do MySQL ($Administrador)" -AsSecureString
    $ponteiro = [Runtime.InteropServices.Marshal]::SecureStringToBSTR($senhaAdminSegura)
    try { $senhaAdmin = [Runtime.InteropServices.Marshal]::PtrToStringBSTR($ponteiro) }
    finally { [Runtime.InteropServices.Marshal]::ZeroFreeBSTR($ponteiro) }
}

$bancoJaTemRegistros = $false
try {
    $esquema = Convert-ContagemMysql (Invoke-Mysql -Exe $mysql -Usuario $Administrador -Senha $senhaAdmin -Comando "SELECT COUNT(*) FROM information_schema.schemata WHERE schema_name = 'pets_db';")
    if ($esquema -eq 1) {
        $tabelas = @(Invoke-Mysql -Exe $mysql -Usuario $Administrador -Senha $senhaAdmin -Comando "SELECT table_name FROM information_schema.tables WHERE table_schema = 'pets_db' AND table_name IN ('Usuarios','Pets','SolicitacoesAdocao','Depoimentos','__EFMigrationsHistory');")
        $tabelas = @($tabelas | ForEach-Object { "$_".Trim() } | Where-Object { $_ })

        foreach ($tabela in @('Usuarios', 'Pets', 'SolicitacoesAdocao', 'Depoimentos')) {
            if ($tabelas -contains $tabela) {
                $quantidade = Convert-ContagemMysql (Invoke-Mysql -Exe $mysql -Usuario $Administrador -Senha $senhaAdmin -Banco "pets_db" -Comando "SELECT COUNT(*) FROM ``$tabela``;")
                if ($quantidade -gt 0) {
                    $bancoJaTemRegistros = $true
                }
            }
        }

        if ($tabelas -contains '__EFMigrationsHistory') {
            $migrations = Convert-ContagemMysql (Invoke-Mysql -Exe $mysql -Usuario $Administrador -Senha $senhaAdmin -Banco "pets_db" -Comando "SELECT COUNT(*) FROM ``__EFMigrationsHistory``;")
            if ($migrations -gt 0) {
                $bancoJaTemRegistros = $true
            }
        }

        if (-not $bancoJaTemRegistros -and $tabelas.Count -gt 0) {
            Write-Error "O banco pets_db na porta $Porta existe, mas o estado nao esta vazio de forma segura. Nada foi alterado."
            exit 1
        }
    }
    elseif ($esquema -ne 0) {
        Write-Error "Nao foi possivel confirmar se pets_db existe na porta $Porta. Nada foi alterado."
        exit 1
    }

    if ($bancoJaTemRegistros) {
        Write-Output "O banco pets_db na porta $Porta ja possui registros ou migrations. Nenhum dado, usuario ou senha foi alterado."
        exit 0
    }

    Invoke-Mysql -Exe $mysql -Usuario $Administrador -Senha $senhaAdmin -Comando @"
CREATE DATABASE IF NOT EXISTS pets_db CHARACTER SET utf8mb4 COLLATE utf8mb4_unicode_ci;
CREATE USER IF NOT EXISTS 'app_pets'@'localhost' IDENTIFIED BY '$senhaApp';
CREATE USER IF NOT EXISTS 'app_pets'@'127.0.0.1' IDENTIFIED BY '$senhaApp';
GRANT ALL PRIVILEGES ON pets_db.* TO 'app_pets'@'localhost';
GRANT ALL PRIVILEGES ON pets_db.* TO 'app_pets'@'127.0.0.1';
FLUSH PRIVILEGES;
"@ | Out-Null
}
catch {
    Write-Error "Nao foi possivel confirmar o estado de pets_db. Nada foi alterado. $($_.Exception.Message)"
    exit 1
}
finally {
    $senhaAdmin = $null
}

if ($bancoJaTemRegistros) { exit 0 }

$manifesto = Join-Path $raiz ".config\dotnet-tools.json"
if (-not (Test-Path -LiteralPath $manifesto)) {
    Write-Error "O manifesto local .config\dotnet-tools.json nao foi encontrado. Nada foi alterado nas tabelas."
    exit 1
}

$env:ConnectionStrings__ConexaoBanco = "Server=$Servidor;Port=$Porta;Database=pets_db;User=app_pets;Password=$senhaApp;Connection Timeout=5"
Push-Location $raiz
try {
    dotnet tool restore
    if ($LASTEXITCODE -ne 0) { throw "Nao foi possivel restaurar o dotnet-ef local." }

    dotnet ef database update --project $projeto
    if ($LASTEXITCODE -ne 0) { throw "Nao foi possivel criar as tabelas." }
}
finally {
    Pop-Location
    Remove-Item Env:ConnectionStrings__ConexaoBanco -ErrorAction SilentlyContinue
}

if (-not $importarJson) {
    Write-Output "MySQL de demonstracao pronto na porta $Porta."
    Write-Output "A migration SeedDadosIniciais inseriu 7 usuarios, 15 animais e 5 solicitacoes."
    Write-Output "Abra PetsAPI.slnx no Visual Studio e inicie o perfil https."
    Write-Output "Swagger: https://localhost:7032/swagger"
    Write-Output "Login da semente: mediador3@exemplo.local, adotante5@exemplo.local ou doador6@exemplo.local. Senha: ThunderPets-Seed-2026."
    return
}

$arquivoSql = Join-Path $PSScriptRoot "importacao-local.sql"
try {
    $quantidadeFinal = Invoke-Mysql -Exe $mysql -Usuario "app_pets" -Senha $senhaApp -Banco "pets_db" -Comando "SELECT COUNT(*) FROM Usuarios;"
    $somenteSemente = [int]"$quantidadeFinal".Trim() -gt 0 -and (Test-SomenteSemente -Usuario "app_pets" -Senha $senhaApp)
    if ([int]"$quantidadeFinal".Trim() -gt 0 -and -not $somenteSemente) {
        Write-Error "As tabelas ja tinham usuarios. A importacao foi cancelada."
        exit 1
    }
    if ($somenteSemente -and -not $bancoJaTemRegistros) {
        Invoke-Mysql -Exe $mysql -Usuario "app_pets" -Senha $senhaApp -Banco "pets_db" -Comando "DELETE FROM SolicitacoesAdocao; DELETE FROM Depoimentos; DELETE FROM Pets; DELETE FROM Usuarios;" | Out-Null
    }
    $utf8 = New-Object System.Text.UTF8Encoding $false
    [System.IO.File]::WriteAllText($arquivoSql, $sql.ToString(), $utf8)
    $caminhoSql = $arquivoSql.Replace("\", "/")
    $env:MYSQL_PWD = $senhaApp
    & $mysql --protocol=TCP -h $Servidor -P $Porta -u app_pets --default-character-set=utf8mb4 pets_db -e "source $caminhoSql"
    if ($LASTEXITCODE -ne 0) { throw "Nao foi possivel importar os JSON originais." }
}
finally {
    Remove-Item Env:MYSQL_PWD -ErrorAction SilentlyContinue
    Remove-Item -LiteralPath $arquivoSql -ErrorAction SilentlyContinue
}

Write-Output "Importacao local concluida: 7 usuarios, 15 animais e 5 solicitacoes."
Write-Output "Abra PetsAPI.slnx no Visual Studio e inicie o perfil https."
Write-Output "Swagger: https://localhost:7032/swagger"
