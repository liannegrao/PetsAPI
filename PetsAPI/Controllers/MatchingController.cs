
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PetsAPI.Services;

namespace PetsAPI.Controllers
{
    [Route("api/Pets/matching")]
    [ApiController]
    public class MatchingController : ControllerBase
    {
        private readonly IMatchingService _matchingService;

        public MatchingController(
            IMatchingService matchingService)
        {
            _matchingService = matchingService;
        }

        // =====================================
        // BUSCAR ANIMAIS COMPATÍVEIS
        // =====================================

        [AllowAnonymous]
        [HttpGet]
        public async Task<IActionResult> BuscarCompativeis(
            [FromQuery] string? energia = null)
        {
            try
            {
                var pets =
                    await _matchingService
                        .BuscarCompativeisAsync(energia);

                return Ok(pets);
            }
            catch (InvalidOperationException ex)
            {
                return BadRequest(new
                {
                    mensagem = ex.Message
                });
            }
        }
    }
}
