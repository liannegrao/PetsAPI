# PetsAPI

API ASP.NET Core do ThunderPets (`net10.0`). O repositório GitHub desta API é [liannegrao/PetsAPI](https://github.com/liannegrao/PetsAPI), branch `master`. Não coloque senhas, chaves JWT, connection strings nem códigos de convite neste repositório.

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

Formato da connection string, sem valores reais:

```text
Server=HOST;Port=3306;Database=pets_db;User ID=USUARIO;Password=SENHA;SslMode=Required;
```

Use `SslMode=Required` quando o MySQL externo exigir TLS. No computador, o user-secrets continua apontando para `127.0.0.1` na porta `3309`.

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

## MySQL externo

Crie você mesmo um MySQL 8 gratuito, com acesso remoto. Uma opção sem custo é o plano Always Free do Oracle Cloud (MySQL HeatWave). Qualquer outro MySQL 8 com conexão remota e TLS serve. Este projeto não criou conta e não contratou banco pago.

O banco local `pets_db` em `127.0.0.1:3309` permanece. Não rode `DROP DATABASE` nele e não use `dotnet ef database drop`.

As tabelas, os relacionamentos e a migration `InitialCreate` continuam os mesmos.

1. Exporte o banco local (o cliente pede a senha; não grave a senha no comando que for parar no Git):

```powershell
mysqldump -h 127.0.0.1 -P 3309 -u USUARIO -p --single-transaction --routines --triggers pets_db > pets_db.sql
```

2. No servidor externo, crie um banco vazio chamado `pets_db` se o provedor ainda não tiver criado. Importe:

```powershell
mysql -h HOST -P PORTA -u USUARIO -p --ssl-mode=REQUIRED pets_db < pets_db.sql
```

3. Migrations:

- Se o dump levou as tabelas e a tabela `__EFMigrationsHistory`, o schema já está em dia. Não rode a migration de novo.
- Se o banco externo estiver vazio, ou se no futuro faltar uma migration nova, aplique só o que estiver pendente:

```powershell
$env:ASPNETCORE_ENVIRONMENT = "Production"
$env:ConnectionStrings__ConexaoBanco = "colar aqui, sem commitar"
dotnet ef database update --project PetsAPI/PetsAPI.csproj
```

`database update` aplica migrations pendentes. Não apaga tabelas que já existem. Se a ferramenta `dotnet-ef` não estiver instalada: `dotnet tool install --global dotnet-ef --version 9.0.0`.

Libere no firewall do MySQL o acesso a partir do Render. Sem isso a API sobe e falha ao abrir a conexão.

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
