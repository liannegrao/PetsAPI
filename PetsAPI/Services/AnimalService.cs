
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

                    animais.Add(new AnimalDTO
                    {
                        IdExterno = animal.Id,

                        Tipo = tipo,

                        Imagem = animal.Url,

                        Raca = raca?.Name
                            ?? "Não informado",

                        Origem = raca?.Origin
                            ?? "Não informado",

                        Temperamento = raca?.Temperament
                            ?? "Não informado",

                        ExpectativaVida = raca?.LifeSpan
                            ?? "Não informado",

                        Peso = raca?.Weight?.Metric
                            ?? "Não informado"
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

        public class BreedResponse
        {
            public string? Name { get; set; }

            public string? Origin { get; set; }

            public string? Temperament { get; set; }

            [JsonPropertyName("life_span")]
            public string? LifeSpan { get; set; }

            public WeightResponse? Weight { get; set; }
        }

        public class WeightResponse
        {
            public string? Metric { get; set; }
        }
    }
}
