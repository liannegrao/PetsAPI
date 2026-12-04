
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MySqlConnector;
using PetsAPI.DTOs;
using PetsAPI.Services;
using PetsAPI.Repositories;

namespace PetsAPI.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    [Authorize]
    public class AdocaoController : ControllerBase
    {
        private readonly IAdocaoService _adocaoService;
        private readonly IUsuarioRepository _usuarioRepository;

        public AdocaoController(
            IAdocaoService adocaoService,
            IUsuarioRepository usuarioRepository)
        {
            _adocaoService = adocaoService;
            _usuarioRepository = usuarioRepository;
        }

        // =====================================
        // IDENTIFICAR USUÁRIO PELO TOKEN JWT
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
        // LISTAR TODAS AS SOLICITAÇÕES
        // PAINEL DO MEDIADOR
        // =====================================

        [Authorize(Roles = "mediador")]
        [HttpGet]
        public async Task<IActionResult> ObterTodos()
        {
            if (!await UsuarioAutorizadoAsync())
                return Forbid();

            var solicitacoes =
                await _adocaoService.ObterTodosAsync();

            return Ok(solicitacoes);
        }

        // =====================================
        // LISTAR SOLICITAÇÕES PENDENTES
        // =====================================

        [Authorize(Roles = "mediador")]
        [HttpGet("pendentes")]
        public async Task<IActionResult> ObterPendentes()
        {
            if (!await UsuarioAutorizadoAsync())
                return Forbid();

            var solicitacoes =
                await _adocaoService.ObterPendentesAsync();

            return Ok(solicitacoes);
        }

        // =====================================
        // HISTÓRICO DO ADOTANTE
        // =====================================

        [Authorize(Roles = "adotante")]
        [HttpGet("minhas")]
        public async Task<IActionResult> ObterMinhas()
        {
            if (!await UsuarioAutorizadoAsync())
                return Forbid();

            var solicitacoes =
                await _adocaoService
                    .ObterPorAdotanteAsync(
                        ObterUsuarioId());

            return Ok(solicitacoes);
        }

        // =====================================
        // SOLICITAÇÕES DOS ANIMAIS DO DOADOR
        // =====================================

        [Authorize(Roles = "doador")]
        [HttpGet("meus-pets")]
        public async Task<IActionResult> ObterMeusPets()
        {
            if (!await UsuarioAutorizadoAsync())
                return Forbid();

            var solicitacoes =
                await _adocaoService
                    .ObterPorDoadorAsync(
                        ObterUsuarioId());

            return Ok(solicitacoes);
        }

        // =====================================
        // SOLICITAR ADOÇÃO
        // PAINEL DO ADOTANTE
        // =====================================

        [Authorize(Roles = "adotante")]
        [HttpPost]
        public async Task<IActionResult> Solicitar(
            [FromBody] CriarAdocaoDTO dto)
        {
            if (!await UsuarioAutorizadoAsync())
                return Forbid();

            try
            {
                var solicitacao =
                    await _adocaoService.SolicitarAsync(
                        dto, ObterUsuarioId());

                return StatusCode(201, solicitacao);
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
            catch (Exception ex)
                when (ConflitoBanco(ex))
            {
                return Conflict(new
                {
                    mensagem =
                        "Operação simultânea. Tente novamente."
                });
            }
        }

        // =====================================
        // APROVAR OU REJEITAR ADOÇÃO
        // PAINEL DO MEDIADOR
        // =====================================

        [Authorize(Roles = "mediador")]
        [HttpPatch("{id:int}/avaliar")]
        public async Task<IActionResult> Avaliar(
            int id,
            [FromBody] AvaliarAdocaoDTO dto)
        {
            if (!await UsuarioAutorizadoAsync())
                return Forbid();

            try
            {
                var solicitacao =
                    await _adocaoService.AvaliarAsync(
                        id, dto, ObterUsuarioId());

                return Ok(solicitacao);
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
            catch (Exception ex)
                when (ConflitoBanco(ex))
            {
                return Conflict(new
                {
                    mensagem =
                        "Operação simultânea. Atualize a lista."
                });
            }
        }

        // =====================================
        // TRATAR CONFLITOS SIMULTÂNEOS
        // =====================================

        private static bool ConflitoBanco(Exception ex)
        {
            for (Exception? erro = ex;
                 erro != null;
                 erro = erro.InnerException)
            {
                if (erro is DbUpdateConcurrencyException)
                    return true;

                if (erro is MySqlException mysql &&
                    (mysql.Number == 1213 ||
                     mysql.Number == 1205))
                    return true;
            }

            return false;
        }
    }
}
