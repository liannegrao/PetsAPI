-- Restaura animais, solicitacoes e contas de teste em um pets_db novo.
-- Execute somente depois da migration InitialCreate, em um banco vazio.
-- Nao execute no MySQL do SENAI CIMATEC.
-- Os usuarios abaixo sao contas de teste. Nomes, e-mails, telefone
-- e hashes originais nao entram neste arquivo publico.
-- pets.json, depoimentos.json e solicitacoesadocao.json nao sao alterados.

USE pets_db;
SET NAMES utf8mb4;

INSERT INTO Usuarios (Id, Nome, Email, SenhaHash, Telefone, Perfil, FotoUrl, DataCadastro, Ativo) VALUES
  (1, 'Adotante Inativo 1', 'inativo1.teste@thunderpets.local', 'AQAAAAIAAYagAAAAEHYwWWnVQ8czNVLk++H7fLaiOXsGG0umQy0hoWNRQb01Xt4J+oL1SUCdBgmABcRePg==', '', 'adotante', '', '2026-12-07 18:29:10.397930', 0),
  (2, 'Adotante Inativo 2', 'inativo2.teste@thunderpets.local', 'AQAAAAIAAYagAAAAEHYwWWnVQ8czNVLk++H7fLaiOXsGG0umQy0hoWNRQb01Xt4J+oL1SUCdBgmABcRePg==', '', 'adotante', '', '2026-12-10 17:48:25.999675', 0),
  (3, 'Mediador Teste', 'mediador.teste@thunderpets.local', 'AQAAAAIAAYagAAAAEMeShPbk23g+O4SuWHbmhT/HedC49u6/Rxb1GNmfR3+qn6iTXy6qAX/SF3p5pVxDGw==', '', 'mediador', '', '2026-12-10 19:03:07.068393', 1),
  (4, 'Adotante Inativo 3', 'inativo3.teste@thunderpets.local', 'AQAAAAIAAYagAAAAEHYwWWnVQ8czNVLk++H7fLaiOXsGG0umQy0hoWNRQb01Xt4J+oL1SUCdBgmABcRePg==', '', 'adotante', '', '2026-12-10 19:22:55.414349', 0),
  (5, 'Adotante Teste', 'adotante.teste@thunderpets.local', 'AQAAAAIAAYagAAAAEKI7bnCseTXKxku57D0LQAd6qOv7Te/pakg/HqRdBDupFraQIcWy+AiaYG07WkgmAw==', '', 'adotante', '', '2026-12-10 20:03:39.703439', 1),
  (6, 'Doador Teste', 'doador.teste@thunderpets.local', 'AQAAAAIAAYagAAAAEJEnyKAJa81rsMTxp5Ol338aGFYEKHce9J7A7W7x+3Ia6UjRLHinAQAr/jtLJZ8LEA==', '', 'doador', '', '2026-12-11 16:09:04.222228', 1),
  (7, 'Adotante Inativo 4', 'inativo4.teste@thunderpets.local', 'AQAAAAIAAYagAAAAEHYwWWnVQ8czNVLk++H7fLaiOXsGG0umQy0hoWNRQb01Xt4J+oL1SUCdBgmABcRePg==', '', 'adotante', '', '2026-12-15 12:37:19.661289', 0);

