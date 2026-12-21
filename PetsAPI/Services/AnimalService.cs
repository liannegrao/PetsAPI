
using System.Globalization;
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
        // CATÁLOGO ESTÁVEL
        // Uma busca de cães e outra de gatos,
        // guardadas na memória e devolvidas
        // na mesma ordem até o prazo expirar.
        // =====================================

        public async Task<List<AnimalDTO>> ObterCatalogoAsync(
            int quantidade = 15)
        {
            quantidade = Math.Clamp(quantidade, 1, 25);

            var emCache = CopiarCache(quantidade);

            if (emCache != null)
            {
                return emCache;
            }

            if (DateTime.UtcNow < _falhaCatalogoAte)
            {
                return new List<AnimalDTO>();
            }

            await _travaCatalogo.WaitAsync();

            try
            {
                emCache = CopiarCache(quantidade);

                if (emCache != null)
                {
                    return emCache;
                }

                if (DateTime.UtcNow < _falhaCatalogoAte)
                {
                    return new List<AnimalDTO>();
                }

                try
                {
                    var cachorros =
                        await BuscarCachorrosAsync(quantidade);
                    var gatos =
                        await BuscarGatosAsync(quantidade);
                    var itens = MontarListaEstavel(
                        cachorros, gatos);

                    if (itens.Count == 0)
                    {
                        RegistrarFalhaCatalogo();
                        return new List<AnimalDTO>();
                    }

                    _catalogoEmCache = new CacheCatalogo
                    {
                        ExpiraEm = DateTime.UtcNow.AddHours(12),
                        Quantidade = quantidade,
                        Itens = itens
                    };

                    return CopiarAnimais(itens);
                }
                catch (Exception ex) when (
                    EhFalhaApiExterna(ex) &&
                    TemCacheDaQuantidade(quantidade))
                {
                    return CopiarAnimais(_catalogoEmCache!.Itens);
                }
                catch (Exception ex) when (EhFalhaApiExterna(ex))
                {
                    RegistrarFalhaCatalogo();
                    return new List<AnimalDTO>();
                }
            }
            finally
            {
                _travaCatalogo.Release();
            }
        }

        private static DateTime _falhaCatalogoAte = DateTime.MinValue;

        private static void RegistrarFalhaCatalogo()
        {
            _falhaCatalogoAte = DateTime.UtcNow.AddMinutes(10);
        }

        private static readonly SemaphoreSlim _travaCatalogo = new(1, 1);

        private static CacheCatalogo? _catalogoEmCache;

        private sealed class CacheCatalogo
        {
            public DateTime ExpiraEm { get; init; }

            public int Quantidade { get; init; }

            public List<AnimalDTO> Itens { get; init; } = new();
        }

        private static bool TemCacheDaQuantidade(int quantidade)
        {
            return _catalogoEmCache != null &&
                   _catalogoEmCache.Quantidade == quantidade &&
                   _catalogoEmCache.Itens.Count > 0;
        }

        private static List<AnimalDTO>? CopiarCache(int quantidade)
        {
            var cache = _catalogoEmCache;

            if (cache == null ||
                cache.Quantidade != quantidade ||
                cache.ExpiraEm <= DateTime.UtcNow)
            {
                return null;
            }

            return CopiarAnimais(cache.Itens);
        }

        private static List<AnimalDTO> MontarListaEstavel(
            List<AnimalDTO> cachorros,
            List<AnimalDTO> gatos)
        {
            var itens = new List<AnimalDTO>();
            var vistos = new HashSet<string>(StringComparer.Ordinal);

            foreach (var animal in cachorros.Concat(gatos))
            {
                var id = animal.IdExterno?.Trim() ?? "";

                if (id.Length == 0 || id.Any(char.IsWhiteSpace))
                {
                    continue;
                }

                animal.IdExterno = id;

                if (!vistos.Add(animal.Tipo + ":" + id))
                {
                    continue;
                }

                itens.Add(animal);
            }

            return itens;
        }

        private static List<AnimalDTO> CopiarAnimais(
            List<AnimalDTO> itens)
        {
            return itens.Select(animal => new AnimalDTO
            {
                IdExterno = animal.IdExterno,
                Tipo = animal.Tipo,
                Raca = animal.Raca,
                Imagem = animal.Imagem,
                Origem = animal.Origem,
                Temperamento = animal.Temperamento,
                ExpectativaVida = animal.ExpectativaVida,
                Peso = animal.Peso
            }).ToList();
        }

        // =====================================
        // LISTAR NOMES DE RAÇAS
        // =====================================

        public async Task<List<string>> ListarRacasAsync(string especie)
        {
            var gato = string.Equals(
                especie, "gato", StringComparison.OrdinalIgnoreCase);
            var tipo = gato ? "Gato" : "Cachorro";

            if (TentarObterRacasEmCache(tipo, out var emCache))
            {
                return emCache;
            }

            List<string> nomes;

            try
            {
                nomes = await BuscarNomesDeRacasAsync(tipo);
            }
            catch (Exception ex) when (EhFalhaApiExterna(ex))
            {
                return RacasDeContingencia(especie);
            }

            if (nomes.Count == 0)
            {
                return RacasDeContingencia(especie);
            }

            GuardarRacasEmCache(tipo, nomes);
            return nomes.ToList();
        }

        public List<string> RacasDeContingencia(string especie)
        {
            var gato = string.Equals(
                especie, "gato", StringComparison.OrdinalIgnoreCase);
            var origem = gato ? ContingenciaGatos : ContingenciaCachorros;
            var comparador = StringComparer.Create(
                new CultureInfo("pt-BR"), true);

            return origem
                .OrderBy(nome => nome, comparador)
                .ToList();
        }

        private static readonly string[] ContingenciaCachorros =
        [
            "Australian Shepherd",
            "Beagle",
            "Border Collie",
            "Boxer",
            "Bulldog",
            "Chihuahua",
            "Cocker Spaniel",
            "Dachshund",
            "Doberman Pinscher",
            "French Bulldog",
            "German Shepherd",
            "Golden Retriever",
            "Labrador Retriever",
            "Maltese",
            "Poodle",
            "Pug",
            "Rottweiler",
            "Shih Tzu",
            "Siberian Husky",
            "Yorkshire Terrier"
        ];

        private static readonly string[] ContingenciaGatos =
        [
            "Abyssinian",
            "American Shorthair",
            "Bengal",
            "Birman",
            "British Shorthair",
            "Exotic Shorthair",
            "Maine Coon",
            "Norwegian Forest Cat",
            "Oriental Shorthair",
            "Persian",
            "Ragdoll",
            "Russian Blue",
            "Savannah",
            "Scottish Fold",
            "Siamese",
            "Sphynx"
        ];

        private async Task<List<string>> BuscarNomesDeRacasAsync(string tipo)
        {
            var gato = tipo.Equals("Gato", StringComparison.OrdinalIgnoreCase);
            var configuracao = gato ? "Apis:CatApiKey" : "Apis:DogApiKey";
            var url = gato
                ? "https://api.thecatapi.com/v1/breeds"
                : "https://api.thedogapi.com/v1/breeds";
            var chave = _config[configuracao];

            if (string.IsNullOrWhiteSpace(chave))
            {
                throw new HttpRequestException(
                    $"Chave da API de {tipo} não configurada.");
            }

            using var requisicao = new HttpRequestMessage(HttpMethod.Get, url);
            requisicao.Headers.Add("x-api-key", chave);

            using var resposta = await _http.SendAsync(requisicao);
            resposta.EnsureSuccessStatusCode();

            var racas = await resposta.Content
                .ReadFromJsonAsync<List<BreedResponse>>();
            var comparador = StringComparer.Create(
                new CultureInfo("pt-BR"), true);
            var nomes = new SortedSet<string>(comparador);

            if (racas == null)
            {
                return new List<string>();
            }

            foreach (var raca in racas)
            {
                var nome = raca.Name?.Trim();

                if (!string.IsNullOrWhiteSpace(nome))
                {
                    nomes.Add(nome);
                }
            }

            return nomes.ToList();
        }

        private static readonly Dictionary<string, CacheRacas> _racasEmCache =
            new(StringComparer.OrdinalIgnoreCase);

        private static readonly object _travaRacas = new();

        private sealed class CacheRacas
        {
            public DateTime ExpiraEm { get; init; }

            public List<string> Nomes { get; init; } = new();
        }

        private static bool TentarObterRacasEmCache(
            string tipo, out List<string> nomes)
        {
            lock (_travaRacas)
            {
                if (_racasEmCache.TryGetValue(tipo, out var cache) &&
                    cache.ExpiraEm > DateTime.UtcNow)
                {
                    nomes = cache.Nomes.ToList();
                    return true;
                }
            }

            nomes = new List<string>();
            return false;
        }

        private static void GuardarRacasEmCache(
            string tipo, List<string> nomes)
        {
            lock (_travaRacas)
            {
                _racasEmCache[tipo] = new CacheRacas
                {
                    ExpiraEm = DateTime.UtcNow.AddMinutes(30),
                    Nomes = nomes.ToList()
                };
            }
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
            catch (Exception ex) when (EhFalhaApiExterna(ex))
            {
                Console.WriteLine(
                    $"Erro na API de {tipo}: {ex.Message}");

                throw new HttpRequestException(
                    $"Falha ao consultar a API de {tipo}.",
                    ex);
            }
        }

        // =====================================
        // RESPOSTA DAS APIS EXTERNAS
        // =====================================

        private static bool EhFalhaApiExterna(Exception ex)
        {
            return ex is HttpRequestException ||
                   ex is TaskCanceledException ||
                   ex is TimeoutException ||
                   ex is System.Text.Json.JsonException;
        }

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
