
using Microsoft.AspNetCore.Mvc;
using PetsAPI.DTOs;
using PetsAPI.Models;
using PetsAPI.Repositories;
using PetsAPI.Services;

namespace PetsAPI.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class AnimaisController : ControllerBase
    {
        private readonly AnimalService _service;
        private readonly IPetRepository _pets;

        public AnimaisController(
            AnimalService service,
            IPetRepository pets)
        {
            _service = service;
            _pets = pets;
        }

        // =====================================
        // GET - CATÁLOGO ÚNICO
        // A mesma lista, na mesma ordem, para
        // o mediador e para o adotante.
        // =====================================

        [HttpGet("catalogo")]
        public async Task<IActionResult> GetCatalogo(
            [FromQuery] int quantidade = 15)
        {
            try
            {
                var animais = await _service
                    .ObterCatalogoAsync(quantidade);

                if (animais.Count == 0)
                {
                    return Ok(await CatalogoDoBancoAsync());
                }

                var vinculos = await _pets
                    .ObterVinculosCatalogoAsync();
                var porCodigo = vinculos
                    .Where(p => !string.IsNullOrWhiteSpace(p.Cuidados))
                    .GroupBy(p => p.Cuidados!)
                    .ToDictionary(
                        grupo => grupo.Key,
                        grupo => EscolherVinculo(grupo));

                var catalogo = new List<CatalogoAnimalDTO>();

                foreach (var animal in animais)
                {
                    var codigo = PetService.MontarCodigoCatalogo(
                        animal.Tipo,
                        animal.IdExterno);

                    if (codigo == null)
                    {
                        continue;
                    }

                    var item = new CatalogoAnimalDTO
                    {
                        IdExterno = animal.IdExterno,
                        CodigoCatalogo = codigo,
                        Tipo = animal.Tipo,
                        Raca = animal.Raca,
                        Imagem = animal.Imagem,
                        Origem = animal.Origem,
                        Temperamento = animal.Temperamento,
                        ExpectativaVida = animal.ExpectativaVida,
                        Peso = animal.Peso,
                        Status = "indisponivel",
                        Adotado = false
                    };

                    if (porCodigo.TryGetValue(codigo, out var pet))
                    {
                        var adotado = pet.Adotado ||
                                      pet.Status == "adotado";

                        item.PetId = pet.Id;
                        item.Adotado = adotado;
                        item.Status = !adotado &&
                                      pet.Status == "disponivel"
                            ? "disponivel"
                            : "indisponivel";
                    }

                    catalogo.Add(item);
                }

                return Ok(catalogo);
            }
            catch (Exception ex) when (
                ex is HttpRequestException ||
                ex is TaskCanceledException ||
                ex is TimeoutException)
            {
                return Ok(await CatalogoDoBancoAsync());
            }
        }

        private async Task<List<CatalogoAnimalDTO>> CatalogoDoBancoAsync()
        {
            var pets = await _pets.ObterDisponiveisAsync();
            var catalogo = new List<CatalogoAnimalDTO>();

            foreach (var pet in pets)
            {
                var tipo = pet.Especie?.Trim()
                    .Equals("gato", StringComparison.OrdinalIgnoreCase) == true
                    ? "Gato"
                    : "Cachorro";
                var idExterno = IdExternoLocal(pet);
                var codigo = PetService.MontarCodigoCatalogo(tipo, idExterno);

                if (codigo == null)
                {
                    continue;
                }

                catalogo.Add(new CatalogoAnimalDTO
                {
                    IdExterno = idExterno,
                    CodigoCatalogo = codigo,
                    Tipo = tipo,
                    Raca = Texto(pet.Raca),
                    Imagem = FotoUrlPublica.Resolver(pet.FotoUrl) ?? "",
                    Origem = Texto(pet.Localizacao),
                    Temperamento = Texto(pet.Personalidade),
                    ExpectativaVida = "Não informado",
                    Peso = "Não informado",
                    PetId = pet.Id,
                    Adotado = false,
                    Status = "disponivel"
                });
            }

            return catalogo;
        }

        private static string IdExternoLocal(Pet pet)
        {
            const string prefixo = "tp-catalogo:";
            var cuidados = pet.Cuidados?.Trim() ?? "";

            if (cuidados.StartsWith(prefixo, StringComparison.Ordinal))
            {
                var partes = cuidados.Split(':', 3);
                if (partes.Length == 3 &&
                    !string.IsNullOrWhiteSpace(partes[2]))
                {
                    return partes[2];
                }
            }

            return "local-" + pet.Id;
        }

        private async Task<List<AnimalDTO>> AnimaisLocaisAsync(
            string especie,
            int quantidade)
        {
            var pets = await _pets.ObterPorEspecieAsync(especie);
            var tipo = especie.Equals("gato", StringComparison.OrdinalIgnoreCase)
                ? "Gato"
                : "Cachorro";

            return pets
                .Take(Math.Clamp(quantidade, 1, 25))
                .Select(pet => new AnimalDTO
                {
                    IdExterno = IdExternoLocal(pet),
                    Tipo = tipo,
                    Raca = Texto(pet.Raca),
                    Imagem = FotoUrlPublica.Resolver(pet.FotoUrl) ?? "",
                    Origem = Texto(pet.Localizacao),
                    Temperamento = Texto(pet.Personalidade),
                    ExpectativaVida = "Não informado",
                    Peso = "Não informado"
                })
                .ToList();
        }

        private async Task<List<string>> RacasDoBancoAsync(string especie)
        {
            var pets = await _pets.ObterPorEspecieAsync(especie);

            return pets
                .Select(pet => pet.Raca?.Trim())
                .Where(raca => !string.IsNullOrWhiteSpace(raca))
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .OrderBy(raca => raca)
                .Cast<string>()
                .ToList();
        }

        private async Task<List<string>> RacasDeContingenciaAsync(string especie)
        {
            var nomes = new HashSet<string>(
                _service.RacasDeContingencia(especie),
                StringComparer.OrdinalIgnoreCase);

            foreach (var raca in await RacasDoBancoAsync(especie))
            {
                nomes.Add(raca);
            }

            return nomes
                .OrderBy(raca => raca, StringComparer.Create(
                    new System.Globalization.CultureInfo("pt-BR"), true))
                .ToList();
        }

        private static string Texto(string? valor)
        {
            return string.IsNullOrWhiteSpace(valor)
                ? "Não informado"
                : valor.Trim();
        }

        private static Pet EscolherVinculo(IEnumerable<Pet> pets)
        {
            var lista = pets.ToList();

            return lista.FirstOrDefault(p =>
                    !p.Adotado &&
                    p.Status != "adotado" &&
                    p.Status == "disponivel")
                ?? lista.FirstOrDefault(p =>
                    !p.Adotado &&
                    p.Status != "adotado")
                ?? lista[0];
        }

        // =====================================
        // GET - LISTAR CACHORROS
        // =====================================

        [HttpGet("cachorros")]
        public async Task<IActionResult> GetCachorros(
            [FromQuery] int quantidade = 10)
        {
            try
            {
                var cachorros = await _service
                    .BuscarCachorrosAsync(quantidade);

                return Ok(cachorros);
            }
            catch (Exception ex) when (
                ex is HttpRequestException ||
                ex is TaskCanceledException ||
                ex is TimeoutException)
            {
                return Ok(await AnimaisLocaisAsync("cachorro", quantidade));
            }
        }

        // =====================================
        // GET - LISTAR GATOS
        // =====================================

        [HttpGet("gatos")]
        public async Task<IActionResult> GetGatos(
            [FromQuery] int quantidade = 10)
        {
            try
            {
                var gatos = await _service
                    .BuscarGatosAsync(quantidade);

                return Ok(gatos);
            }
            catch (Exception ex) when (
                ex is HttpRequestException ||
                ex is TaskCanceledException ||
                ex is TimeoutException)
            {
                return Ok(await AnimaisLocaisAsync("gato", quantidade));
            }
        }

        // =====================================
        // GET - NOMES DE RAÇAS
        // =====================================

        [HttpGet("racas")]
        public async Task<IActionResult> GetRacas(
            [FromQuery] string? especie)
        {
            var normalizada = especie?.Trim().ToLowerInvariant();

            if (normalizada is not ("cachorro" or "gato"))
            {
                return BadRequest(new
                {
                    mensagem = "Informe a espécie: cachorro ou gato."
                });
            }

            try
            {
                var racas = await _service.ListarRacasAsync(normalizada);

                if (racas.Count == 0)
                {
                    racas = await RacasDeContingenciaAsync(normalizada);
                }

                return Ok(racas);
            }
            catch (Exception ex) when (
                ex is HttpRequestException ||
                ex is TaskCanceledException ||
                ex is TimeoutException)
            {
                return Ok(await RacasDeContingenciaAsync(normalizada));
            }
        }
    }
}
