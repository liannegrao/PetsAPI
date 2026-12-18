# PetsAPI

API ASP.NET Core do ThunderPets (`net10.0`). O repositório GitHub desta API é [liannegrao/PetsAPI](https://github.com/liannegrao/PetsAPI). A branch `master` usa somente MySQL. O Render só conecta no MySQL depois que a connection string for colada no painel. Não coloque senhas reais, hashes originais nem o `usuarios.json` neste repositório.

## Instalar em outro computador

O banco é somente MySQL. O GitHub não traz as pessoas nem os hashes. Quem for restaurar recebe, por fora do Git, os quatro arquivos originais: `usuarios.json`, `pets.json`, `solicitacoesadocao.json` e `depoimentos.json`. Eles têm 7 usuários, 15 animais, 5 solicitações, os mesmos IDs, perfis, status, relacionamentos e hashes. `depoimentos.json` pode estar vazio.

1. Clone a branch `master`:

```powershell
git clone https://github.com/liannegrao/PetsAPI.git
cd PetsAPI
```

2. Coloque os quatro JSON numa pasta local e prepare o MySQL na porta `3306`. O script cria `pets_db`, o usuário `app_pets`, as tabelas e importa esses arquivos sem pedir novo cadastro. Na porta `3309`, ou se os user-secrets já apontarem para ela, ele para. Se `pets_db` já tiver usuários, ele também para, sem substituir registros.

```powershell
powershell -ExecutionPolicy Bypass -File .\DadosPetAPI\preparar.ps1 -PastaDados "C:\caminho\dos\json"
```

3. Abra `PetsAPI.slnx` no Visual Studio e inicie com F5 no perfil `https`. A API fica em `https://localhost:7032` e `http://localhost:5007`. O Swagger abre em `https://localhost:7032/swagger`. O login usa o e-mail e a senha originais de cada pessoa. Essas senhas não estão no repositório.

Em um MySQL novo e vazio, `Update-Database` (ou `dotnet ef database update`) aplica `InitialCreate` e depois `SeedDadosIniciais`. As tabelas nascem com 7 usuários, 15 animais, 5 solicitações e nenhum depoimento, com os IDs, status, características e datas dos registros originais. Os usuários publicados no repositório usam nome e e-mail de exemplo. A senha desses usuários é `ThunderPets-Seed-2026`. Para entrar, use uma conta ativa: `mediador3@exemplo.local`, `adotante5@exemplo.local` ou `doador6@exemplo.local`. Não execute esse `Update-Database` no banco do SENAI, porta `3309`: esses IDs já existem e o `INSERT` conflitaria com a chave primária. O script acima, em um computador novo, substitui só essa semente de exemplo pelos quatro JSON originais.

A senha do usuário MySQL `app_pets`, só neste computador novo, é `PetsTeste-2026`. A chave JWT fica apenas nos user-secrets locais.

Fotos cujo endereço é `https://localhost:7032/api/Pets/imagens/...` só abrem na máquina em que o arquivo foi enviado. As raças do catálogo usam as URLs públicas que já estão nos registros.

## Rodar no computador

1. MySQL local continua em `127.0.0.1:3309`, banco `pets_db`. Não apague esses dados.
2. Os segredos locais ficam no user-secrets do projeto (`UserSecretsId` no `PetsAPI.csproj`), fora do Git. Não apague esse arquivo.
3. Na pasta do projeto web:

```powershell
cd PetsAPI
dotnet run --launch-profile https
```

As portas locais não mudam: `https://localhost:7032` e `http://localhost:5007`. O Angular de desenvolvimento usa `https://localhost:7032/api`. O CORS de Development aceita `http://localhost:4200`.

Swagger, em Development: `https://localhost:7032/swagger`.

Em Development a foto do pet continua sendo gravada em `%LOCALAPPDATA%\ThunderPets\Imagens`. As rotas seguem `POST /api/Pets/upload` e `GET /api/Pets/imagens/{nome}`.

## Variáveis de ambiente

O ASP.NET Core lê a configuração com `__` no lugar de `:`.

| Nome | Chave no código | Obrigatória em produção |
| --- | --- | --- |
| `Database__Provider` | `Database:Provider` | Sim. `MySql` no computador e em produção |
| `ConnectionStrings__ConexaoBanco` | `ConnectionStrings:ConexaoBanco` | Sim |
| `Jwt__Chave` | `Jwt:Chave` | Sim. Base64 com pelo menos 32 bytes |
| `Jwt__Issuer` | `Jwt:Issuer` | Não. Padrão `PetsAPI` |
| `Jwt__Audience` | `Jwt:Audience` | Não. Padrão `ThunderPets` |
| `Jwt__ExpiracaoMinutos` | `Jwt:ExpiracaoMinutos` | Não. Padrão `60` |
| `Mediador__EmailAutorizado` | `Mediador:EmailAutorizado` | Sim, para cadastrar mediador |
| `Mediador__CodigoConvite` | `Mediador:CodigoConvite` | Sim, para cadastrar mediador |
| `Apis__DogApiKey` | `Apis:DogApiKey` | Sim, para a Dog API |
| `Apis__CatApiKey` | `Apis:CatApiKey` | Sim, para a Cat API |
| `Cors__Origins` | `Cors:Origins` | Sim. Origem do site Angular, sem barra no final. Várias origens separadas por vírgula |
| `Cors__Origins__0` | `Cors:Origins[0]` | Alternativa ao item anterior, um valor por índice |
| `ASPNETCORE_ENVIRONMENT` | ambiente | A imagem Docker já define `Production` |
| `PORT` | porta HTTP | O Render preenche sozinho. A imagem escuta `http://0.0.0.0:${PORT:-10000}` |
| `Imagens__Provedor` | `Imagens:Provedor` | Vazio usa disco. `Cloudinary` exige as três variáveis abaixo |
| `Imagens__Cloudinary__CloudName` | `Imagens:Cloudinary:CloudName` | Só com Cloudinary |
| `Imagens__Cloudinary__ApiKey` | `Imagens:Cloudinary:ApiKey` | Só com Cloudinary |
| `Imagens__Cloudinary__ApiSecret` | `Imagens:Cloudinary:ApiSecret` | Só com Cloudinary |

O arquivo `.env.example` lista esses nomes e não tem valores. Não commite um `.env` preenchido.

No computador e no Render, `Database__Provider` fica `MySql`. A connection string do user-secrets, neste computador do SENAI CIMATEC, continua em `127.0.0.1`, porta `3309`, banco `pets_db`. Em outro computador a porta usual é `3306`, como em `secrets.example.json`. No Render, cole a connection string MySQL no painel. Sem valores reais:

```text
Server=127.0.0.1;Port=3309;Database=pets_db;User=USUARIO;Password=SENHA
```

## Docker

Na raiz deste repositório, com o Docker em execução:

```powershell
docker build -t petsapi .
docker run --rm -p 10000:10000 --env-file .env petsapi
```

Crie o `.env` só na sua máquina, a partir de `.env.example`. Não o envie ao Git. A imagem não usa o certificado local nem as portas 7032/5007. `dotnet run` no Visual Studio continua igual.

Saúde do processo: `GET /health`.

## Publicar no Render

Não é preciso criar outro repositório. Use `liannegrao/PetsAPI`.

| Campo | Valor |
| --- | --- |
| Tipo | Web Service |
| Repositório | `liannegrao/PetsAPI` |
| Branch | `master` |
| Root Directory | vazio (raiz do repositório) |
| Runtime | Docker |
| Dockerfile Path | `Dockerfile` |
| Docker Build Context | `.` |
| Instance type | Free |
| Health Check Path | `/health` |

Crie as variáveis da tabela acima no painel. O Render já define `PORT`. Defina `Cors__Origins` com a URL `https://` do site estático do Angular, quando ela existir.

O arquivo `render.yaml` descreve o mesmo serviço para um Blueprint. Os segredos estão com `sync: false` para serem colados no painel, não no arquivo.

## Banco MySQL

O MySQL local fica em `127.0.0.1:3309`, banco `pets_db`. Não rode `DROP DATABASE`, `EnsureDeleted` nem `dotnet ef database drop`. Não recrie a migration `Migrations/20261204164219_InitialCreate` se ela já estiver em `__efmigrationshistory`.

No Render, confira:

| Variável | Valor |
| --- | --- |
| `Database__Provider` | `MySql` |
| `ConnectionStrings__ConexaoBanco` | a connection string MySQL, colada no painel |

O `render.yaml` deixa `Database__Provider` como `MySql`. A connection string continua em branco no repositório. A API não cria nem apaga tabelas ao iniciar, então `SeedDadosIniciais` não roda no deploy. Essa migration só deve ser aplicada em um MySQL vazio. Em um banco que já tenha os mesmos IDs, o `INSERT` conflita com a chave primária.

## Fotos

Em Development o upload grava no disco local e devolve a URL de `GET /api/Pets/imagens/{nome}`. Um `foto_url` já salvo no MySQL que aponta para essa rota continua abrindo nesta máquina, porque o arquivo segue em `%LOCALAPPDATA%\ThunderPets\Imagens`.

No Render o disco some a cada restart. Enquanto `Imagens__Provedor` estiver vazio, o upload ainda funciona, mas a foto não sobrevive a um novo deploy.

Para persistir de graça, crie você mesmo uma conta free no Cloudinary e preencha:

```text
Imagens__Provedor=Cloudinary
Imagens__Cloudinary__CloudName=
Imagens__Cloudinary__ApiKey=
Imagens__Cloudinary__ApiSecret=
```

Aí o `POST /api/Pets/upload` em Production guarda a imagem no Cloudinary e salva o `secure_url` em `foto_url`. Essa URL continua válida sem o disco do Render. O `GET /api/Pets/imagens/{nome}` permanece para os arquivos que ainda estão no disco. Fotos antigas cujo `foto_url` é `https://localhost:7032/...` só resolvem no computador local; no site público é preciso enviar a foto de novo depois que o Cloudinary estiver configurado. Não copie credencial antiga de Cloudinary para o repositório.

## Angular

O front em desenvolvimento continua em `https://localhost:7032/api`. Em produção o arquivo `environment.production.ts` tem o token `__THUNDERPETS_API_URL__`. No site estático, a variável `THUNDERPETS_API_URL` deve ser a origem da API mais `/api`, sem barra no final. Exemplo de formato: `https://petsapi.onrender.com/api`.
