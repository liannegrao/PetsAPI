using System.Net.Http.Headers;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace PetsAPI.Services
{
    public sealed class ArmazenamentoImagemCloudinary : IArmazenamentoImagem
    {
        private const string Pasta = "thunderpets";

        private readonly IHttpClientFactory _httpClientFactory;
        private readonly IConfiguration _configuration;
        private readonly ILogger<ArmazenamentoImagemCloudinary> _logger;

        public ArmazenamentoImagemCloudinary(
            IHttpClientFactory httpClientFactory,
            IConfiguration configuration,
            ILogger<ArmazenamentoImagemCloudinary> logger)
        {
            _httpClientFactory = httpClientFactory;
            _configuration = configuration;
            _logger = logger;
        }

        public async Task<string> SalvarAsync(
            byte[] conteudo,
            string nomeArquivo,
            string contentType,
            string urlLocal,
            CancellationToken cancellationToken)
        {
            var cloudName = _configuration["Imagens:Cloudinary:CloudName"]?.Trim();
            var apiKey = _configuration["Imagens:Cloudinary:ApiKey"]?.Trim();
            var apiSecret = _configuration["Imagens:Cloudinary:ApiSecret"];

            if (string.IsNullOrWhiteSpace(cloudName) ||
                string.IsNullOrWhiteSpace(apiKey) ||
                string.IsNullOrWhiteSpace(apiSecret) ||
                !EhNomeNuvemValido(cloudName))
            {
                throw new InvalidOperationException(
                    "Armazenamento de imagens externo indisponível.");
            }

            var timestamp = DateTimeOffset.UtcNow.ToUnixTimeSeconds().ToString();
            var assinatura = Assinar(
                $"folder={Pasta}&timestamp={timestamp}",
                apiSecret);

            using var form = new MultipartFormDataContent();
            var arquivo = new ByteArrayContent(conteudo);
            arquivo.Headers.ContentType = new MediaTypeHeaderValue(contentType);
            form.Add(arquivo, "file", nomeArquivo);
            form.Add(new StringContent(apiKey), "api_key");
            form.Add(new StringContent(timestamp), "timestamp");
            form.Add(new StringContent(assinatura), "signature");
            form.Add(new StringContent(Pasta), "folder");

            var cliente = _httpClientFactory.CreateClient("imagens-externas");
            var destino =
                $"https://api.cloudinary.com/v1_1/{cloudName}/image/upload";

            using var resposta = await cliente.PostAsync(
                destino, form, cancellationToken);

            if (!resposta.IsSuccessStatusCode)
            {
                _logger.LogWarning(
                    "Falha ao enviar imagem externa. Status {StatusCode}.",
                    (int)resposta.StatusCode);

                throw new InvalidOperationException(
                    "Armazenamento de imagens externo indisponível.");
            }

            await using var corpo = await resposta.Content.ReadAsStreamAsync(
                cancellationToken);

            using var documento = await JsonDocument.ParseAsync(
                corpo, cancellationToken: cancellationToken);

            if (!documento.RootElement.TryGetProperty(
                    "secure_url", out var url) ||
                url.ValueKind != JsonValueKind.String)
            {
                throw new InvalidOperationException(
                    "Armazenamento de imagens externo indisponível.");
            }

            var endereco = url.GetString();

            if (string.IsNullOrWhiteSpace(endereco) ||
                !endereco.StartsWith("https://", StringComparison.OrdinalIgnoreCase))
            {
                throw new InvalidOperationException(
                    "Armazenamento de imagens externo indisponível.");
            }

            return endereco;
        }

        public string? CaminhoLocal(string nomeArquivo)
        {
            return ArmazenamentoImagemLocal.CaminhoSeExistir(nomeArquivo);
        }

        private static bool EhNomeNuvemValido(string cloudName)
        {
            foreach (var caractere in cloudName)
            {
                if (char.IsAsciiLetterOrDigit(caractere) ||
                    caractere is '_' or '-')
                {
                    continue;
                }

                return false;
            }

            return cloudName.Length > 0;
        }

        private static string Assinar(string parametros, string apiSecret)
        {
            var hash = SHA1.HashData(
                Encoding.UTF8.GetBytes(parametros + apiSecret));

            return Convert.ToHexString(hash).ToLowerInvariant();
        }
    }
}
