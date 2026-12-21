# Documentação funcional — ThunderPets

## 1. Objetivo do sistema

O ThunderPets aproxima doadores e adotantes de cães e gatos. Um mediador acompanha os cadastros, as solicitações e os depoimentos para garantir uma adoção segura.

## 2. Perfis de usuário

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

## 3. Regras de negócio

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

## 4. Funcionalidades principais

- Cadastro e login com JWT.
- Consulta pública de animais disponíveis, por espécie e por energia.
- Catálogo de raças com TheDogAPI e TheCatAPI.
- Cadastro, avaliação, edição, disponibilidade e exclusão de animais.
- Upload e consulta de fotos.
- Solicitação e avaliação de adoção.
- Envio, avaliação e exclusão de depoimentos.
- Consulta e atualização do próprio perfil.
- Gestão de usuários pelo mediador.
- Páginas HTML em `wwwroot` (Plano B) e atendimento ao front-end Angular (Plano A).

## 5. Fluxo principal de adoção

1. O visitante consulta os animais disponíveis.
2. O adotante cria a conta, com aceite da LGPD, e faz login.
3. O adotante abre o detalhe de um animal disponível.
4. O adotante envia a solicitação de adoção.
5. O mediador analisa a solicitação pendente.
6. Se o mediador aprovar, o animal passa a `adotado` e as outras solicitações pendentes daquele animal são rejeitadas. Se o mediador rejeitar, o animal permanece disponível para novas solicitações.
7. Qualquer usuário logado pode enviar um depoimento. O texto só aparece na lista pública depois da aprovação do mediador.

## 6. Planos e ambientes

O Plano A usa o Angular na Vercel, a PetsAPI no Render e o MariaDB remoto. O Plano B usa as páginas de `wwwroot` servidas pela própria PetsAPI. No computador, o Plano B fala com o MySQL local: porta `3306` no computador pessoal e porta `3309` no SENAI CIMATEC. Publicado no Render, o Plano B usa a mesma API e o MariaDB remoto. Os testes locais da API são feitos no Swagger, em https://localhost:7032/swagger.

## 7. Publicação

Já estão publicados: a PetsAPI no Render, o MariaDB remoto, o Plano B no mesmo endereço da API e o Plano A em https://thunder-pets-v1-2.vercel.app. O Swagger permanece só no ambiente local de Development. O Cloudinary continua opcional para persistir fotos no Render.

A instalação em outro computador usa a carga de demonstração (`@exemplo.local`) em banco vazio. A importação dos usuários originais é opcional e depende dos JSON privados, que ficam fora do GitHub. O passo a passo de instalação, os links online e o checklist do Sprint 04 estão no [README.md](../README.md).
