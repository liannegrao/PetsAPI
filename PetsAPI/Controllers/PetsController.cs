
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PetsAPI.DTOs;
using PetsAPI.Models;
using PetsAPI.Services;
using PetsAPI.Repositories;

namespace PetsAPI.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    [Authorize]
    public class PetsController : ControllerBase
    {
        private readonly IPetService _petService;
        private readonly IUsuarioRepository _usuarioRepository;

        public PetsController(
            IPetService petService,
            IUsuarioRepository usuarioRepository)
        {
            _petService = petService;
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
        // LISTAR ANIMAIS - PAINEL DO ADOTANTE
        // =====================================

        [AllowAnonymous]
        [HttpGet]
        [HttpGet("disponiveis")]
        public async Task<IActionResult> ObterDisponiveis()
        {
            var pets =
                await _petService.ObterDisponiveisAsync();

            return Ok(pets);
        }

        // =====================================
        // LISTAR TODOS - PAINEL DO MEDIADOR
        // =====================================

        [Authorize(Roles = "mediador")]
        [HttpGet("todos")]
        public async Task<IActionResult> ObterTodos()
        {
            if (!await UsuarioAutorizadoAsync())
                return Forbid();

            var pets = await _petService.ObterTodosAsync();

            return Ok(pets);
        }

        // =====================================
        // LISTAR ANIMAIS DO PRÓPRIO DOADOR
        // =====================================

        [Authorize(Roles = "doador")]
        [HttpGet("meus")]
        public async Task<IActionResult> ObterMeusPets()
        {
            if (!await UsuarioAutorizadoAsync())
                return Forbid();

            var pets =
                await _petService.ObterPorDoadorAsync(
                    ObterUsuarioId());

            return Ok(pets);
        }

        // =====================================
        // BUSCAR ANIMAL PELO ID
        // =====================================

        [HttpGet("{id:int}")]
        public async Task<IActionResult> ObterPorId(int id)
        {
            if (!await UsuarioAutorizadoAsync())
                return Forbid();

            var pet =
                await _petService.ObterPorIdAsync(id);

            if (pet == null)
                return NotFound(new
                {
                    mensagem = "Animal não encontrado."
                });

            var disponivel = PetDisponibilidade.ParaAdocao(
                pet.Adotado, pet.Status);

            if (!disponivel &&
                !User.IsInRole("mediador") &&
                pet.DoadorId != ObterUsuarioId())
            {
                return NotFound();
            }

            return Ok(pet);
        }

        // =====================================
        // FILTRAR POR ESPÉCIE
        // =====================================

        [AllowAnonymous]
        [HttpGet("especie/{especie}")]
        public async Task<IActionResult> ObterPorEspecie(
            string especie)
        {
            var pets =
                await _petService.ObterPorEspecieAsync(
                    especie);

            return Ok(pets);
        }

        // =====================================
        // CADASTRAR ANIMAL - DOADOR
        // =====================================

        [Authorize(Roles = "doador,mediador")]
        [HttpPost]
        public async Task<IActionResult> Cadastrar(
            [FromBody] CadastroPetDTO dto)
        {
            if (!await UsuarioAutorizadoAsync())
                return Forbid();

            int doadorId = ObterUsuarioId();

            if (User.IsInRole("mediador"))
            {
                doadorId = dto.ResponsavelId ?? 0;

                var responsavel =
                    await _usuarioRepository.ObterPorIdAsync(
                        doadorId);

                if (responsavel == null ||
                    !responsavel.Ativo ||
                    !string.Equals(
                        responsavel.Perfil,
                        "doador",
                        StringComparison.OrdinalIgnoreCase))
                {
                    return BadRequest(new
                    {
                        mensagem = "Selecione um doador ativo."
                    });
                }
            }
            else
            {
                dto.CodigoCatalogo = null;
                dto.Disponibilizar = null;
            }

            var publicar =
                User.IsInRole("mediador") &&
                dto.Disponibilizar == true &&
                !string.IsNullOrWhiteSpace(dto.CodigoCatalogo);

            try
            {
                var pet =
                    await _petService.CadastrarAsync(
                        dto, doadorId, publicar);

                return CreatedAtAction(
                    nameof(ObterPorId),
                    new { id = pet.Id },
                    pet);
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
        // ATUALIZAR ANIMAL - DOADOR
        // =====================================

        [Authorize(Roles = "doador")]
        [HttpPut("{id:int}")]
        public async Task<IActionResult> Atualizar(
            int id, [FromBody] CadastroPetDTO dto)
        {
            if (!await UsuarioAutorizadoAsync())
                return Forbid();

            try
            {
                var pet =
                    await _petService.AtualizarAsync(
                        id, dto, ObterUsuarioId());

                return Ok(pet);
            }
            catch (KeyNotFoundException ex)
            {
                return NotFound(new
                {
                    mensagem = ex.Message
                });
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
            int id, [FromBody] AvaliacaoPetDTO dto)
        {
            if (!await UsuarioAutorizadoAsync())
                return Forbid();

            try
            {
                var pet =
                    await _petService.AvaliarAsync(id, dto);

                return Ok(pet);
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
        // DISPONIBILIDADE - MEDIADOR
        // =====================================

        [Authorize(Roles = "mediador")]
        [HttpPatch("{id:int}/disponibilidade")]
        public async Task<IActionResult> AlterarDisponibilidade(
            int id, [FromBody] DisponibilidadePetDTO dto)
        {
            if (!await UsuarioAutorizadoAsync())
                return Forbid();

            try
            {
                var pet =
                    await _petService.AlterarDisponibilidadeAsync(
                        id, dto.Status);

                return Ok(pet);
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
        // EXCLUIR ANIMAL
        // =====================================

        [Authorize(Roles = "doador,mediador")]
        [HttpDelete("{id:int}")]
        public async Task<IActionResult> Excluir(int id)
        {
            if (!await UsuarioAutorizadoAsync())
                return Forbid();

            try
            {
                var pet =
                    await _petService.ObterPorIdAsync(id);

                if (pet == null)
                    return NotFound();

                var excluido =
                    await _petService.ExcluirAsync(
                        id,
                        ObterUsuarioId(),
                        User.IsInRole("mediador"));

                if (!excluido)
                {
                    return Conflict(new
                    {
                        mensagem =
                            "Não foi possível excluir o animal."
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
