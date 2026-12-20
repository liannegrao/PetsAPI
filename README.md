# PetsAPI

API ASP.NET Core do ThunderPets (`net10.0`). O repositório GitHub desta API é [liannegrao/PetsAPI](https://github.com/liannegrao/PetsAPI). A branch `master` usa somente MySQL. O Render só conecta no MySQL depois que a connection string for colada no painel. Não coloque senhas reais, hashes originais nem o `usuarios.json` neste repositório.

## Instalar em outro computador

O banco é somente MySQL, sempre `pets_db`. Não crie outro banco e não mude a porta do servidor MySQL. No computador pessoal a porta usual é `3306`. No laboratório SENAI a porta usual é `3309`. Cada máquina guarda a própria porta, o próprio usuário, a própria senha e as próprias chaves TheDogAPI e TheCatAPI no user-secrets do projeto. Esses valores ficam fora do Git. Não copie senha, chave de API, chave JWT, `usuarios.json` nem `secrets.json` para o repositório, para o `README.md` ou para o `appsettings.json`.

No Visual Studio, o perfil `https` usa o ambiente Development. Nesse ambiente o `WebApplication.CreateBuilder` carrega o user-secrets (`UserSecretsId` no `PetsAPI.csproj`) e esses valores têm prioridade sobre o `appsettings.json`. Na primeira execução, se ainda não houver chave JWT, a API grava uma em `PetsAPI/appsettings.Local.json`. Esse arquivo fica fora do Git.

Se `pets_db` já tiver registros, dados, usuários e senhas permanecem como estão. Não rode migration, `dotnet ef`, `Update-Database` nem `SeedDadosIniciais` em um banco que já tem dados.

1. Clone a branch `master`:

```powershell
git clone https://github.com/liannegrao/PetsAPI.git
cd PetsAPI
```

2. Configure esta máquina. O script pergunta a porta `3306` ou `3309` (sugestão padrão: `3306` em computador pessoal), o servidor (`127.0.0.1`), o banco `pets_db`, o usuário e a senha do MySQL, e as chaves da Dog API e da Cat API. A senha e as chaves não aparecem na tela. Também é possível informar `-Porta 3306` ou `-Porta 3309`. O script grava somente o user-secrets local, pode testar se a porta responde e, se `pets_db` já existir, só lê a quantidade de registros. Não altera o MySQL, não cria banco, não aplica migration e não apaga dados.

```powershell
powershell -ExecutionPolicy Bypass -File .\configurar.ps1
powershell -ExecutionPolicy Bypass -File .\configurar.ps1 -Porta 3306
powershell -ExecutionPolicy Bypass -File .\configurar.ps1 -Porta 3309
powershell -ExecutionPolicy Bypass -File .\configurar.ps1 -Ajuda
```

3. Só se `pets_db` ainda estiver vazio nesta máquina, prepare a carga de demonstração. O `preparar.ps1` escolhe a porta `3309` se ela responder e, senão, a `3306`. Também aceita `-Porta 3306` ou `-Porta 3309`. Ele pede a senha de administrador. Se o banco estiver vazio, cria o usuário de demonstração sem trocar senha já existente e aplica `InitialCreate` com `SeedDadosIniciais`. Se `pets_db` já tiver registros, termina sem alterar nada. Não use esse script para apagar ou reimportar um banco que já tem dados.

```powershell
powershell -ExecutionPolicy Bypass -File .\DadosPetAPI\preparar.ps1
powershell -ExecutionPolicy Bypass -File .\DadosPetAPI\preparar.ps1 -Porta 3309
```

4. Abra `PetsAPI.slnx` no Visual Studio e inicie com F5 no perfil `https`. A API fica em `https://localhost:7032` e `http://localhost:5007`. O Swagger abre em `https://localhost:7032/swagger`.

5. Em um banco que estava vazio, a carga inicial tem 7 usuários, 15 animais, 5 solicitações e nenhum depoimento. A senha desses usuários é `ThunderPets-Seed-2026`. Para entrar, use uma conta ativa: `mediador3@exemplo.local`, `adotante5@exemplo.local` ou `doador6@exemplo.local`. O mediador da carga inicial permanece. O `Update-Database` não roda quando `pets_db` já possui registros, na porta `3306` ou na `3309`.

Um mediador novo informa o próprio nome, e-mail e senha em `POST /api/Auth/cadastro`, com `role` `mediador`, `lgpd` verdadeiro e o `codigoConvite` configurado no backend. A validação do convite fica só na API: o código vem do user-secrets (`Mediador:CodigoConvite`) no computador e de `Mediador__CodigoConvite` no Render. Qualquer e-mail pode se cadastrar como mediador quando o convite confere. Não grave o código no Git, no `README.md`, no frontend nem no `appsettings.json`. Senha curta, e-mail repetido, convite inválido ou falta de consentimento continuam recusados.

Os quatro JSON originais (`usuarios.json`, `pets.json`, `solicitacoesadocao.json` e `depoimentos.json`) continuam fora do Git. O `usuarios.json` nunca deve ser commitado: ele tem nomes, e-mails e hashes.

Depois do clone, de `.\configurar.ps1` e de `Update-Database` (ou de `.\DadosPetAPI\preparar.ps1` em um banco vazio), a carga inicial ainda tem os 7 usuários de demonstração `@exemplo.local`. Para recolocar os 7 usuários originais, rode o importador. Ele lê `ConnectionStrings:ConexaoBanco` no user-secrets desta máquina, então usa a porta `3306` ou `3309` já configurada. Não mude a porta do MySQL.

```powershell
powershell -ExecutionPolicy Bypass -File .\importar-dados.ps1
powershell -ExecutionPolicy Bypass -File .\importar-dados.ps1 -PastaDados "C:\caminho\dos\json"
powershell -ExecutionPolicy Bypass -File .\importar-dados.ps1 -Ajuda
```

Sem `-PastaDados`, o script procura `DadosPetAPI\usuarios.json`. Esse arquivo permanece privado e fora do Git. Antes de gravar, o script faz um backup completo de `pets_db` em `Documentos\ThunderPets\backup`, fora do repositório, e valida o dump. A troca dos IDs 1 a 7 ocorre em uma única transação: nomes, e-mails, hashes, telefones, perfis, fotos, datas e `Ativo` voltam a ser os do JSON. Os animais e as solicitações não são apagados. Contas extras, como um cadastro local de ID 8, permanecem. Se os IDs 1 a 7 já forem os usuários originais, nada é reescrito. Se a validação falhar, a transação é desfeita.

Quem ainda tiver os quatro JSON e um banco que nunca recebeu registros também pode usar `-PastaDados` no `preparar.ps1`. Não use esse caminho para reimportar um `pets_db` que já tem dados.

```powershell
powershell -ExecutionPolicy Bypass -File .\DadosPetAPI\preparar.ps1 -PastaDados "C:\caminho\dos\json"
```

Fotos cujo endereço é `https://localhost:7032/api/Pets/imagens/...` só abrem na máquina em que o arquivo foi enviado. As raças do catálogo usam as URLs públicas que já estão nos registros.

## Rodar no computador

1. Use a porta já configurada nesta máquina: `3306` no computador pessoal ou `3309` no SENAI. O banco continua `pets_db`. Não apague esses dados e não mude a porta do MySQL.
2. Os segredos locais ficam no user-secrets do projeto (`UserSecretsId` no `PetsAPI.csproj`), fora do Git. Não apague esse arquivo. Para gravar de novo a porta, a senha ou as chaves das APIs, rode `.\configurar.ps1`.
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
| `Mediador__EmailAutorizado` | `Mediador:EmailAutorizado` | Não. O cadastro de mediador não depende de um único e-mail |
| `Mediador__CodigoConvite` | `Mediador:CodigoConvite` | Sim, no computador e em produção. Fica só no user-secrets ou no painel |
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

No computador e no Render, `Database__Provider` fica `MySql`. A connection string fica no user-secrets de cada máquina: porta `3306` no computador pessoal e porta `3309` no SENAI CIMATEC, sempre em `127.0.0.1` e no banco `pets_db`. No Render, cole a connection string MySQL no painel. Sem valores reais:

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

O MySQL local fica em `127.0.0.1`, banco `pets_db`, na porta `3306` ou `3309` conforme a máquina. Não rode `DROP DATABASE`, `EnsureDeleted` nem `dotnet ef database drop`. Não recrie a migration `Migrations/20261204164219_InitialCreate` se ela já estiver em `__efmigrationshistory`. Em um banco que já tem registros, não aplique migration.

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

Aí o `POST /api/Pets/upload` em Production guarda a imagem no Cloudinary e salva o `secure_url` em `foto_url`. Essa URL continua válida sem o disco do Render. O `GET /api/Pets/imagens/{nome}` permanece para os arquivos que ainda estão no disco. Não copie credencial antiga de Cloudinary para o repositório.

Em Production a API reescreve `foto_url` local para o endereço público da própria API, por exemplo `https://petsapi-wt0w.onrender.com/api/Pets/imagens/...`. A resposta de Production não devolve `localhost`. O arquivo antigo ainda precisa existir no disco do Render, ou a foto precisa ser enviada de novo depois que o Cloudinary estiver configurado. O Plano B em Development continua devolvendo `https://localhost:7032/api/Pets/imagens/...`.

## Histórico de migrations em produção

O banco remoto `db88369` (MariaDB 10.11.19) recebeu o schema da migration publicada e a importação autorizada dos registros locais. `SeedDadosIniciais` não foi executado: os inserts dessa migration não rodaram. O histórico aplicado em produção ficou assim:

| MigrationId | ProductVersion | O que ocorreu em produção |
| --- | --- | --- |
| `20261204164219_InitialCreate` | schema publicado | Tabelas `Usuarios`, `Pets`, `SolicitacoesAdocao`, `Depoimentos` e `__EFMigrationsHistory` |
| `20261218174240_SeedDadosIniciais` | registrado só no histórico | Sem carga seed. Os registros vieram da importação autorizada de `pets_db` |

Não rode `Update-Database`, `dotnet ef` nem `SeedDadosIniciais` em `db88369` nem em um `pets_db` que já tenha dados.

## Angular

O front em desenvolvimento continua em `https://localhost:7032/api`. Em produção o arquivo `environment.production.ts` tem o token `__THUNDERPETS_API_URL__`. No site estático, a variável `THUNDERPETS_API_URL` deve ser a origem da API mais `/api`, sem barra no final. Exemplo de formato: `https://petsapi.onrender.com/api`.
