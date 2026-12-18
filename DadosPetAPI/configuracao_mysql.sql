-- Prepara um MySQL novo para o ThunderPets.
-- Troque TROQUE_A_SENHA antes de executar.
-- Nao execute no MySQL do SENAI CIMATEC: este arquivo nao apaga dados,
-- mas criaria o usuario app_pets de novo se ele ainda nao existir.
-- A porta nao e definida aqui. Use 3306 em um computador comum
-- e 3309 no SENAI CIMATEC, na connection string.

CREATE DATABASE IF NOT EXISTS pets_db
  CHARACTER SET utf8mb4
  COLLATE utf8mb4_unicode_ci;

CREATE USER IF NOT EXISTS 'app_pets'@'localhost'
  IDENTIFIED BY 'TROQUE_A_SENHA';

GRANT ALL PRIVILEGES ON pets_db.* TO 'app_pets'@'localhost';

FLUSH PRIVILEGES;
