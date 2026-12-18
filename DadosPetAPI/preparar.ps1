# Prepara um MySQL novo para o ThunderPets: banco, tabelas e dados de demonstracao.
# Nao conecta na porta 3309 e nao altera o MySQL do SENAI CIMATEC.
# A senha do administrador e pedida na hora e nao e gravada.

param(
    [string]$Servidor = "127.0.0.1",
    [int]$Porta = 3306,
    [string]$Administrador = "root"
)

$ErrorActionPreference = "Stop"

if ($Porta -eq 3309) {
    Write-Error "A porta 3309 e a do SENAI CIMATEC. Este script nao altera esse banco."
    exit 1
}

$raiz = Split-Path -Parent $PSScriptRoot
$projeto = Join-Path $raiz "PetsAPI\PetsAPI.csproj"
$sqlDados = Join-Path $PSScriptRoot "dados_teste.sql"
$senhaApp = "PetsTeste-2026"

function Find-Mysql {
    $comando = Get-Command mysql.exe -ErrorAction SilentlyContinue
    if ($comando) { return $comando.Source }
    foreach ($pasta in @("C:\Program Files\MySQL", "C:\Program Files (x86)\MySQL")) {
        if (-not (Test-Path $pasta)) { continue }
        $achado = Get-ChildItem $pasta -Filter mysql.exe -Recurse -ErrorAction SilentlyContinue |
            Select-Object -First 1
        if ($achado) { return $achado.FullName }
    }
    throw "mysql.exe nao foi encontrado. Instale o MySQL e rode o script de novo."
}

function Invoke-Mysql {
    param(
        [string]$Exe,
        [string]$Usuario,
        [string]$Senha,
        [string]$Comando,
        [string]$Banco
    )
    if ($Porta -eq 3309) { throw "Porta 3309 bloqueada." }
    $env:MYSQL_PWD = $Senha
    try {
        $argumentos = @(
            "--protocol=TCP", "-h", $Servidor, "-P", "$Porta",
            "-u", $Usuario, "--batch", "--skip-column-names"
        )
        if ($Banco) { $argumentos += $Banco }
        $argumentos += @("-e", $Comando)
        & $Exe @argumentos
        if ($LASTEXITCODE -ne 0) { throw "O MySQL recusou o comando." }
    }
    finally {
        Remove-Item Env:MYSQL_PWD -ErrorAction SilentlyContinue
    }
}

$segredos = dotnet user-secrets list --project $projeto 2>&1 | Out-String
if ($segredos -match "Port=3309") {
    Write-Error "Os user-secrets deste computador apontam para a porta 3309. Nada foi alterado."
    exit 1
}

$mysql = Find-Mysql
$senhaAdminSegura = Read-Host "Senha do administrador do MySQL ($Administrador)" -AsSecureString
$ponteiro = [Runtime.InteropServices.Marshal]::SecureStringToBSTR($senhaAdminSegura)
try {
    $senhaAdmin = [Runtime.InteropServices.Marshal]::PtrToStringBSTR($ponteiro)
}
finally {
    [Runtime.InteropServices.Marshal]::ZeroFreeBSTR($ponteiro)
}

try {
    $jaTemLinhas = Invoke-Mysql -Exe $mysql -Usuario $Administrador -Senha $senhaAdmin -Comando @"
SELECT COUNT(*) FROM information_schema.tables
WHERE table_schema = 'pets_db' AND table_name = 'Usuarios';
"@
    if ("$jaTemLinhas".Trim() -eq "1") {
        $quantidade = Invoke-Mysql -Exe $mysql -Usuario $Administrador -Senha $senhaAdmin -Banco "pets_db" -Comando "SELECT COUNT(*) FROM Usuarios;"
        if ([int]"$quantidade".Trim() -gt 0) {
            Write-Error "O banco pets_db ja tem usuarios. A importacao foi cancelada e nenhum dado foi apagado."
            exit 1
        }
    }

    Invoke-Mysql -Exe $mysql -Usuario $Administrador -Senha $senhaAdmin -Comando @"
CREATE DATABASE IF NOT EXISTS pets_db CHARACTER SET utf8mb4 COLLATE utf8mb4_unicode_ci;
CREATE USER IF NOT EXISTS 'app_pets'@'localhost' IDENTIFIED BY '$senhaApp';
CREATE USER IF NOT EXISTS 'app_pets'@'127.0.0.1' IDENTIFIED BY '$senhaApp';
ALTER USER 'app_pets'@'localhost' IDENTIFIED BY '$senhaApp';
ALTER USER 'app_pets'@'127.0.0.1' IDENTIFIED BY '$senhaApp';
GRANT ALL PRIVILEGES ON pets_db.* TO 'app_pets'@'localhost';
GRANT ALL PRIVILEGES ON pets_db.* TO 'app_pets'@'127.0.0.1';
FLUSH PRIVILEGES;
"@
}
finally {
    $senhaAdmin = $null
}

$bytes = New-Object byte[] 48
[System.Security.Cryptography.RandomNumberGenerator]::Create().GetBytes($bytes)
$chaveJwt = [Convert]::ToBase64String($bytes)
$conexao = "Server=$Servidor;Port=$Porta;Database=pets_db;User=app_pets;Password=$senhaApp"

dotnet user-secrets set "Database:Provider" "MySql" --project $projeto | Out-Null
dotnet user-secrets set "ConnectionStrings:ConexaoBanco" $conexao --project $projeto | Out-Null
dotnet user-secrets set "Jwt:Chave" $chaveJwt --project $projeto | Out-Null
dotnet user-secrets set "Jwt:Issuer" "PetsAPI" --project $projeto | Out-Null
dotnet user-secrets set "Jwt:Audience" "ThunderPets" --project $projeto | Out-Null
dotnet user-secrets set "Jwt:ExpiracaoMinutos" "60" --project $projeto | Out-Null
dotnet user-secrets set "Mediador:EmailAutorizado" "mediador.teste@thunderpets.local" --project $projeto | Out-Null
dotnet user-secrets set "Mediador:CodigoConvite" "CONVITE-TESTE" --project $projeto | Out-Null

Push-Location $raiz
try {
    dotnet ef database update --project $projeto
    if ($LASTEXITCODE -ne 0) {
        dotnet tool install --global dotnet-ef --version 9.0.0
        dotnet ef database update --project $projeto
        if ($LASTEXITCODE -ne 0) { throw "Nao foi possivel criar as tabelas." }
    }
}
finally {
    Pop-Location
}

$quantidadeFinal = Invoke-Mysql -Exe $mysql -Usuario "app_pets" -Senha $senhaApp -Banco "pets_db" -Comando "SELECT COUNT(*) FROM Usuarios;"
if ([int]"$quantidadeFinal".Trim() -eq 0) {
    if ($Porta -eq 3309) { throw "Porta 3309 bloqueada." }
    $caminhoSql = $sqlDados.Replace("\", "/")
    $env:MYSQL_PWD = $senhaApp
    try {
        & $mysql --protocol=TCP -h $Servidor -P $Porta -u app_pets --default-character-set=utf8mb4 pets_db -e "source $caminhoSql"
        if ($LASTEXITCODE -ne 0) { throw "Nao foi possivel importar os dados de demonstracao." }
    }
    finally {
        Remove-Item Env:MYSQL_PWD -ErrorAction SilentlyContinue
    }
}

Write-Output "MySQL pronto em ${Servidor}:${Porta}, banco pets_db."
Write-Output "Abra PetsAPI.slnx no Visual Studio e inicie o perfil https."
Write-Output "Swagger: https://localhost:7032/swagger"
