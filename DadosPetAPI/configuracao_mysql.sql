-- Prepara um MySQL novo para o ThunderPets.
-- Senha publica de demonstracao, exclusiva deste exemplo.
-- Nao execute no MySQL do SENAI CIMATEC (porta 3309).
-- O script DadosPetAPI/preparar.ps1 faz estes mesmos passos e recusa a porta 3309.

CREATE DATABASE IF NOT EXISTS pets_db
  CHARACTER SET utf8mb4
  COLLATE utf8mb4_unicode_ci;

CREATE USER IF NOT EXISTS 'app_pets'@'localhost'
  IDENTIFIED BY 'PetsTeste-2026';

CREATE USER IF NOT EXISTS 'app_pets'@'127.0.0.1'
  IDENTIFIED BY 'PetsTeste-2026';

GRANT ALL PRIVILEGES ON pets_db.* TO 'app_pets'@'localhost';
GRANT ALL PRIVILEGES ON pets_db.* TO 'app_pets'@'127.0.0.1';

FLUSH PRIVILEGES;
