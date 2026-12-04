
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PetsAPI.DTOs;
using PetsAPI.Services;

namespace PetsAPI.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class AuthController : ControllerBase
    {
        private readonly IAuthService _authService;

        public AuthController(IAuthService authService)
        {
            _authService = authService;
        }

        // CADASTRO
        [AllowAnonymous]
        [HttpPost("cadastro")]
        public async Task<IActionResult> Cadastro(
            [FromBody] CadastroDTO dto)
        {
            var resultado =
                await _authService.CadastrarAsync(dto);

            if (!resultado.Success)
            {
                return BadRequest(resultado);
            }

            return StatusCode(201, resultado);
        }

        // LOGIN
        [AllowAnonymous]
        [HttpPost("login")]
        public async Task<IActionResult> Login(
            [FromBody] LoginDTO dto)
        {
            var resultado =
                await _authService.LoginAsync(dto);

            if (!resultado.Success)
            {
                return Unauthorized(resultado);
            }

            return Ok(resultado);
        }
    }
}
