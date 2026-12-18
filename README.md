# PetsAPI

API ASP.NET Core do ThunderPets (`net10.0`). O repositório GitHub desta API é [liannegrao/PetsAPI](https://github.com/liannegrao/PetsAPI). A versão para testar em outro computador está na branch `cursor/mysql-exclusivo-dados-teste`. A branch `master` e o deploy do Render não são alterados por essa versão. Não coloque senhas reais, chaves JWT, connection strings nem códigos de convite neste repositório.

## Instalar em outro computador

O banco continua sendo somente MySQL. `dados_teste.sql` restaura os animais, as solicitações e os mesmos ids, status e relacionamentos. As contas de acesso desse script são de teste, para o repositório público não levar nomes, e-mails, telefone nem hashes originais. Os dados originais permanecem só no ambiente privado. `depoimentos.json` está vazio, então não há depoimentos para inserir.

1. Clone o repositório e a branch de teste:

```powershell
git clone -b cursor/mysql-exclusivo-dados-teste https://github.com/liannegrao/PetsAPI.git
```

2. Abra `PetsAPI.slnx` no Visual Studio, com o projeto `PetsAPI` e o perfil `https` (`https://localhost:7032` e `http://localhost:5007`).
3. Configure o MySQL em `127.0.0.1`. Em um computador comum a porta é `3306`. No SENAI CIMATEC o servidor já usado escuta na `3309`. A porta entra só na connection string. Num MySQL novo, troque `TROQUE_A_SENHA` em `DadosPetAPI/configuracao_mysql.sql` e execute o arquivo como administrador. Ele cria o banco `pets_db` e o usuário `app_pets`. Não execute esse arquivo no banco que já tem os dados do ambiente privado.
4. Configure os user-secrets a partir de `secrets.example.json`. Use a mesma senha escolhida no script. Quem está na porta `3309` troca `Port=3306` por `Port=3309`. Preencha `Jwt:Chave` com um Base64 de pelo menos 32 bytes, `Mediador:EmailAutorizado` com `mediador.teste@thunderpets.local` e um `Mediador:CodigoConvite` escolhido por você. As chaves de Dog API e Cat API ficam vazias até serem necessárias.

```powershell
cd PetsAPI
dotnet user-secrets set "ConnectionStrings:ConexaoBanco" "Server=127.0.0.1;Port=3306;Database=pets_db;User=app_pets;Password=SUA_SENHA"
dotnet user-secrets set "Jwt:Chave" "SUA_CHAVE_BASE64"
dotnet user-secrets set "Mediador:EmailAutorizado" "mediador.teste@thunderpets.local"
dotnet user-secrets set "Mediador:CodigoConvite" "SEU_CONVITE"
```

5. Com o `pets_db` ainda vazio, execute a migration `PetsAPI/Migrations/20261204164219_InitialCreate.cs`. Não rode este comando no banco do SENAI CIMATEC.

```powershell
dotnet tool install --global dotnet-ef --version 9.0.0
dotnet ef database update --project PetsAPI
```

6. Restaure os dados cadastrados importando `DadosPetAPI/dados_teste.sql` nesse `pets_db`.
7. Execute e teste a API pelo Swagger. No Visual Studio, inicie com F5 no perfil `https` e abra `https://localhost:7032/swagger`. Confira `GET /health`. Em `POST /api/Auth/login`, entre com uma das contas abaixo. O corpo usa `email` e `password`. Copie o token retornado, clique em Authorize e informe `Bearer` seguido do token. Com o mediador, consulte os animais. Com o adotante, consulte as solicitações. Com o doador, consulte os próprios animais.

| Perfil | E-mail | Senha |
| --- | --- | --- |
| Mediador | `mediador.teste@thunderpets.local` | `Mediador-Teste-2026` |
| Adotante | `adotante.teste@thunderpets.local` | `Adotante-Teste-2026` |
| Doador | `doador.teste@thunderpets.local` | `Doador-Teste-2026` |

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

O `render.yaml` deixa `Database__Provider` como `MySql`. A connection string continua em branco no repositório. A API não cria nem apaga tabelas ao iniciar.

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