INSERT INTO Pets (Id, Nome, Especie, Raca, IdadeMeses, Porte, Energia, Personalidade, Descricao, BeneficioEmocional, CaracteristicasPositivas, Historia, CasaIdeal, Saude, Cuidados, Vacinado, Vermifugado, Castrado, NecessidadesEspeciais, FotoUrl, Localizacao, Status, Adotado, DataCadastro, DoadorId) VALUES
  (1, 'Thor Filtro Teste', 'cachorro', 'Dachshund', 24, 'pequeno', 'baixo', 'Calmo', 'Teste filtros adoção', '', 'Dócil', '', '', '', '', 1, 1, 0, '', 'https://localhost:7032/api/Pets/imagens/02effe7040844c309e873f0d4e4b238f.jpg', 'Porto Alegre', 'adotado', 1, '2026-12-11 16:09:46.426567', 6),
  (2, 'Milica', 'gato', 'Laranja', 14, 'medio', 'medio', 'Brincalhão, Dócil, Ativo, Fiel', 'Ela é ativa e apegada', '', '', '', '', '', '', 1, 1, 1, 'Nenhuma', 'https://localhost:7032/api/Pets/imagens/760e331556514c8f9c9ae4fa2e31343d.webp', 'Salvador', 'adotado', 1, '2026-12-11 17:03:39.538100', 6),
  (3, 'Nina Adocao Teste', 'cachorro', 'Welsh Corgi Pembroke', 36, 'medio', 'alto', 'Brincalhao, sociavel e ativo', 'Cao cadastrado para o fluxo de adocao. Aguarda aprovacao do mediador.', '', '', '', '', '', '', 0, 0, 0, '', 'https://localhost:7032/api/Pets/imagens/22104cc1229b4786a2a896c2508fd949.jpg', 'Sao Paulo', 'adotado', 1, '2026-12-11 17:32:40.253131', 6),
  (4, 'Marcelinho', 'cachorro', 'Dogman', 3, 'pequeno', 'alto', 'Eletrico', 'Adoravel e com energia de sobra', '', '', '', '', '', '', 0, 0, 0, '', 'https://localhost:7032/api/Pets/imagens/9716356e31f444dcab072758a87f33d7.webp', 'Simões Filhos', 'adotado', 1, '2026-12-14 13:26:48.501042', 6),
  (5, 'Cacau', 'cachorro', 'Pastor Alemão', 2, 'pequeno', 'baixo', 'Amoroso', 'Brincalhão e humilde', '', '', '', '', '', '', 0, 0, 0, '', 'https://localhost:7032/api/Pets/imagens/6cca37d601484795b2917529457f7d3f.jpg', 'Mato-Grosso', 'disponivel', 0, '2026-12-15 11:29:28.341806', 6),
  (11, 'East Siberian Laika', 'cachorro', 'East Siberian Laika', 0, 'medio', 'medio', 'independente, alerta, inteligente, corajoso, leal, focado no trabalho', 'Expectativa de vida da raça: 12-15.', '', '', '', '', '', 'tp-catalogo:cachorro:MKcOaZZgKR', 0, 0, 0, '', 'https://cdn4.thedogapi.com/optimized/MKcOaZZgKR.jpg', '', 'disponivel', 0, '2026-12-15 14:08:39.484116', 6),
  (12, 'Alpine Mastiff', 'cachorro', 'Alpine Mastiff', 0, 'medio', 'medio', 'unknown - breed extinct since mid-1800s', '', '', '', '', '', '', 'tp-catalogo:cachorro:CquQ40nBBE', 0, 0, 0, '', 'https://cdn4.thedogapi.com/optimized/CquQ40nBBE.jpg', '', 'disponivel', 0, '2026-12-15 14:08:39.484113', 6),
  (18, 'Shiba Inu', 'cachorro', 'Shiba Inu', 0, 'medio', 'medio', 'alerta, confiante, inteligente, independente, leal, corajoso', '', '', '', '', '', '', 'tp-catalogo:cachorro:GZbsnFkqD', 0, 0, 0, '', 'https://cdn2.thedogapi.com/images/GZbsnFkqD.jpg', '', 'adotado', 1, '2026-12-15 14:09:36.541989', 6),
  (19, 'Bull Terrier', 'cachorro', 'Bull Terrier', 0, 'medio', 'medio', 'brincalhão, corajoso, enérgico, leal, travesso', 'Expectativa de vida da raça: 12-13.', '', '', '', '', '', 'tp-catalogo:cachorro:BtMPhXN9d', 0, 0, 0, '', 'https://cdn2.thedogapi.com/images/BtMPhXN9d.jpg', '', 'disponivel', 0, '2026-12-15 14:09:39.084564', 6),
  (20, 'Braque Saint-Germain', 'cachorro', 'Braque Saint-Germain', 0, 'medio', 'medio', 'gentil, inteligente, afetuoso, gosta de agradar, leal', 'Expectativa de vida da raça: 12-14.', '', '', '', '', '', 'tp-catalogo:cachorro:jwJk8jyWx5', 0, 0, 0, '', 'https://cdn4.thedogapi.com/optimized/jwJk8jyWx5.jpg', '', 'disponivel', 0, '2026-12-15 14:09:39.636114', 6),
  (21, 'Manchester Terrier', 'cachorro', 'Manchester Terrier', 0, 'medio', 'medio', 'alerta, inteligente, leal, enérgico, spirited, independente', '', '', '', '', '', '', 'tp-catalogo:cachorro:61HAAlrXzC', 0, 0, 0, '', 'https://cdn4.thedogapi.com/optimized/61HAAlrXzC.jpg', '', 'disponivel', 0, '2026-12-15 14:09:41.596430', 6),
  (22, 'American Pit Bull Terrier', 'cachorro', 'American Pit Bull Terrier', 0, 'medio', 'medio', 'confiante, inteligente, leal, afetuoso, gosta de agradar, enérgico', 'Expectativa de vida da raça: 12-16.', '', '', '', '', '', 'tp-catalogo:cachorro:HkC31gcNm', 0, 0, 0, '', 'https://cdn2.thedogapi.com/images/HkC31gcNm_1280.png', '', 'disponivel', 0, '2026-12-15 14:09:43.430878', 6),
  (23, 'Saint Bernard', 'cachorro', 'Saint Bernard', 0, 'medio', 'medio', 'gentil, amigável, calmo, paciente, leal, protetor', 'Expectativa de vida da raça: 8-10.', '', '', '', '', '', 'tp-catalogo:cachorro:ihTQ9wvul', 0, 0, 0, '', 'https://cdn2.thedogapi.com/images/ihTQ9wvul.jpg', '', 'disponivel', 0, '2026-12-15 14:09:44.093380', 6),
  (24, 'Scottish Fold', 'gato', 'Scottish Fold', 0, 'medio', 'medio', 'afetuoso, inteligente, leal, brincalhão, sociável, doce, carinhoso, gentil', 'Expectativa de vida da raça: 11-14.', '', '', '', '', '', 'tp-catalogo:gato:5txKBK89Y', 0, 0, 0, '', 'https://cdn2.thecatapi.com/images/5txKBK89Y.jpg', '', 'disponivel', 0, '2026-12-16 11:59:57.556835', 6),
  (25, 'Norwegian Forest Cat', 'gato', 'Norwegian Forest Cat', 0, 'medio', 'medio', 'doce, ativo, inteligente, sociável, brincalhão, vivaz, curioso, independente', 'Expectativa de vida da raça: 14-16.', '', '', '', '', '', 'tp-catalogo:gato:-ZBBqoWNQ', 0, 0, 0, '', 'https://cdn2.thecatapi.com/images/-ZBBqoWNQ.jpg', '', 'disponivel', 0, '2026-12-16 11:59:58.703587', 6);

