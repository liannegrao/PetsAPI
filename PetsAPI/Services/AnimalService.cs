
using System.Net.Http.Json;
using System.Text.Json.Serialization;
using PetsAPI.DTOs;

namespace PetsAPI.Services
{
    public class AnimalService
    {
        private readonly HttpClient _http;
        private readonly IConfiguration _config;

        public AnimalService(
            HttpClient http,
            IConfiguration config)
        {
            _http = http;
            _config = config;
        }

        // =====================================
        // LISTAR CACHORROS
        // =====================================

        public async Task<List<AnimalDTO>> BuscarCachorrosAsync(
            int quantidade = 10)
        {
            return await BuscarAnimaisAsync(
                "Cachorro",
                "https://api.thedogapi.com/v1/images/search",
                "Apis:DogApiKey",
                quantidade);
        }

        // =====================================
        // LISTAR GATOS
        // =====================================

        public async Task<List<AnimalDTO>> BuscarGatosAsync(
            int quantidade = 10)
        {
            return await BuscarAnimaisAsync(
                "Gato",
                "https://api.thecatapi.com/v1/images/search",
                "Apis:CatApiKey",
                quantidade);
        }

        // =====================================
        // BUSCAR LISTA DE ANIMAIS
        // =====================================

        private async Task<List<AnimalDTO>> BuscarAnimaisAsync(
            string tipo,
            string url,
            string configuracao,
            int quantidade)
        {
            quantidade = Math.Clamp(quantidade, 1, 25);

            var chave = _config[configuracao];

            if (string.IsNullOrWhiteSpace(chave))
            {
                throw new HttpRequestException(
                    $"Chave da API de {tipo} não configurada.");
            }

            using var requisicao = new HttpRequestMessage(
                HttpMethod.Get,
                $"{url}?limit={quantidade}&has_breeds=1&include_breeds=1");

            requisicao.Headers.Add("x-api-key", chave);

            try
            {
                using var resposta =
                    await _http.SendAsync(requisicao);

                resposta.EnsureSuccessStatusCode();

                var dados = await resposta.Content
                    .ReadFromJsonAsync<List<AnimalResponse>>();

                var animais = new List<AnimalDTO>();

                if (dados == null)
                {
                    return animais;
                }

                foreach (var animal in dados)
                {
                    if (string.IsNullOrWhiteSpace(animal.Url))
                        continue;

                    var raca = animal.Breeds?.FirstOrDefault();

                    var nomeRaca = raca?.Name?.Trim();
                    var peso = ExtrairPeso(raca?.Weight);

                    if (string.IsNullOrWhiteSpace(peso))
                    {
                        peso = await ObterPesoDaRacaAsync(
                            tipo,
                            nomeRaca,
                            chave);
                    }

                    animais.Add(new AnimalDTO
                    {
                        IdExterno = animal.Id,

                        Tipo = tipo,

                        Imagem = animal.Url,

                        Raca = string.IsNullOrWhiteSpace(nomeRaca)
                            ? "Não informado"
                            : nomeRaca,

                        Origem = raca?.Origin
                            ?? "Não informado",

                        Temperamento = raca?.Temperament
                            ?? "Não informado",

                        ExpectativaVida = raca?.LifeSpan
                            ?? "Não informado",

                        Peso = string.IsNullOrWhiteSpace(peso)
                            ? "Não informado"
                            : peso
                    });
                }

                return animais;
            }
            catch (HttpRequestException ex)
            {
                Console.WriteLine(
                    $"Erro na API de {tipo}: {ex.Message}");

                Console.WriteLine(
                    $"Status HTTP: {ex.StatusCode}");

                Console.WriteLine(
                    $"Erro interno: {ex.InnerException?.Message}");

                throw;
            }
        }

        // =====================================
        // RESPOSTA DAS APIS EXTERNAS
        // =====================================

        public class AnimalResponse
        {
            public string Id { get; set; } = "";

            public string Url { get; set; } = "";

            public List<BreedResponse>? Breeds { get; set; }
        }

        private readonly Dictionary<string, Dictionary<string, string>>
            _pesosPorTipo = new(StringComparer.OrdinalIgnoreCase);

