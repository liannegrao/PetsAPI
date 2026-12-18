using System.Net.Sockets;
using System.Security.Cryptography;
using System.Text.Json.Nodes;
using MySqlConnector;

namespace PetsAPI.Data
{
    public static class ConfiguracaoAmbiente
    {
        public const string ConexaoDemonstracao =
            "Server=127.0.0.1;Port=3306;Database=pets_db;User=app_pets;Password=PetsTeste-2026;Connection Timeout=5";

        public static void CompletarDesenvolvimento(WebApplicationBuilder builder)
        {
            if (!builder.Environment.IsDevelopment())
            {
                return;
            }

            var arquivoLocal = Path.Combine(
                builder.Environment.ContentRootPath,
                "appsettings.Local.json");
            var conexaoAtual = builder.Configuration.GetConnectionString("ConexaoBanco");
            var conexaoAjustada = AjustarPortaSeDemonstracao(conexaoAtual, PortaAberta);

            var complementos = CriarComplementos(
                string.IsNullOrWhiteSpace(conexaoAtual) ? null : conexaoAtual,
                builder.Configuration["Jwt:Chave"],
                builder.Configuration["Jwt:Issuer"],
                builder.Configuration["Jwt:Audience"],
                arquivoLocal);

            if ((string.IsNullOrWhiteSpace(conexaoAtual) || EhConexaoDemonstracao(conexaoAtual))
                && !string.Equals(conexaoAjustada, conexaoAtual, StringComparison.Ordinal))
            {
                complementos["ConnectionStrings:ConexaoBanco"] = conexaoAjustada;
            }

            if (complementos.Count == 0)
            {
                return;
            }

            builder.Configuration.AddInMemoryCollection(complementos);
        }

        public static Dictionary<string, string?> CriarComplementos(
            string? conexao,
            string? chaveJwt,
            string? issuer,
            string? audience,
            string arquivoLocal)
        {
            var valores = new Dictionary<string, string?>(StringComparer.Ordinal);

            if (string.IsNullOrWhiteSpace(conexao))
            {
                valores["ConnectionStrings:ConexaoBanco"] = ConexaoDemonstracao;
            }

            if (!ChaveValida(chaveJwt))
            {
                valores["Jwt:Chave"] = LerOuCriarChaveLocal(arquivoLocal);
            }

            if (string.IsNullOrWhiteSpace(issuer))
            {
                valores["Jwt:Issuer"] = "PetsAPI";
            }

            if (string.IsNullOrWhiteSpace(audience))
            {
                valores["Jwt:Audience"] = "ThunderPets";
            }

            return valores;
        }

        public static bool ChaveValida(string? chave)
        {
            if (string.IsNullOrWhiteSpace(chave))
            {
                return false;
            }

            try
            {
                return Convert.FromBase64String(chave).Length >= 32;
            }
            catch (FormatException)
            {
                return false;
            }
        }

        public static int Porta(string conexao)
        {
            return (int)new MySqlConnectionStringBuilder(conexao).Port;
        }

        public static string ConexaoNaPorta(int porta)
        {
            return $"Server=127.0.0.1;Port={porta};Database=pets_db;User=app_pets;Password=PetsTeste-2026;Connection Timeout=5";
        }

        public static bool EhConexaoDemonstracao(string? conexao)
        {
            if (string.IsNullOrWhiteSpace(conexao))
            {
                return false;
            }

            var builder = new MySqlConnectionStringBuilder(conexao);
            return builder.Server == "127.0.0.1"
                && builder.Database == "pets_db"
                && builder.UserID == "app_pets"
                && builder.Password == "PetsTeste-2026"
                && (builder.Port == 3306 || builder.Port == 3309);
        }

        public static string AjustarPortaSeDemonstracao(string? conexao, Func<int, bool> portaAberta)
        {
            if (!string.IsNullOrWhiteSpace(conexao) && !EhConexaoDemonstracao(conexao))
            {
                return conexao;
            }

            var atual = string.IsNullOrWhiteSpace(conexao) ? 3306 : Porta(conexao);
            if (portaAberta(atual))
            {
                return ConexaoNaPorta(atual);
            }

            var outra = atual == 3306 ? 3309 : 3306;
            if (portaAberta(outra))
            {
                return ConexaoNaPorta(outra);
            }

            return ConexaoNaPorta(atual);
        }

        public static bool PortaAberta(int porta)
        {
            try
            {
                using var cliente = new TcpClient();
                var conexao = cliente.ConnectAsync("127.0.0.1", porta);
                if (!conexao.Wait(TimeSpan.FromMilliseconds(400)))
                {
                    return false;
                }

                return cliente.Connected;
            }
            catch (SocketException)
            {
                return false;
            }
            catch (TimeoutException)
            {
                return false;
            }
        }

        public static bool BancoTemRegistros(string conexao)
        {
            try
            {
                using var banco = new MySqlConnection(conexao);
                banco.Open();
                using var comando = banco.CreateCommand();
                comando.CommandText = """
                    SELECT COUNT(*)
                    FROM information_schema.tables
                    WHERE table_schema = DATABASE() AND table_name = 'Usuarios'
                    """;
                if (Convert.ToInt32(comando.ExecuteScalar()) == 0)
                {
                    return false;
                }

                comando.CommandText = "SELECT COUNT(*) FROM Usuarios";
                return Convert.ToInt32(comando.ExecuteScalar()) > 0;
            }
            catch (MySqlException)
            {
                return false;
            }
        }

        private static string LerOuCriarChaveLocal(string caminho)
        {
            var existente = LerChaveLocal(caminho);
            if (ChaveValida(existente))
            {
                return existente!;
            }

            var chave = Convert.ToBase64String(RandomNumberGenerator.GetBytes(48));
            GravarChaveLocal(caminho, chave);
            return chave;
        }

        private static string? LerChaveLocal(string caminho)
        {
            if (!File.Exists(caminho))
            {
                return null;
            }

            try
            {
                var raiz = JsonNode.Parse(File.ReadAllText(caminho));
                return raiz?["Jwt"]?["Chave"]?.GetValue<string>();
            }
            catch (IOException)
            {
                return null;
            }
            catch (System.Text.Json.JsonException)
            {
                return null;
            }
        }

        private static void GravarChaveLocal(string caminho, string chave)
        {
            try
            {
                JsonObject raiz;
                if (File.Exists(caminho))
                {
                    raiz = JsonNode.Parse(File.ReadAllText(caminho)) as JsonObject
                        ?? new JsonObject();
                }
                else
                {
                    raiz = new JsonObject();
                }

                if (raiz["Jwt"] is not JsonObject jwt)
                {
                    jwt = new JsonObject();
                    raiz["Jwt"] = jwt;
                }

                jwt["Chave"] = chave;
                var pasta = Path.GetDirectoryName(caminho);
                if (!string.IsNullOrEmpty(pasta))
                {
                    Directory.CreateDirectory(pasta);
                }

                File.WriteAllText(caminho, raiz.ToJsonString(new System.Text.Json.JsonSerializerOptions
                {
                    WriteIndented = true
                }));
            }
            catch (IOException)
            {
            }
            catch (UnauthorizedAccessException)
            {
            }
        }
    }
}
