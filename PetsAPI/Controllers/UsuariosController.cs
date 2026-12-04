
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PetsAPI.DTOs;
using PetsAPI.Models;
using PetsAPI.Repositories;

namespace PetsAPI.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    [Authorize]
    public class UsuariosController : ControllerBase
    {
        private readonly IUsuarioRepository _repository;

        public UsuariosController(
            IUsuarioRepository repository)
        {
            _repository = repository;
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

        private async Task<Usuario?> ObterUsuarioAtual()
        {
            var usuario =
                await _repository.ObterPorIdAsync(
                    ObterUsuarioId());

            if (usuario == null ||
                !usuario.Ativo ||
                !User.IsInRole(
                    usuario.Perfil.ToLowerInvariant()))
            {
                return null;
            }

            return usuario;
        }

        // =====================================
        // LISTAR USUÁRIOS - MEDIADOR
        // =====================================

        [Authorize(Roles = "mediador")]
        [HttpGet]
        public async Task<IActionResult> ObterTodos()
        {
            if (await ObterUsuarioAtual() == null)
                return Forbid();

            var usuarios =
                await _repository.ObterTodosAsync();

            return Ok(
                usuarios.Select(ConverterDTO).ToList());
        }

        // =====================================
        // BUSCAR USUÁRIO PELO ID - MEDIADOR
        // =====================================

        [Authorize(Roles = "mediador")]
        [HttpGet("{id:int}")]
        public async Task<IActionResult> ObterPorId(int id)
        {
            if (await ObterUsuarioAtual() == null)
                return Forbid();

            var usuario =
                await _repository.ObterPorIdAsync(id);

            if (usuario == null)
                return NotFound();

            return Ok(ConverterDTO(usuario));
        }

        // =====================================
        // CONSULTAR PRÓPRIO PERFIL
        // =====================================

        [HttpGet("me")]
        public async Task<IActionResult> MeuPerfil()
        {
            var usuario = await ObterUsuarioAtual();

            if (usuario == null)
                return Forbid();

            return Ok(ConverterDTO(usuario));
        }

        // =====================================
        // ATUALIZAR PRÓPRIO PERFIL
        // =====================================

        [HttpPut("me")]
        public async Task<IActionResult> AtualizarPerfil(
            [FromBody] AtualizarUsuarioDTO dto)
        {
            var usuario = await ObterUsuarioAtual();

            if (usuario == null)
                return Forbid();

            if (dto.Nome.Trim().Length < 2)
            {
                return BadRequest(new
                {
                    mensagem = "Informe um nome válido."
                });
            }

            var email =
                dto.Email.Trim().ToLowerInvariant();

            var outroUsuario =
                await _repository.ObterPorEmailAsync(email);

            if (outroUsuario != null &&
                outroUsuario.Id != usuario.Id)
            {
                return Conflict(new
                {
                    mensagem = "Este email já está cadastrado."
                });
            }

            usuario.Nome = dto.Nome.Trim();
            usuario.Email = email;
            usuario.Telefone = dto.Telefone?.Trim();

            try
            {
                await _repository.AtualizarAsync(usuario);
            }
            catch (DbUpdateException ex) when (
                ex.InnerException is
                MySqlConnector.MySqlException
                { Number: 1062 })
            {
                return Conflict(new
                {
                    mensagem = "Este email já está cadastrado."
                });
            }

            return Ok(ConverterDTO(usuario));
        }

        // =====================================
        // DESATIVAR USUÁRIO - MEDIADOR
        // =====================================

        [Authorize(Roles = "mediador")]
        [HttpDelete("{id:int}")]
        public async Task<IActionResult> Desativar(int id)
        {
            var mediador = await ObterUsuarioAtual();

            if (mediador == null)
                return Forbid();

            var usuario =
                await _repository.ObterPorIdAsync(id);

            if (usuario == null)
                return NotFound();

            if (usuario.Id == mediador.Id ||
                usuario.Perfil.ToLowerInvariant()
                    == "mediador")
            {
                return BadRequest(new
                {
                    mensagem =
                        "Não é permitido desativar mediadores."
                });
            }

            await _repository.DesativarAsync(id);

            return Ok(new
            {
                mensagem =
                    "Usuário desativado com sucesso."
            });
        }

        // =====================================
        // CONVERTER MODEL PARA DTO
        // =====================================

        private static UsuarioDTO ConverterDTO(
            Usuario usuario)
        {
            return new UsuarioDTO
            {
                Id = usuario.Id,
                Nome = usuario.Nome,
                Email = usuario.Email,
                Perfil = usuario.Perfil.ToLowerInvariant(),
                Telefone = usuario.Telefone,
                FotoUrl = usuario.FotoUrl,
                DataCadastro = usuario.DataCadastro,
                Ativo = usuario.Ativo
            };
        }
    }
}
