
using Microsoft.AspNetCore.Mvc;
using PetsAPI.Services;

namespace PetsAPI.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class AnimaisController : ControllerBase
    {
        private readonly AnimalService _service;

        public AnimaisController(AnimalService service)
        {
            _service = service;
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
            catch (HttpRequestException)
            {
                return StatusCode(502, new
                {
                    mensagem = "Falha ao buscar cachorros."
                });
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
            catch (HttpRequestException)
            {
                return StatusCode(502, new
                {
                    mensagem = "Falha ao buscar gatos."
                });
            }
        }
    }
}