INSERT INTO SolicitacoesAdocao (Id, PetId, AdotanteId, Motivacao, Status, DataSolicitacao, MediadorId, DataAvaliacao, Observacao) VALUES
  (1, 1, 5, 'Solicitação de adoção via Painel Adotante', 'aprovada', '2026-12-11 16:52:25.425362', 3, '2026-12-11 16:53:10.351821', ''),
  (2, 2, 5, 'Solicitação de adoção via Painel Adotante', 'aprovada', '2026-12-11 17:07:20.589504', 3, '2026-12-11 17:07:41.102264', ''),
  (3, 3, 5, 'Solicitação de adoção via Painel Adotante', 'aprovada', '2026-12-11 18:18:49.102896', 3, '2026-12-11 18:25:48.429183', ''),
  (4, 4, 5, 'Pois ira me fazer feliz', 'aprovada', '2026-12-14 13:30:01.139529', 3, '2026-12-14 13:30:28.635927', ''),
  (6, 18, 5, 'por que eu me sinto solitaio e preciso de companhia', 'aprovada', '2026-12-16 12:01:29.342450', 3, '2026-12-16 12:02:27.525356', '');

-- depoimentos.json esta vazio: nenhum registro em Depoimentos.

ALTER TABLE Usuarios AUTO_INCREMENT = 8;
ALTER TABLE Pets AUTO_INCREMENT = 26;
ALTER TABLE SolicitacoesAdocao AUTO_INCREMENT = 7;
