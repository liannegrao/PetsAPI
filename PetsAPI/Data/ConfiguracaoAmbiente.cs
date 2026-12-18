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

            var complementos = CriarComplementos(
                builder.Configuration.GetConnectionString("ConexaoBanco"),
                builder.Configuration["Jwt:Chave"],
                builder.Configuration["Jwt:Issuer"],
                builder.Configuration["Jwt:Audience"],
                arquivoLocal);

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
