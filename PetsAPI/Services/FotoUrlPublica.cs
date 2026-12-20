using System.Text.RegularExpressions;

namespace PetsAPI.Services
{
    public static class FotoUrlPublica
    {
        private static readonly Regex NomeImagemLocal = new(
            @"/api/Pets/imagens/(?<nome>[a-f0-9]{32}\.(?:jpg|png|webp))$",
            RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);

        public static IHttpContextAccessor? Accessor { get; set; }

        public static IHostEnvironment? Ambiente { get; set; }

        public static string? Resolver(string? url)
        {
            if (string.IsNullOrWhiteSpace(url))
            {
                return url;
            }

            if (Ambiente?.IsDevelopment() == true)
            {
                return url;
            }

            if (!EhUrlLocal(url))
            {
                return url;
            }

            var nome = ExtrairNome(url);
            var contexto = Accessor?.HttpContext;

            if (string.IsNullOrWhiteSpace(nome) || contexto == null)
            {
                return null;
            }

            var esquema = contexto.Request.Scheme;

            if (string.Equals(esquema, "http", StringComparison.OrdinalIgnoreCase) &&
                !contexto.Request.Host.Host.Contains("localhost", StringComparison.OrdinalIgnoreCase))
            {
                esquema = "https";
            }

            var origem = $"{esquema}://{contexto.Request.Host}";
            var publica = $"{origem}/api/Pets/imagens/{nome}";

            return EhUrlLocal(publica) ? null : publica;
        }

        public static bool EhUrlLocal(string url)
        {
            return url.Contains("localhost", StringComparison.OrdinalIgnoreCase) ||
                   url.Contains("127.0.0.1", StringComparison.OrdinalIgnoreCase);
        }

        public static string? ExtrairNome(string url)
        {
            var match = NomeImagemLocal.Match(url.Trim());

            return match.Success ? match.Groups["nome"].Value : null;
        }
    }
}
