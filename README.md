# PetsAPI

API ASP.NET Core do ThunderPets (`net10.0`). O repositório GitHub desta API é [liannegrao/PetsAPI](https://github.com/liannegrao/PetsAPI). A branch `master` usa somente MySQL. O Render só conecta no MySQL depois que a connection string for colada no painel. Não coloque senhas reais, hashes originais nem o `usuarios.json` neste repositório.

## Apresentação do ThunderPets

O ThunderPets é uma plataforma de adoção de cães e gatos. A PetsAPI concentra o cadastro, a autenticação, os animais, as solicitações de adoção e os depoimentos. Há três perfis: adotante, doador e mediador.

O sistema tem dois planos de interface, com a mesma API e as mesmas regras:

- **Plano A:** front-end Angular, publicado na Vercel.
- **Plano B:** páginas HTML, CSS e JavaScript em `PetsAPI/wwwroot`, servidas pela própria API.

Um professor ou colega consegue baixar este repositório e executar o sistema em outro computador com o MySQL local, as próprias chaves da TheDogAPI e da TheCatAPI e as contas de demonstração. Não é necessário usar credenciais, arquivos privados nem o banco pessoal de quem desenvolveu o projeto.

## Objetivo do sistema

Aproximar doadores e adotantes de cães e gatos, com um mediador acompanhando cadastros, solicitações e depoimentos para garantir uma adoção segura.

## Sobre o projeto

A PetsAPI é a API REST do ThunderPets. Usa MySQL, autenticação JWT e a TheDogAPI e a TheCatAPI para o catálogo de raças. Também serve as páginas do Plano B e atende o Angular do Plano A.

## Planos de implantação

Os dois planos usam a mesma PetsAPI, as mesmas rotas e as mesmas regras de negócio.

### Plano A

O Plano A é o front-end Angular. Em produção ele conversa com a PetsAPI no Render, e a API grava os dados no MariaDB remoto.

- Site: https://thunder-pets-v1-2.vercel.app
- Repositório do front: [liannegrao/ThunderPets-v1.2](https://github.com/liannegrao/ThunderPets-v1.2)
- API: https://petsapi-wt0w.onrender.com
- Banco: MariaDB 10.11 remoto
- Em desenvolvimento, o Angular sobe em `http://localhost:4200` e chama `https://localhost:7032/api`

### Plano B

O Plano B é a interface em HTML, CSS e JavaScript dentro de `PetsAPI/wwwroot`. A própria PetsAPI serve essas páginas. No computador, o banco é o MySQL local `pets_db`. Publicado no Render, o Plano B usa a mesma API e o MariaDB remoto.

- Páginas: `/`, `/cadastro.html`, `/painel-adotante.html`, `/painel-doador.html` e `/painel-mediador.html`
- Local: https://localhost:7032
- Publicado junto com a API: https://petsapi-wt0w.onrender.com
- O JavaScript chama `/api` na mesma origem da página

## Ambientes locais do MySQL

O banco local se chama sempre `pets_db`, em `127.0.0.1`. A porta muda conforme a máquina. Não troque a porta do servidor MySQL.

| Ambiente | Porta | Quando usar |
| --- | --- | --- |
| Computador pessoal | `3306` | Desenvolvimento fora do laboratório |
| SENAI CIMATEC | `3309` | Desenvolvimento no laboratório |

A porta, o usuário, a senha e as chaves das APIs ficam no user-secrets desta máquina, fora do Git. O script `.\configurar.ps1 -Porta 3306` ou `.\configurar.ps1 -Porta 3309` grava esses valores. As instruções completas continuam em **Instalar em outro computador**.

## Links do sistema online

| Recurso | Endereço |
| --- | --- |
| Plano A (Angular na Vercel) | https://thunder-pets-v1-2.vercel.app |
| Plano B e API no Render | https://petsapi-wt0w.onrender.com |
| Saúde da API | https://petsapi-wt0w.onrender.com/health |
| Animais disponíveis | https://petsapi-wt0w.onrender.com/api/Pets/disponiveis |
| Repositório da API | https://github.com/liannegrao/PetsAPI |
| Repositório do Angular | https://github.com/liannegrao/ThunderPets-v1.2 |

O plano free do Render dorme sem uso; a primeira requisição pode levar cerca de 30 a 60 segundos. Em Production o Swagger fica desligado. Os testes online são feitos pelo Postman, com o cabeçalho `Authorization: Bearer <token>` nas rotas protegidas.

## Testes locais com Swagger

No computador, a ferramenta principal de testes é o Swagger. Ele só abre em Development.

1. Suba a API com o perfil `https`.
2. Abra https://localhost:7032/swagger
3. Chame `POST /api/Auth/login` e copie o `token` da resposta.
4. Clique em **Authorize** e informe somente o token, sem a palavra `Bearer`.
5. Execute as rotas protegidas. O Swagger envia `Authorization: Bearer <token>`.

O Postman continua disponível para os testes em Production, onde o Swagger não existe.

## Situação da publicação

| Item | Situação |
| --- | --- |
| PetsAPI no Render | Publicada. `GET /health` responde `{"status":"ok"}`. |
| MariaDB remoto | Em uso pela API publicada. |
| Plano B (`wwwroot`) no Render | Publicado. Login, cadastro e os três painéis abrem no endereço da API. |
| Plano A (Angular na Vercel) | Publicado em https://thunder-pets-v1-2.vercel.app. A vitrine lista os animais disponíveis da API. |
| Rotas públicas da API | Disponíveis: saúde, animais disponíveis, espécie, matching, catálogo, raças e depoimentos aprovados. |
| Rotas protegidas da API | Disponíveis com JWT: cadastro de animal, adoção, depoimentos, perfil e gestão do mediador. |
| Swagger | Disponível só em Development, no computador. |
| MySQL local `3306` e `3309` | Disponível no computador pessoal e no SENAI, depois da configuração da máquina. |
| Cloudinary | Opcional. Sem esse provedor, a foto enviada no Render fica no disco temporário do serviço. |
| Documentação do Sprint 04 | Faz parte deste repositório. A publicação no GitHub depende do commit e do push autorizados. |

## Tecnologias utilizadas

| Tecnologia | Uso |
| --- | --- |
| C# / ASP.NET Core (.NET 10) | API REST. O `PetsAPI.csproj` aponta para `net10.0`. O Docker usa `sdk:10.0` e `aspnet:10.0`. |
| MySQL | Banco da aplicação. Em produção, MariaDB 10.11, compatível. |
| Entity Framework Core 9 + Pomelo | Persistência. Pacotes `Microsoft.EntityFrameworkCore.Design` 9.0.0, `Microsoft.EntityFrameworkCore.Tools` 9.0.0 e `Pomelo.EntityFrameworkCore.MySql` 9.0.0. |
| JWT Bearer | Autenticação. Pacote `Microsoft.AspNetCore.Authentication.JwtBearer` 10.0.15. |
| PasswordHasher | Hash da senha no cadastro e na conferência do login. |
| Swagger (Swashbuckle) | Ferramenta principal de testes locais, só em Development. Pacote `Swashbuckle.AspNetCore` 10.3.1. |
| TheDogAPI e TheCatAPI | Catálogo de raças de cães e gatos. |
| Cloudinary | Armazenamento opcional das fotos em Production. |
| HTML, CSS e JavaScript | Plano B, páginas em `wwwroot`. |
| Angular | Plano A, front-end publicado na Vercel. |
| Docker | Imagem de publicação. |
| Render | Hospedagem da API e do Plano B. |
| Vercel | Hospedagem do Plano A. |
| Git / GitHub | Versionamento. |
| Postman | Testes das rotas em Production. |
| Visual Studio | Abertura de `PetsAPI.slnx` e execução com F5 no perfil `https`. |

## Arquitetura do sistema

- `Controllers`: rotas HTTP e autorização por perfil.
- `Services`: regras de cadastro, animais, adoção, depoimentos, catálogo e fotos.
- `Repositories`: acesso ao MySQL.
- `Models`: entidades `Usuario`, `Pet`, `SolicitacaoAdocao` e `Depoimento`.
- `DTOs`: dados de entrada e saída da API.
- `Data`: contexto do Entity Framework e configuração de ambiente.
- `Migrations`: histórico do schema e carga de demonstração em banco vazio.
- `Filters`: filtro do Swagger para o JWT.
- `wwwroot`: páginas HTML, CSS, JavaScript e imagens estáticas do Plano B.

Fluxo local do Plano B: o navegador abre as páginas em `https://localhost:7032`, o JavaScript chama `/api`, a API valida o JWT quando a rota exige login e o Entity Framework lê ou grava `pets_db`.

Fluxo publicado do Plano A: o Angular na Vercel chama `https://petsapi-wt0w.onrender.com/api`, a API no Render usa o MariaDB remoto e o CORS aceita a origem do site Angular.

## Funcionalidades dos três perfis

### Adotante

- Consulta animais disponíveis, o catálogo de raças e o matching por energia.
- Consulta o detalhe de um animal disponível.
- Solicita a adoção de um animal disponível.
- Acompanha o histórico das próprias solicitações.
- Consulta e atualiza o próprio perfil.
- Envia depoimento e consulta os próprios depoimentos.

### Doador

- Cadastra animais, que entram como pendentes de avaliação.
- Consulta e edita os próprios animais.
- Exclui os próprios animais, desde que ainda não tenham sido adotados.
- Envia foto do animal.
- Acompanha as solicitações feitas para os próprios animais.
- Consulta e atualiza o próprio perfil.
- Envia depoimento e consulta os próprios depoimentos.

### Mediador

- Lista e consulta usuários.
- Desativa adotante ou doador. Não desativa outro mediador nem a própria conta.
- Lista todos os animais e avalia cadastros pendentes.
- Cadastra animal em nome de um doador ativo.
- Publica animal do catálogo e altera disponibilidade.
- Exclui animal que ainda não foi adotado.
- Envia foto do animal.
- Lista e avalia solicitações de adoção.
- Lista, avalia e exclui depoimentos.
- Consulta e atualiza o próprio perfil.
- Envia depoimento e consulta os próprios depoimentos.

Visitantes, sem login, consultam animais disponíveis, o catálogo de raças, o matching, as fotos públicas e os depoimentos aprovados.

## Endpoints

Rotas protegidas exigem `Authorization: Bearer <token>`. Usuário desativado é recusado mesmo com token válido.

### Saúde

| Método | Rota | Acesso | Descrição |
| --- | --- | --- | --- |
| GET | `/health` | Público | Informa se o processo está no ar. Responde `{"status":"ok"}`. |

### Auth

| Método | Rota | Acesso | Descrição |
| --- | --- | --- | --- |
| POST | `/api/Auth/cadastro` | Público | Cadastra o usuário. Devolve 201 com os dados da conta, sem token. |
| POST | `/api/Auth/login` | Público | Confere e-mail e senha e devolve o token JWT. |

### Usuarios

| Método | Rota | Acesso | Descrição |
| --- | --- | --- | --- |
| GET | `/api/Usuarios` | Mediador | Lista os usuários. |
| GET | `/api/Usuarios/{id}` | Mediador | Busca um usuário pelo identificador. |
| GET | `/api/Usuarios/me` | Logado | Devolve o perfil da conta autenticada. |
| PUT | `/api/Usuarios/me` | Logado | Atualiza nome, e-mail e telefone da própria conta. |
| DELETE | `/api/Usuarios/{id}` | Mediador | Desativa o usuário. Não desativa mediador nem a própria conta. |

### Pets

| Método | Rota | Acesso | Descrição |
| --- | --- | --- | --- |
| GET | `/api/Pets` | Público | Lista os animais disponíveis. |
| GET | `/api/Pets/disponiveis` | Público | Lista os animais disponíveis. |
| GET | `/api/Pets/especie/{especie}` | Público | Lista os disponíveis da espécie informada. |
| GET | `/api/Pets/{id}` | Logado | Busca o animal. Se ele não estiver disponível, só o mediador ou o doador dono recebem o registro. |
| GET | `/api/Pets/todos` | Mediador | Lista todos os animais, em qualquer status. |
| GET | `/api/Pets/meus` | Doador | Lista os animais do doador autenticado. |
| POST | `/api/Pets` | Doador, mediador | Cadastra o animal. O doador envia o próprio cadastro. O mediador informa um doador ativo. |
| PUT | `/api/Pets/{id}` | Doador | Atualiza um animal do próprio doador. |
| PATCH | `/api/Pets/{id}/avaliar` | Mediador | Aprova ou rejeita um animal pendente. |
| PATCH | `/api/Pets/{id}/disponibilidade` | Mediador | Altera a disponibilidade entre `disponivel` e `indisponivel`. |
| DELETE | `/api/Pets/{id}` | Doador dono ou mediador | Exclui o animal, desde que ele ainda não tenha sido adotado. |
| POST | `/api/Pets/upload` | Doador, mediador | Envia a foto do animal em `multipart/form-data`. |
| GET | `/api/Pets/imagens/{nome}` | Público | Devolve a foto gravada no disco. |
| GET | `/api/Pets/matching?energia=` | Público | Lista disponíveis compatíveis com o nível de energia informado. |

### Animais

| Método | Rota | Acesso | Descrição |
| --- | --- | --- | --- |
| GET | `/api/Animais/catalogo` | Público | Devolve o catálogo de raças usado pelo mediador e pelo adotante. |
| GET | `/api/Animais/cachorros` | Público | Lista cachorros do catálogo externo. |
| GET | `/api/Animais/gatos` | Público | Lista gatos do catálogo externo. |
| GET | `/api/Animais/racas?especie=` | Público | Lista nomes de raças. `especie` deve ser `cachorro` ou `gato`. |

### Adocao

| Método | Rota | Acesso | Descrição |
| --- | --- | --- | --- |
| GET | `/api/Adocao` | Mediador | Lista todas as solicitações. |
| GET | `/api/Adocao/pendentes` | Mediador | Lista as solicitações pendentes. |
| GET | `/api/Adocao/minhas` | Adotante | Lista as solicitações do adotante autenticado. |
| GET | `/api/Adocao/meus-pets` | Doador | Lista as solicitações dos animais do doador. |
| POST | `/api/Adocao` | Adotante | Cria a solicitação de adoção de um animal disponível. |
| PATCH | `/api/Adocao/{id}/avaliar` | Mediador | Aprova ou rejeita a solicitação pendente. |

### Depoimentos

| Método | Rota | Acesso | Descrição |
| --- | --- | --- | --- |
| GET | `/api/Depoimentos` | Público | Lista os depoimentos aprovados. |
| GET | `/api/Depoimentos/aprovados` | Público | Lista os depoimentos aprovados. |
| GET | `/api/Depoimentos/todos` | Mediador | Lista todos os depoimentos. |
| GET | `/api/Depoimentos/pendentes` | Mediador | Lista os depoimentos pendentes. |
| GET | `/api/Depoimentos/meus` | Logado | Lista os depoimentos da conta autenticada. |
| POST | `/api/Depoimentos` | Logado | Envia um depoimento, que começa pendente. |
| PATCH | `/api/Depoimentos/{id}/avaliar` | Mediador | Aprova ou rejeita o depoimento pendente. |
| DELETE | `/api/Depoimentos/{id}` | Autor ou mediador | Exclui o depoimento. |

### Exemplos de JSON

Login (`POST /api/Auth/login`) com conta de demonstração, depois da carga inicial em banco vazio:

```json
{
  "email": "adotante5@exemplo.local",
  "password": "ThunderPets-Seed-2026"
}
```

Cadastro de adotante (`POST /api/Auth/cadastro`), com dados fictícios:

```json
{
  "nome": "Ana Souza",
  "email": "ana.souza@exemplo.local",
  "password": "SenhaFicticia1",
  "role": "adotante",
  "telefone": "11988887777",
  "lgpd": true
}
```

Cadastro de mediador: os mesmos campos, com `"role": "mediador"` e `"codigoConvite"` preenchido com o código configurado no backend desta máquina. Não use um código real neste arquivo.

Solicitação de adoção (`POST /api/Adocao`):

```json
{
  "petId": 1,
  "motivacao": "Quero adotar com acompanhamento do mediador."
}
```

Depoimento (`POST /api/Depoimentos`):

```json
{
  "comentario": "O processo de adoção foi claro e acompanhado.",
  "avaliacao": 5
}
```

## Documentação funcional

As regras de negócio, os perfis e o fluxo de adoção estão em [docs/DOCUMENTACAO_FUNCIONAL.md](docs/DOCUMENTACAO_FUNCIONAL.md).

### Regras de negócio (RN01 a RN20)

**RN01.** O cadastro exige o aceite da LGPD (`lgpd` verdadeiro).

**RN02.** O e-mail do cadastro deve ser único. A API grava o e-mail em minúsculas.

**RN03.** A senha deve ter no mínimo 8 caracteres. A API guarda somente o hash, gerado com `PasswordHasher`.

**RN04.** Os perfis válidos são `adotante`, `doador` e `mediador`.

**RN05.** O cadastro de mediador exige `codigoConvite` igual ao código configurado no backend (`Mediador:CodigoConvite`). Qualquer e-mail pode se cadastrar como mediador quando o convite confere. A validação usa somente esse código.

**RN06.** O token JWT expira em 60 minutos por padrão. O prazo pode ser alterado em `Jwt:ExpiracaoMinutos`.

**RN07.** Usuário desativado não entra no login e também é bloqueado na validação do token.

**RN08.** O mediador não pode desativar outro mediador nem a si mesmo.

**RN09.** O animal precisa de nome e espécie. Sem foto válida, o cadastro comum é recusado. Animal ligado ao catálogo pode ser gravado sem essa foto obrigatória.

**RN10.** O animal cadastrado pelo doador entra com status `pendente`.

**RN11.** O ciclo usual do animal comum é: `pendente` → `aprovado` ou `rejeitado` → `disponivel` ⇄ `indisponivel` → `adotado`. Na avaliação, o mediador pode marcar `disponibilizar` e o animal aprovado passa direto a `disponivel`. Se o doador editar dados além da foto, o animal volta para `pendente`.

**RN12.** Animal comum só pode ser disponibilizado se estiver `aprovado`. Depois disso, o mediador alterna entre `disponivel` e `indisponivel`. Animal ligado ao catálogo pode alternar entre `disponivel` e `indisponivel` sem passar por `aprovado`.

**RN13.** O mediador pode cadastrar animal em nome de um doador ativo. Se escolher raça do catálogo e marcar `disponibilizar`, o animal pode ser publicado direto como `disponivel`.

**RN14.** O doador só edita e exclui os próprios animais. A edição (`PUT /api/Pets/{id}`) é exclusiva do doador dono. A exclusão pode ser feita pelo doador dono ou pelo mediador.

**RN15.** Animal adotado não pode ser excluído nem voltar a ficar disponível. Na edição, só a troca isolada da foto é aceita.

**RN16.** A foto deve ser JPG, PNG ou WEBP, com até 5 MB.

**RN17.** Só o adotante solicita adoção, e só de animal `disponivel`. O mesmo adotante não pode ter duas solicitações pendentes para o mesmo animal.

**RN18.** Só o mediador avalia a solicitação. Solicitação já avaliada não pode ser avaliada de novo. Os status aceitos são `aprovada` e `rejeitada`.

**RN19.** Ao aprovar a adoção, o animal vira `adotado` e as outras solicitações pendentes do mesmo animal são rejeitadas automaticamente. A operação usa transação com trava no animal. Conflito simultâneo devolve 409.

**RN20.** O depoimento exige comentário. A nota de 1 a 5 é opcional. O depoimento começa `pendente` e só aparece na lista pública depois de aprovado. Só o autor ou um mediador podem excluir.

## Pré-requisitos para instalação em um computador novo

- Windows com PowerShell.
- Visual Studio com a carga de trabalho ASP.NET e o SDK do .NET 10.
- MySQL Server em execução na porta `3306` ou `3309`.
- Cliente `mysql.exe` no PATH ou na pasta padrão do MySQL.
- Git, se o download for por clone.
- Conta própria e gratuita na [TheDogAPI](https://www.thedogapi.com/) e na [TheCatAPI](https://www.thecatapi.com/), para gerar as chaves desta máquina.
- Opcional: Node.js, se for executar o Angular do Plano A em `http://localhost:4200`.
- Opcional: Docker, se for testar a imagem da API.

Não use o banco, o user-secrets, o `usuarios.json` nem as chaves de outra pessoa.

## Download pelo GitHub

### Git Clone

```powershell
git clone https://github.com/liannegrao/PetsAPI.git
cd PetsAPI
```

A branch usada é `master`.

### Download ZIP

1. Abra https://github.com/liannegrao/PetsAPI
2. Clique em **Code** e depois em **Download ZIP**.
3. Extraia o arquivo.
4. Abra o PowerShell na pasta extraída, em geral `PetsAPI-master`.

O ZIP não inclui histórico Git. Os passos seguintes são os mesmos do clone.

## Instalar em outro computador

O banco é somente MySQL, sempre `pets_db`. Não crie outro banco e não mude a porta do servidor MySQL. No computador pessoal a porta usual é `3306`. No laboratório SENAI a porta usual é `3309`. Cada máquina guarda a própria porta, o próprio usuário, a própria senha e as próprias chaves TheDogAPI e TheCatAPI no user-secrets do projeto. Esses valores ficam fora do Git. Não copie senha, chave de API, chave JWT, `usuarios.json` nem `secrets.json` para o repositório, para o `README.md` ou para o `appsettings.json`.

No Visual Studio, o perfil `https` usa o ambiente Development. Nesse ambiente o `WebApplication.CreateBuilder` carrega o user-secrets (`UserSecretsId` no `PetsAPI.csproj`) e esses valores têm prioridade sobre o `appsettings.json`. Na primeira execução, se ainda não houver chave JWT, a API grava uma em `PetsAPI/appsettings.Local.json`. Esse arquivo fica fora do Git.

Se `pets_db` já tiver registros, dados, usuários e senhas permanecem como estão. Não rode migration, `dotnet ef`, `Update-Database` nem `SeedDadosIniciais` em um banco que já tem dados.

Os scripts e as migrations do repositório permitem uma instalação limpa em banco vazio: `preparar.ps1` cria `pets_db`, o usuário local de demonstração, aplica `InitialCreate` e `SeedDadosIniciais`. A importação dos usuários originais **não** é obrigatória.

1. Baixe o repositório por Git Clone ou Download ZIP, como na seção anterior.

2. Configure esta máquina. O script pergunta a porta `3306` ou `3309` (sugestão padrão: `3306` em computador pessoal), o servidor (`127.0.0.1`), o banco `pets_db`, o usuário e a senha do MySQL, e as chaves da Dog API e da Cat API. A senha e as chaves não aparecem na tela. Também é possível informar `-Porta 3306` ou `-Porta 3309`. O script grava somente o user-secrets local, pode testar se a porta responde e, se `pets_db` já existir, só lê a quantidade de registros. Não altera o MySQL, não cria banco, não aplica migration e não apaga dados.

Em um computador novo, se `pets_db` ainda não existir, rode primeiro o passo 3 e depois volte a este passo com o usuário MySQL de demonstração criado pelo `preparar.ps1`. A senha desse usuário de banco é a senha de demonstração definida no próprio `preparar.ps1`. Cada pessoa informa as próprias chaves da Dog API e da Cat API.

```powershell
powershell -ExecutionPolicy Bypass -File .\configurar.ps1
powershell -ExecutionPolicy Bypass -File .\configurar.ps1 -Porta 3306
powershell -ExecutionPolicy Bypass -File .\configurar.ps1 -Porta 3309
powershell -ExecutionPolicy Bypass -File .\configurar.ps1 -Ajuda
```

Para cadastrar um mediador novo nesta máquina, grave também o convite no user-secrets, sem colocar o valor no Git:

```powershell
dotnet user-secrets set "Mediador:CodigoConvite" "CODIGO_LOCAL" --project PetsAPI\PetsAPI.csproj
```

O login das contas de demonstração não depende desse convite.

3. Só se `pets_db` ainda estiver vazio nesta máquina, prepare a carga de demonstração. O `preparar.ps1` escolhe a porta `3309` se ela responder e, senão, a `3306`. Também aceita `-Porta 3306` ou `-Porta 3309`. Ele pede a senha de administrador. Se o banco estiver vazio, cria o usuário de demonstração sem trocar senha já existente e aplica `InitialCreate` com `SeedDadosIniciais`. Se `pets_db` já tiver registros, termina sem alterar nada. Não use esse script para apagar ou reimportar um banco que já tem dados.

```powershell
powershell -ExecutionPolicy Bypass -File .\DadosPetAPI\preparar.ps1
powershell -ExecutionPolicy Bypass -File .\DadosPetAPI\preparar.ps1 -Porta 3309
```

4. Abra `PetsAPI.slnx` no Visual Studio e inicie com F5 no perfil `https`. A API fica em `https://localhost:7032` e `http://localhost:5007`. O Swagger abre em `https://localhost:7032/swagger`.

5. Em um banco que estava vazio, a carga inicial tem 7 usuários, 15 animais, 5 solicitações e nenhum depoimento. A senha desses usuários é `ThunderPets-Seed-2026`. Para entrar, use uma conta ativa: `mediador3@exemplo.local`, `adotante5@exemplo.local` ou `doador6@exemplo.local`. O mediador da carga inicial permanece. O `Update-Database` não roda quando `pets_db` já possui registros, na porta `3306` ou na `3309`.

### Contas de demonstração e contas reais

| Tipo | Origem | Uso |
| --- | --- | --- |
| Demonstração | `SeedDadosIniciais`, e-mails `@exemplo.local` | Instalação limpa em outro computador. Senha: `ThunderPets-Seed-2026`. Contas ativas: mediador 3, adotante 5 e doador 6. |
| Reais / originais | JSON privados fora do GitHub | Opcionais. Só quem tiver os arquivos autorizados pode importar. Não são necessários para o professor executar o sistema. |
| Produção | MariaDB remoto do Render | Contas do ambiente publicado. Não vêm neste repositório e não devem ser copiadas para o computador local. |

Um mediador novo informa o próprio nome, e-mail e senha em `POST /api/Auth/cadastro`, com `role` `mediador`, `lgpd` verdadeiro e o `codigoConvite` configurado no backend. A validação do convite fica só na API: o código vem do user-secrets (`Mediador:CodigoConvite`) no computador e de `Mediador__CodigoConvite` no Render. Qualquer e-mail pode se cadastrar como mediador quando o convite confere. Não grave o código no Git, no `README.md`, no frontend nem no `appsettings.json`. Senha curta, e-mail repetido, convite inválido ou falta de consentimento continuam recusados.

Os quatro JSON originais (`usuarios.json`, `pets.json`, `solicitacoesadocao.json` e `depoimentos.json`) continuam fora do Git. O `usuarios.json` nunca deve ser commitado: ele tem nomes, e-mails e hashes.

A importação dos usuários originais é opcional. Depois do clone, de `.\configurar.ps1` e de `Update-Database` (ou de `.\DadosPetAPI\preparar.ps1` em um banco vazio), a carga inicial ainda tem os 7 usuários de demonstração `@exemplo.local`. Só quem tiver os JSON privados e quiser recolocar os 7 usuários originais deve rodar o importador. Ele lê `ConnectionStrings:ConexaoBanco` no user-secrets desta máquina, então usa a porta `3306` ou `3309` já configurada. Não mude a porta do MySQL.

```powershell
powershell -ExecutionPolicy Bypass -File .\importar-dados.ps1
powershell -ExecutionPolicy Bypass -File .\importar-dados.ps1 -PastaDados "C:\caminho\dos\json"
powershell -ExecutionPolicy Bypass -File .\importar-dados.ps1 -Ajuda
```

Sem `-PastaDados`, o script procura `DadosPetAPI\usuarios.json`. Esse arquivo permanece privado e fora do Git. Antes de gravar, o script faz um backup completo de `pets_db` em `Documentos\ThunderPets\backup`, fora do repositório, e valida o dump. A troca dos IDs 1 a 7 ocorre em uma única transação: nomes, e-mails, hashes, telefones, perfis, fotos, datas e `Ativo` voltam a ser os do JSON. Os animais e as solicitações não são apagados. Contas extras, como um cadastro local de ID 8, permanecem. Se os IDs 1 a 7 já forem os usuários originais, nada é reescrito. Se a validação falhar, a transação é desfeita.

Quem ainda tiver os quatro JSON e um banco que nunca recebeu registros também pode usar `-PastaDados` no `preparar.ps1`. Não use esse caminho para reimportar um `pets_db` que já tem dados. Sem esses arquivos, a instalação segue só com a carga de demonstração.

```powershell
powershell -ExecutionPolicy Bypass -File .\DadosPetAPI\preparar.ps1 -PastaDados "C:\caminho\dos\json"
```

Fotos cujo endereço é `https://localhost:7032/api/Pets/imagens/...` só abrem na máquina em que o arquivo foi enviado. As raças do catálogo usam as URLs públicas que já estão nos registros.

## Abrir e executar o PetsAPI.slnx no Visual Studio

1. Abra o Visual Studio.
2. Use **Arquivo > Abrir > Projeto/Solução** e escolha `PetsAPI.slnx` na raiz do repositório.
3. No seletor de perfil, escolha `https`.
4. Pressione F5.
5. A API sobe em `https://localhost:7032` e `http://localhost:5007`.
6. Abra o Swagger em `https://localhost:7032/swagger`.
7. Abra o Plano B em `https://localhost:7032`.

O perfil `https` usa `ASPNETCORE_ENVIRONMENT=Development`. Não altere essas portas locais.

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

## Execução do Plano A e do Plano B

### Plano B no computador

1. Conclua a instalação desta máquina.
2. Inicie a API com F5 no perfil `https`, ou com `dotnet run --launch-profile https`.
3. Abra https://localhost:7032
4. Entre com uma conta de demonstração ativa ou cadastre um adotante ou doador.
5. Use os painéis `/painel-adotante.html`, `/painel-doador.html` e `/painel-mediador.html`.

### Plano A no computador

1. Deixe a PetsAPI em execução em `https://localhost:7032`.
2. Clone [liannegrao/ThunderPets-v1.2](https://github.com/liannegrao/ThunderPets-v1.2).
3. Na pasta do Angular:

```powershell
npm install
npx ng serve
```

4. Abra http://localhost:4200
5. O arquivo `environment.ts` aponta para `https://localhost:7032/api`.

### Planos publicados

- Plano A: https://thunder-pets-v1-2.vercel.app
- Plano B: https://petsapi-wt0w.onrender.com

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

Crie as variáveis da tabela acima no painel. O Render já define `PORT`. Defina `Cors__Origins` com a origem do Plano A, sem barra no final: `https://thunder-pets-v1-2.vercel.app`.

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

O front em desenvolvimento continua em `https://localhost:7032/api`, com o site em `http://localhost:4200`.

Em produção, o Plano A está em https://thunder-pets-v1-2.vercel.app. A API publicada é `https://petsapi-wt0w.onrender.com/api`. No repositório do Angular, o build de produção usa `src/environments/environment.production.ts`. Quando o deploy troca o endereço pela variável `THUNDERPETS_API_URL`, o valor deve ser a origem da API mais `/api`, sem barra no final:

```text
https://petsapi-wt0w.onrender.com/api
```

No Render, `Cors__Origins` deve incluir `https://thunder-pets-v1-2.vercel.app`.

## Solução de problemas comuns

| Problema | O que conferir |
| --- | --- |
| A API não sobe e pede connection string | Rode `.\configurar.ps1` nesta máquina. O user-secrets precisa ter `ConnectionStrings:ConexaoBanco`. |
| `pets_db` não existe | Em banco vazio, rode `.\DadosPetAPI\preparar.ps1` com a porta certa. O `configurar.ps1` não cria banco. |
| A porta `3306` ou `3309` não responde | Confirme se o MySQL está em execução e se a porta da máquina é a mesma informada no script. Não mude a porta do servidor. |
| `configurar.ps1` recusa as chaves | Informe as chaves desta pessoa na TheDogAPI e na TheCatAPI. Sem chave nova, o script não grava a configuração. |
| Login recusado nas contas `@exemplo.local` | Use uma conta ativa: `mediador3`, `adotante5` ou `doador6`. As contas 1, 2, 4 e 7 da carga inicial estão desativadas. |
| Swagger não abre | O Swagger só existe em Development. Use o perfil `https` e o endereço `https://localhost:7032/swagger`. |
| Certificado HTTPS local | Aceite o certificado de desenvolvimento do .NET se o navegador bloquear `https://localhost:7032`. |
| Angular local não lista animais | A API precisa estar em `https://localhost:7032` e o CORS de Development já aceita `http://localhost:4200`. |
| Primeira chamada no Render demora | O plano free dorme sem uso. Espere a API acordar e tente de novo. |
| Foto local não abre em outro computador | Arquivos em `/api/Pets/imagens/...` ficam na máquina em que o upload foi feito. |
| `preparar.ps1` não altera nada | O banco já tem registros. Isso protege os dados existentes. Não apague `pets_db` para forçar a carga. |
| Cadastro de mediador recusado | Grave `Mediador:CodigoConvite` no user-secrets desta máquina e informe o mesmo código no cadastro. |

## Checklist dos critérios de avaliação do Sprint 04

| Critério | Onde está |
| --- | --- |
| Apresentação e objetivo do sistema | Seções **Apresentação do ThunderPets** e **Objetivo do sistema** |
| Tecnologias e arquitetura | Seções **Tecnologias utilizadas** e **Arquitetura do sistema** |
| Perfis e funcionalidades | Seção **Funcionalidades dos três perfis** |
| Regras de negócio RN01 a RN20 | Esta página e [docs/DOCUMENTACAO_FUNCIONAL.md](docs/DOCUMENTACAO_FUNCIONAL.md) |
| Instalação reproduzível em outro computador | **Pré-requisitos**, **Download pelo GitHub** e **Instalar em outro computador** |
| User Secrets individuais | `.\configurar.ps1` e seção de instalação |
| MySQL `pets_db` nas portas `3306` e `3309` | **Ambientes locais do MySQL** e instalação |
| Carga de demonstração só em banco vazio | `.\DadosPetAPI\preparar.ps1` |
| Contas de demonstração separadas das contas reais | Tabela **Contas de demonstração e contas reais** |
| JSON privados fora do GitHub | `.gitignore` e seção de instalação |
| Visual Studio, F5, perfil HTTPS e Swagger | **Abrir e executar o PetsAPI.slnx no Visual Studio** |
| Plano A e Plano B | **Planos de implantação** e **Execução do Plano A e do Plano B** |
| Sistema online | **Links do sistema online** |
| Tabela de endpoints e exemplos JSON | Seção **Endpoints** |
| Variáveis de ambiente, Docker, Render e Cloudinary | Seções correspondentes abaixo da instalação |
| Angular com URL completa da API | Seção **Angular** |
| Proteção dos dados existentes | Avisos para não rodar migration, seed ou `preparar.ps1` em banco com registros |
| Solução de problemas | Seção **Solução de problemas comuns** |