        private async Task<string?> ObterPesoDaRacaAsync(
            string tipo,
            string? nomeRaca,
            string chave)
        {
            if (string.IsNullOrWhiteSpace(nomeRaca))
            {
                return null;
            }

            if (!_pesosPorTipo.TryGetValue(tipo, out var mapa))
            {
                mapa = await CarregarPesosAsync(tipo, chave);
                _pesosPorTipo[tipo] = mapa;
            }

            return mapa.TryGetValue(nomeRaca.Trim(), out var peso)
                ? peso
                : null;
        }

        private async Task<Dictionary<string, string>> CarregarPesosAsync(
            string tipo,
            string chave)
        {
            var mapa = new Dictionary<string, string>(
                StringComparer.OrdinalIgnoreCase);

            var url = tipo.Equals("Gato", StringComparison.OrdinalIgnoreCase)
                ? "https://api.thecatapi.com/v1/breeds"
                : "https://api.thedogapi.com/v1/breeds";

            using var requisicao = new HttpRequestMessage(
                HttpMethod.Get,
                url);

            requisicao.Headers.Add("x-api-key", chave);

            using var resposta = await _http.SendAsync(requisicao);
            resposta.EnsureSuccessStatusCode();

            var racas = await resposta.Content
                .ReadFromJsonAsync<List<BreedResponse>>();

            if (racas == null)
            {
                return mapa;
            }

            foreach (var raca in racas)
            {
                var nome = raca.Name?.Trim();
                var peso = ExtrairPeso(raca.Weight);

                if (!string.IsNullOrWhiteSpace(nome) &&
                    !string.IsNullOrWhiteSpace(peso))
                {
                    mapa[nome] = peso;
                }
            }

            return mapa;
        }

        private static string? ExtrairPeso(WeightResponse? peso)
        {
            var metrico = FormatarQuilos(peso?.Metric);

            if (!string.IsNullOrWhiteSpace(metrico))
            {
                return metrico;
            }

            return ConverterLibrasParaQuilos(peso?.Imperial);
        }

        private static string? FormatarQuilos(string? texto)
        {
            if (string.IsNullOrWhiteSpace(texto))
            {
                return null;
            }

            var numeros = System.Text.RegularExpressions.Regex
                .Matches(texto, @"\d+(?:[.,]\d+)?")
                .Select(item =>
                    decimal.Parse(
                        item.Value.Replace(',', '.'),
                        System.Globalization.CultureInfo.InvariantCulture))
                .ToList();

            if (numeros.Count == 0)
            {
                return null;
            }

            if (numeros.Count == 1)
            {
                return numeros[0].ToString(
                    System.Globalization.CultureInfo.InvariantCulture) + " kg";
            }

            return $"{numeros.Min()} - {numeros.Max()} kg";
        }

        private static string? ConverterLibrasParaQuilos(
            string? libras)
        {
            if (string.IsNullOrWhiteSpace(libras))
            {
                return null;
            }

            var numeros = System.Text.RegularExpressions.Regex
                .Matches(libras, @"\d+(?:[.,]\d+)?")
                .Select(item =>
                    decimal.Parse(
                        item.Value.Replace(',', '.'),
                        System.Globalization.CultureInfo.InvariantCulture))
                .Select(valor =>
                    Math.Round(valor * 0.45359237m, 1))
                .ToList();

            if (numeros.Count == 0)
            {
                return null;
            }

            if (numeros.Count == 1)
            {
                return numeros[0].ToString(
                    System.Globalization.CultureInfo.InvariantCulture) + " kg";
            }

            return $"{numeros.Min()} - {numeros.Max()} kg";
        }

        public class BreedResponse
        {
            public string? Name { get; set; }

            public string? Origin { get; set; }

            public string? Temperament { get; set; }

            [JsonPropertyName("life_span")]
            public string? LifeSpan { get; set; }

            [JsonPropertyName("weight")]
            public WeightResponse? Weight { get; set; }
        }

        public class WeightResponse
        {
            [JsonPropertyName("metric")]
            public string? Metric { get; set; }

            [JsonPropertyName("imperial")]
            public string? Imperial { get; set; }
        }
    }
}
