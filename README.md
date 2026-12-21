# PetsAPI

API ASP.NET Core do ThunderPets, sistema de adoção de cães e gatos.

Repositório: [liannegrao/PetsAPI](https://github.com/liannegrao/PetsAPI)  
Branch: `master`

## Sumário

1. [Apresentação e descrição do projeto](#1-apresentação-e-descrição-do-projeto)
2. [Objetivo do sistema](#2-objetivo-do-sistema)
3. [Tecnologias utilizadas](#3-tecnologias-utilizadas)
4. [Arquitetura da aplicação](#4-arquitetura-da-aplicação)
5. [Funcionalidades principais](#5-funcionalidades-principais)
6. [Perfis de usuário](#6-perfis-de-usuário)
7. [Regras de negócio](#7-regras-de-negócio-rn01-a-rn20)
8. [Pré-requisitos para instalação](#8-pré-requisitos-para-instalação)
9. [Como baixar o projeto](#9-como-baixar-o-projeto)
10. [Como configurar o MySQL](#10-como-configurar-o-mysql)
11. [Chaves externas, User Secrets e connection string](#11-chaves-externas-user-secrets-e-connection-string)
12. [Visual Studio e execução](#12-visual-studio-e-execução)
13. [Swagger e testes dos endpoints](#13-swagger-e-testes-dos-endpoints)
14. [Uso do sistema e painéis](#14-uso-do-sistema-e-painéis)
15. [Endpoints da API](#15-endpoints-da-api)
16. [Implantação em produção](#16-implantação-em-produção)
17. [Links de acesso](#17-links-de-acesso)
18. [Problemas comuns](#18-problemas-comuns)

## 1. Apresentação e descrição do projeto

A PetsAPI é a API REST do ThunderPets. Ela cadastra usuários, autentica com JWT, gerencia animais, solicitações de adoção e depoimentos, e consulta raças na TheDogAPI e na TheCatAPI.

O ThunderPets é uma plataforma de adoção de cães e gatos. A API persiste os dados em banco relacional e serve a interface web integrada em `PetsAPI/wwwroot`.

Qualquer professor ou aluno pode baixar este repositório e executar o sistema em outro computador com o MySQL local, as próprias chaves das APIs externas e as contas de demonstração. Não é necessário usar arquivos privados, credenciais ou bancos pessoais de quem desenvolveu o projeto.

## 2. Objetivo do sistema

Aproximar doadores e adotantes de cães e gatos, com um mediador acompanhando cadastros, solicitações e depoimentos para garantir uma adoção segura.

## 3. Tecnologias utilizadas

| Tecnologia | Uso no projeto |
| --- | --- |
| C# | Linguagem da API |
| ASP.NET Core | Framework HTTP |
| .NET 10 | `PetsAPI.csproj` usa `net10.0`. O Docker usa `sdk:10.0` e `aspnet:10.0` |
| Entity Framework Core 9 | Persistência. Pacotes Design e Tools 9.0.0 |
| Pomelo.EntityFrameworkCore.MySql 9.0.0 | Provedor MySQL e MariaDB |
| MySQL | Banco local `pets_db` |
| MariaDB 10.11 | Banco de produção, compatível com MySQL |
| JWT Bearer 10.0.15 | Autenticação |
| PasswordHasher | Hash da senha |
| Swagger (Swashbuckle 10.3.1) | Testes locais em Development |
| TheDogAPI e TheCatAPI | Catálogo de raças |
| Cloudinary | Fotos opcionais em Production |
| HTML, CSS e JavaScript | Interface em `wwwroot` |
| Docker | Imagem de publicação |
| Render | Hospedagem da API |
| GitHub | Versionamento |
| Visual Studio | Abertura de `PetsAPI.slnx` e execução com F5 |

## 4. Arquitetura da aplicação

| Pasta | Responsabilidade |
| --- | --- |
| `Controllers` | Rotas HTTP e autorização por perfil |
| `Services` | Regras de cadastro, animais, adoção, depoimentos, catálogo e fotos |
| `Repositories` | Acesso ao MySQL |
| `Models` | Entidades `Usuario`, `Pet`, `SolicitacaoAdocao` e `Depoimento` |
| `DTOs` | Dados de entrada e saída |
| `Data` | Contexto do Entity Framework e configuração de ambiente |
| `Migrations` | Schema e carga de demonstração em banco vazio |
| `Filters` | Filtro do Swagger para o JWT |
| `wwwroot` | Páginas, CSS, JavaScript e imagens da interface |

Fluxo local: o navegador abre `https://localhost:7032`, a interface chama `/api`, a API valida o JWT nas rotas protegidas e o Entity Framework lê ou grava `pets_db`.

## 5. Funcionalidades principais

- Cadastro e login com JWT.
- Consulta pública de animais disponíveis, por espécie e por energia.
- Catálogo de raças com TheDogAPI e TheCatAPI.
- Cadastro, avaliação, edição, disponibilidade e exclusão de animais.
- Upload e consulta de fotos.
- Solicitação e avaliação de adoção.
- Envio, avaliação e exclusão de depoimentos.
- Consulta e atualização do próprio perfil.
- Gestão de usuários pelo mediador.
- Interface web com login, cadastro e três painéis.

## 6. Perfis de usuário

### Adotante

- Consulta animais disponíveis, o catálogo e o matching por energia.
- Solicita adoção de animal disponível.
- Acompanha as próprias solicitações.
- Atualiza o próprio perfil.
- Envia depoimento.

### Doador

- Cadastra animais, que entram como pendentes.
- Edita e exclui os próprios animais ainda não adotados.
- Envia foto do animal.
- Acompanha solicitações dos próprios animais.
- Atualiza o próprio perfil.
- Envia depoimento.

### Mediador

- Lista e consulta usuários.
- Desativa adotante ou doador.
- Avalia cadastros de animais e altera disponibilidade.
- Cadastra animal em nome de um doador ativo.
- Avalia solicitações de adoção e depoimentos.
- Atualiza o próprio perfil.
- Envia depoimento.

Visitantes, sem login, consultam animais disponíveis, o catálogo, o matching, as fotos públicas e os depoimentos aprovados.

## 7. Regras de negócio (RN01 a RN20)

**RN01.** O cadastro exige o aceite da LGPD (`lgpd` verdadeiro).

**RN02.** O e-mail do cadastro deve ser único. A API grava o e-mail em minúsculas.

**RN03.** A senha deve ter no mínimo 8 caracteres. A API guarda somente o hash, gerado com `PasswordHasher`.

**RN04.** Os perfis válidos são `adotante`, `doador` e `mediador`.

**RN05.** O cadastro de mediador exige `codigoConvite` igual ao código configurado no backend (`Mediador:CodigoConvite`). Qualquer e-mail pode se cadastrar como mediador quando o convite confere.

**RN06.** O token JWT expira em 60 minutos por padrão. O prazo pode ser alterado em `Jwt:ExpiracaoMinutos`.

**RN07.** Usuário desativado não entra no login e também é bloqueado na validação do token.

**RN08.** O mediador não pode desativar outro mediador nem a si mesmo.

**RN09.** O animal precisa de nome e espécie. Sem foto válida, o cadastro comum é recusado. Animal ligado ao catálogo pode ser gravado sem essa foto obrigatória.

**RN10.** O animal cadastrado pelo doador entra com status `pendente`.

**RN11.** O ciclo usual do animal comum é: `pendente` → `aprovado` ou `rejeitado` → `disponivel` ⇄ `indisponivel` → `adotado`. Na avaliação, o mediador pode disponibilizar o animal aprovado na mesma operação. Se o doador editar dados além da foto, o animal volta para `pendente`.

**RN12.** Animal comum só pode ser disponibilizado se estiver `aprovado`. Depois disso, o mediador alterna entre `disponivel` e `indisponivel`. Animal ligado ao catálogo pode alternar entre `disponivel` e `indisponivel` sem passar por `aprovado`.

**RN13.** O mediador pode cadastrar animal em nome de um doador ativo. Se escolher raça do catálogo e marcar disponibilização, o animal pode ser publicado direto como `disponivel`.

**RN14.** O doador só edita e exclui os próprios animais. A edição é exclusiva do doador dono. A exclusão pode ser feita pelo doador dono ou pelo mediador.

**RN15.** Animal adotado não pode ser excluído nem voltar a ficar disponível. Na edição, só a troca isolada da foto é aceita.

**RN16.** A foto deve ser JPG, PNG ou WEBP, com até 5 MB.

**RN17.** Só o adotante solicita adoção, e só de animal `disponivel`. O mesmo adotante não pode ter duas solicitações pendentes para o mesmo animal.

**RN18.** Só o mediador avalia a solicitação. Solicitação já avaliada não pode ser avaliada de novo.

**RN19.** Ao aprovar a adoção, o animal vira `adotado` e as outras solicitações pendentes do mesmo animal são rejeitadas. A operação usa transação com trava. Conflito simultâneo devolve 409.

**RN20.** O depoimento exige comentário. A nota de 1 a 5 é opcional. O depoimento começa `pendente` e só aparece na lista pública depois de aprovado. Só o autor ou um mediador podem excluir.

O detalhamento funcional também está em [docs/DOCUMENTACAO_FUNCIONAL.md](docs/DOCUMENTACAO_FUNCIONAL.md).

## 8. Pré-requisitos para instalação

- Windows com PowerShell
- Visual Studio com a carga ASP.NET e o SDK do .NET 10
- MySQL Server em execução
- `mysql.exe` no PATH ou na pasta padrão do MySQL
- Git, se o download for por clone
- Conta própria e gratuita na [TheDogAPI](https://www.thedogapi.com/) e na [TheCatAPI](https://www.thecatapi.com/)
- A ferramenta local `dotnet-ef` 9.0.0, restaurada com `dotnet tool restore`. Não é necessário alterar o `dotnet-ef` global da máquina.

Não use o banco, o User Secrets, o `usuarios.json` nem as chaves de outra pessoa.

## 9. Como baixar o projeto

### Git Clone

```powershell
git clone https://github.com/liannegrao/PetsAPI.git
cd PetsAPI
```

### Download ZIP

1. Abra https://github.com/liannegrao/PetsAPI
2. Clique em **Code > Download ZIP**
3. Extraia o arquivo
4. Abra o PowerShell na pasta extraída, em geral `PetsAPI-master`

## 10. Como configurar o MySQL

O banco é somente MySQL, sempre `pets_db`, em `127.0.0.1`. Não crie outro banco e não mude a porta do servidor.

| Ambiente | Porta | Banco |
| --- | --- | --- |
| Computador pessoal | `3306` | `pets_db` |
| SENAI CIMATEC | `3309` | `pets_db` |

### Computador novo, banco vazio

1. Confirme que o MySQL está em execução na porta da máquina: `3306` no computador pessoal ou `3309` no SENAI CIMATEC.
2. Encerre a PetsAPI e o F5 do Visual Studio. O `preparar.ps1` não compila enquanto a API estiver em execução.
3. Na raiz do repositório, restaure a ferramenta local:

```powershell
dotnet tool restore
```

4. Prepare a carga de demonstração. Informe sempre a porta da máquina. O script pede a senha de administrador do MySQL. Se o banco estiver vazio, cria `pets_db`, o usuário local de demonstração e aplica `InitialCreate` com `SeedDadosIniciais`, usando o `dotnet-ef` 9.0.0 do repositório.

```powershell
powershell -ExecutionPolicy Bypass -File .\DadosPetAPI\preparar.ps1 -Porta 3306
powershell -ExecutionPolicy Bypass -File .\DadosPetAPI\preparar.ps1 -Porta 3309
```

5. Depois da preparação, rode `.\configurar.ps1` com a mesma porta. Use o usuário MySQL de demonstração criado pelo `preparar.ps1`. A senha desse usuário de banco é a senha de demonstração definida no próprio script.

```powershell
powershell -ExecutionPolicy Bypass -File .\configurar.ps1 -Porta 3306
powershell -ExecutionPolicy Bypass -File .\configurar.ps1 -Porta 3309
```

A instalação completa foi testada em um banco isolado e vazio na porta `3306`. A instalação completa na porta `3309` ainda não foi testada.

### Computador que já possui o projeto

1. Atualize o código.
2. Rode `.\configurar.ps1` só se precisar gravar de novo a porta, a senha ou as chaves.
3. Se `pets_db` já tiver registros ou migrations, não rode `preparar.ps1`, migration, `dotnet ef` nem seed.

### Banco vazio e banco com registros

| Situação | O que ocorre |
| --- | --- |
| Banco vazio | A carga inicial cria 7 usuários, 15 animais, 5 solicitações e nenhum depoimento |
| Banco com registros ou migrations | Nada é apagado. Usuários, senhas e animais permanecem |
| Estado incerto do banco | O script interrompe o procedimento sem alterar dados |

A importação dos JSON privados e dos usuários originais **não** é obrigatória. Esses arquivos ficam fora do GitHub.

## 11. Chaves externas, User Secrets e connection string

Cada máquina guarda a própria porta, o próprio usuário, a própria senha e as próprias chaves no User Secrets do projeto (`UserSecretsId` no `PetsAPI.csproj`). Esses valores ficam fora do Git.

O `.\configurar.ps1` pergunta a porta, o servidor, o banco `pets_db`, o usuário e a senha do MySQL, e as chaves da Dog API e da Cat API. A senha e as chaves não aparecem na tela. O script não cria banco, não aplica migration e não apaga dados. Em um computador novo, execute o `configurar.ps1` depois do `preparar.ps1`.

```powershell
powershell -ExecutionPolicy Bypass -File .\configurar.ps1
powershell -ExecutionPolicy Bypass -File .\configurar.ps1 -Porta 3306
powershell -ExecutionPolicy Bypass -File .\configurar.ps1 -Porta 3309
powershell -ExecutionPolicy Bypass -File .\configurar.ps1 -Ajuda
```

Use as chaves desta pessoa na TheDogAPI e na TheCatAPI. Sem chave nova, o script não grava a configuração.

No Visual Studio, o perfil `https` usa Development. Nesse ambiente a API lê o User Secrets, que tem prioridade sobre o `appsettings.json`. Na primeira execução, se ainda não houver chave JWT, a API grava uma em `PetsAPI/appsettings.Local.json`. Esse arquivo fica fora do Git.

Connection string local, com valores fictícios:

```text
Server=127.0.0.1;Port=3306;Database=pets_db;User=USUARIO;Password=SENHA
```

No SENAI CIMATEC, use `Port=3309`.

Para cadastrar um mediador novo nesta máquina:

```powershell
dotnet user-secrets set "Mediador:CodigoConvite" "CODIGO_LOCAL" --project PetsAPI\PetsAPI.csproj
```

O login das contas de demonstração não depende desse convite. Não grave senha, chave, JWT ou código de convite no Git, no README ou no `appsettings.json`.

## 12. Visual Studio e execução

1. Abra o Visual Studio.
2. Use **Arquivo > Abrir > Projeto/Solução** e escolha `PetsAPI.slnx`.
3. Restaure as dependências se o Visual Studio pedir.
4. Escolha o perfil `https`.
5. Pressione F5.

O perfil `https` sobe `https://localhost:7032` e `http://localhost:5007`, com `ASPNETCORE_ENVIRONMENT=Development`. Não altere essas portas.

Pela linha de comando:

```powershell
cd PetsAPI
dotnet restore
dotnet run --launch-profile https
```

| Recurso | Endereço local |
| --- | --- |
| API e interface | https://localhost:7032 |
| Swagger | https://localhost:7032/swagger |

## 13. Swagger e testes dos endpoints

O Swagger só abre em Development.

1. Suba a API com F5 no perfil `https`.
2. Abra https://localhost:7032/swagger
3. Chame `POST /api/Auth/login` com uma conta de demonstração ativa.
4. Copie o `token` da resposta.
5. Clique em **Authorize** e informe somente o token, sem a palavra `Bearer`.
6. Execute as rotas protegidas. O Swagger envia `Authorization: Bearer <token>`.

Em Production o Swagger fica desligado. Os testes online podem ser feitos no Postman ou em outra ferramenta HTTP.

## 14. Uso do sistema e painéis

1. Abra https://localhost:7032
2. Entre ou crie uma conta em `/cadastro.html`.
3. Depois do login, a interface abre o painel do perfil.

| Perfil | Painel |
| --- | --- |
| Adotante | https://localhost:7032/painel-adotante.html |
| Doador | https://localhost:7032/painel-doador.html |
| Mediador | https://localhost:7032/painel-mediador.html |

Contas de demonstração, depois da carga em banco vazio. A senha é `ThunderPets-Seed-2026`:

- `adotante5@exemplo.local`
- `doador6@exemplo.local`
- `mediador3@exemplo.local`

Essas contas são de demonstração. Não são contas reais nem contas de produção. As contas 1, 2, 4 e 7 da carga inicial estão desativadas.

## 15. Endpoints da API

Rotas protegidas exigem `Authorization: Bearer <token>`.

### Saúde e autenticação

| Método | Rota | Descrição | Acesso |
| --- | --- | --- | --- |
| GET | `/health` | Saúde do processo. Responde `{"status":"ok"}` | Público |
| POST | `/api/Auth/cadastro` | Cadastra o usuário. Devolve 201, sem token | Público |
| POST | `/api/Auth/login` | Confere e-mail e senha e devolve o JWT | Público |

### Usuários

| Método | Rota | Descrição | Acesso |
| --- | --- | --- | --- |
| GET | `/api/Usuarios` | Lista usuários | Mediador |
| GET | `/api/Usuarios/{id}` | Busca usuário pelo id | Mediador |
| GET | `/api/Usuarios/me` | Perfil da conta autenticada | Logado |
| PUT | `/api/Usuarios/me` | Atualiza nome, e-mail e telefone | Logado |
| DELETE | `/api/Usuarios/{id}` | Desativa adotante ou doador | Mediador |

### Animais

| Método | Rota | Descrição | Acesso |
| --- | --- | --- | --- |
| GET | `/api/Pets` | Lista animais disponíveis | Público |
| GET | `/api/Pets/disponiveis` | Lista animais disponíveis | Público |
| GET | `/api/Pets/especie/{especie}` | Lista disponíveis da espécie | Público |
| GET | `/api/Pets/{id}` | Detalhe do animal | Logado |
| GET | `/api/Pets/todos` | Lista todos os animais | Mediador |
| GET | `/api/Pets/meus` | Lista animais do doador | Doador |
| POST | `/api/Pets` | Cadastra animal | Doador, mediador |
| PUT | `/api/Pets/{id}` | Atualiza animal do próprio doador | Doador |
| PATCH | `/api/Pets/{id}/avaliar` | Aprova ou rejeita animal pendente | Mediador |
| PATCH | `/api/Pets/{id}/disponibilidade` | Altera disponibilidade | Mediador |
| DELETE | `/api/Pets/{id}` | Exclui animal ainda não adotado | Doador dono ou mediador |
| POST | `/api/Pets/upload` | Envia foto JPG, PNG ou WEBP até 5 MB | Doador, mediador |
| GET | `/api/Pets/imagens/{nome}` | Devolve a foto gravada no disco | Público |
| GET | `/api/Pets/matching?energia=` | Filtra disponíveis por energia | Público |

### Catálogo

| Método | Rota | Descrição | Acesso |
| --- | --- | --- | --- |
| GET | `/api/Animais/catalogo` | Catálogo de raças | Público |
| GET | `/api/Animais/cachorros` | Cachorros do catálogo externo | Público |
| GET | `/api/Animais/gatos` | Gatos do catálogo externo | Público |
| GET | `/api/Animais/racas?especie=` | Nomes de raças. `especie`: `cachorro` ou `gato` | Público |

### Adoção

| Método | Rota | Descrição | Acesso |
| --- | --- | --- | --- |
| GET | `/api/Adocao` | Lista todas as solicitações | Mediador |
| GET | `/api/Adocao/pendentes` | Lista solicitações pendentes | Mediador |
| GET | `/api/Adocao/minhas` | Solicitações do adotante | Adotante |
| GET | `/api/Adocao/meus-pets` | Solicitações dos animais do doador | Doador |
| POST | `/api/Adocao` | Cria solicitação de adoção | Adotante |
| PATCH | `/api/Adocao/{id}/avaliar` | Aprova ou rejeita a solicitação | Mediador |

### Depoimentos

| Método | Rota | Descrição | Acesso |
| --- | --- | --- | --- |
| GET | `/api/Depoimentos` | Lista depoimentos aprovados | Público |
| GET | `/api/Depoimentos/aprovados` | Lista depoimentos aprovados | Público |
| GET | `/api/Depoimentos/todos` | Lista todos os depoimentos | Mediador |
| GET | `/api/Depoimentos/pendentes` | Lista depoimentos pendentes | Mediador |
| GET | `/api/Depoimentos/meus` | Lista depoimentos da conta | Logado |
| POST | `/api/Depoimentos` | Envia depoimento pendente | Logado |
| PATCH | `/api/Depoimentos/{id}/avaliar` | Aprova ou rejeita depoimento | Mediador |
| DELETE | `/api/Depoimentos/{id}` | Exclui depoimento | Autor ou mediador |

### Exemplos JSON

Login com dados fictícios:

```json
{
  "email": "ana.souza@exemplo.local",
  "password": "SenhaFicticia1"
}
```

Cadastro:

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

## 16. Implantação em produção

A API está publicada no Render e usa MariaDB remoto.

| Item | Valor |
| --- | --- |
| Aplicação | https://petsapi-wt0w.onrender.com |
| Health check | https://petsapi-wt0w.onrender.com/health |
| Repositório | `liannegrao/PetsAPI` |
| Branch | `master` |
| Runtime | Docker |
| Health Check Path | `/health` |

O plano free do Render pode dormir sem uso. A primeira requisição pode levar cerca de 30 a 60 segundos.

Variáveis principais, com valores reais somente no painel:

| Variável | Uso |
| --- | --- |
| `Database__Provider` | `MySql` |
| `ConnectionStrings__ConexaoBanco` | Connection string do MariaDB |
| `Jwt__Chave` | Chave JWT em Base64 |
| `Mediador__CodigoConvite` | Convite do cadastro de mediador |
| `Apis__DogApiKey` | Chave da TheDogAPI |
| `Apis__CatApiKey` | Chave da TheCatAPI |
| `Cors__Origins` | Origens permitidas, sem barra no final |

Connection string fictícia de produção:

```text
Server=HOST_REMOTO;Port=3306;Database=NOME_DO_BANCO;User=USUARIO;Password=SENHA
```

A API não cria nem apaga tabelas ao iniciar. Não rode migration nem seed no banco de produção. O arquivo `.env.example` lista os nomes das variáveis e não contém valores.

## 17. Links de acesso

| Recurso | Endereço |
| --- | --- |
| Repositório | https://github.com/liannegrao/PetsAPI |
| Aplicação publicada | https://petsapi-wt0w.onrender.com |
| Saúde da API | https://petsapi-wt0w.onrender.com/health |
| Animais disponíveis | https://petsapi-wt0w.onrender.com/api/Pets/disponiveis |
| API local | https://localhost:7032 |
| Swagger local | https://localhost:7032/swagger |
| Painel do adotante | https://localhost:7032/painel-adotante.html |
| Painel do doador | https://localhost:7032/painel-doador.html |
| Painel do mediador | https://localhost:7032/painel-mediador.html |

## 18. Problemas comuns

| Problema | O que conferir |
| --- | --- |
| A API não sobe e pede connection string | Rode `.\configurar.ps1`. O User Secrets precisa ter `ConnectionStrings:ConexaoBanco`. |
| `pets_db` não existe | Em banco vazio, rode `dotnet tool restore` e depois `.\DadosPetAPI\preparar.ps1` com a porta certa. O `configurar.ps1` não cria banco. |
| A porta `3306` ou `3309` não responde | Confirme se o MySQL está em execução e se a porta da máquina é a mesma informada no script. |
| `preparar.ps1` pede para encerrar a API | Pare o F5 e a PetsAPI. A compilação falha se `PetsAPI.dll` estiver em uso. |
| `configurar.ps1` recusa as chaves | Informe as chaves desta pessoa na TheDogAPI e na TheCatAPI. |
| Login recusado nas contas `@exemplo.local` | Use `mediador3`, `adotante5` ou `doador6`. As outras contas da carga inicial estão desativadas. |
| Swagger não abre | O Swagger só existe em Development. Use o perfil `https` e `https://localhost:7032/swagger`. |
| Certificado HTTPS local | Aceite o certificado de desenvolvimento do .NET se o navegador bloquear `https://localhost:7032`. |
| Primeira chamada no Render demora | O plano free dorme sem uso. Espere a API acordar e tente de novo. |
| `preparar.ps1` não altera nada | O banco já tem registros ou migrations. Não apague `pets_db` para forçar a carga. |
| `dotnet-ef` global é 11.0.1 | Não reinstale a ferramenta global. Rode `dotnet tool restore` e use o `dotnet-ef` 9.0.0 do repositório. |
| Cadastro de mediador recusado | Grave `Mediador:CodigoConvite` no User Secrets desta máquina e informe o mesmo código no cadastro. |
