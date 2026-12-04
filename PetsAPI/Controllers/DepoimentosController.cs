
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PetsAPI.DTOs;
using PetsAPI.Services;
using PetsAPI.Repositories;

namespace PetsAPI.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    [Authorize]
    public class DepoimentosController : ControllerBase
    {
        private readonly IDepoimentoService _service;
        private readonly IUsuarioRepository _usuarioRepository;

        public DepoimentosController(
            IDepoimentoService service,
            IUsuarioRepository usuarioRepository)
        {
            _service = service;
            _usuarioRepository = usuarioRepository;
        }

        // =====================================
        // IDENTIFICAR USUÁRIO PELO JWT
        // =====================================

        private int ObterUsuarioId()
        {
            return int.TryParse(
                User.FindFirst("sub")?.Value,
                out int id) ? id : 0;
        }

        private async Task<bool> UsuarioAutorizadoAsync()
        {
            var usuario =
                await _usuarioRepository.ObterPorIdAsync(
                    ObterUsuarioId());

            return usuario != null &&
                   usuario.Ativo &&
                   User.IsInRole(
                       usuario.Perfil.ToLowerInvariant());
        }

        // =====================================
        // LISTAR DEPOIMENTOS PUBLICADOS NO SITE
        // =====================================

        [AllowAnonymous]
        [HttpGet]
        [HttpGet("aprovados")]
        public async Task<IActionResult> ObterAprovados()
        {
            var depoimentos =
                await _service.ObterAprovadosAsync();

            return Ok(depoimentos);
        }

        // =====================================
        // LISTAR TODOS - MEDIADOR
        // =====================================

        [Authorize(Roles = "mediador")]
        [HttpGet("todos")]
        public async Task<IActionResult> ObterTodos()
        {
            if (!await UsuarioAutorizadoAsync())
                return Forbid();

            var depoimentos =
                await _service.ObterTodosAsync();

            return Ok(depoimentos);
        }

        // =====================================
        // LISTAR DEPOIMENTOS PENDENTES
        // =====================================

        [Authorize(Roles = "mediador")]
        [HttpGet("pendentes")]
        public async Task<IActionResult> ObterPendentes()
        {
            if (!await UsuarioAutorizadoAsync())
                return Forbid();

            var depoimentos =
                await _service.ObterPendentesAsync();

            return Ok(depoimentos);
        }

        // =====================================
        // LISTAR MEUS DEPOIMENTOS
        // =====================================

        [HttpGet("meus")]
        public async Task<IActionResult> ObterMeus()
        {
            if (!await UsuarioAutorizadoAsync())
                return Forbid();

            var depoimentos =
                await _service.ObterPorUsuarioAsync(
                    ObterUsuarioId());

            return Ok(depoimentos);
        }

        // =====================================
        // CADASTRAR DEPOIMENTO
        // =====================================

        [HttpPost]
        public async Task<IActionResult> Cadastrar(
            [FromBody] CriarDepoimentoDTO dto)
        {
            if (!await UsuarioAutorizadoAsync())
                return Forbid();

            try
            {
                var depoimento =
                    await _service.CadastrarAsync(
                        dto, ObterUsuarioId());

                return StatusCode(201, depoimento);
            }
            catch (UnauthorizedAccessException)
            {
                return Forbid();
            }
            catch (InvalidOperationException ex)
            {
                return BadRequest(new
                {
                    mensagem = ex.Message
                });
            }
        }

        // =====================================
        // APROVAR OU REJEITAR - MEDIADOR
        // =====================================

        [Authorize(Roles = "mediador")]
        [HttpPatch("{id:int}/avaliar")]
        public async Task<IActionResult> Avaliar(
            int id,
            [FromBody] AvaliarDepoimentoDTO dto)
        {
            if (!await UsuarioAutorizadoAsync())
                return Forbid();

            try
            {
                var depoimento =
                    await _service.AvaliarAsync(
                        id, dto, ObterUsuarioId());

                return Ok(depoimento);
            }
            catch (UnauthorizedAccessException)
            {
                return Forbid();
            }
            catch (KeyNotFoundException ex)
            {
                return NotFound(new
                {
                    mensagem = ex.Message
                });
            }
            catch (InvalidOperationException ex)
            {
                return Conflict(new
                {
                    mensagem = ex.Message
                });
            }
        }

        // =====================================
        // EXCLUIR DEPOIMENTO
        // =====================================

        [HttpDelete("{id:int}")]
        public async Task<IActionResult> Excluir(int id)
        {
            if (!await UsuarioAutorizadoAsync())
                return Forbid();

            try
            {
                var excluido =
                    await _service.ExcluirAsync(
                        id, ObterUsuarioId());

                if (!excluido)
                {
                    return NotFound(new
                    {
                        mensagem =
                            "Depoimento não encontrado."
                    });
                }

                return NoContent();
            }
            catch (UnauthorizedAccessException)
            {
                return Forbid();
            }
        }
    }
}
