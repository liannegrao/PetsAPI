
using PetsAPI.DTOs;
using PetsAPI.Models;
using PetsAPI.Repositories;

namespace PetsAPI.Services
{
    public class DepoimentoService : IDepoimentoService
    {
        private readonly IDepoimentoRepository _repository;
        private readonly IUsuarioRepository _usuarioRepository;

        public DepoimentoService(
            IDepoimentoRepository repository,
            IUsuarioRepository usuarioRepository)
        {
            _repository = repository;
            _usuarioRepository = usuarioRepository;
        }

        // =====================================
        // LISTAR TODOS - MEDIADOR
        // =====================================

        public async Task<List<DepoimentoDTO>>
            ObterTodosAsync()
        {
            var depoimentos =
                await _repository.ObterTodosAsync();

            return depoimentos
                .Select(d => ConverterDTO(d))
                .ToList();
        }

        // =====================================
        // DEPOIMENTOS PUBLICADOS NO SITE
        // =====================================

        public async Task<List<DepoimentoDTO>>
            ObterAprovadosAsync()
        {
            var depoimentos =
                await _repository.ObterAprovadosAsync();

            return depoimentos
                .Select(d => ConverterDTO(d))
                .ToList();
        }

        // =====================================
        // DEPOIMENTOS PENDENTES
        // =====================================

        public async Task<List<DepoimentoDTO>>
            ObterPendentesAsync()
        {
            var depoimentos =
                await _repository.ObterPendentesAsync();

            return depoimentos
                .Select(d => ConverterDTO(d))
                .ToList();
        }

        // =====================================
        // DEPOIMENTOS DO USUÁRIO
        // =====================================

        public async Task<List<DepoimentoDTO>>
            ObterPorUsuarioAsync(int usuarioId)
        {
            var usuario =
                await ObterUsuarioAtivoAsync(usuarioId);

            var depoimentos =
                await _repository.ObterPorUsuarioAsync(
                    usuarioId);

            return depoimentos
                .Select(d => ConverterDTO(d, usuario.Nome))
                .ToList();
        }

        // =====================================
        // CADASTRAR DEPOIMENTO
        // =====================================

        public async Task<DepoimentoDTO> CadastrarAsync(
            CriarDepoimentoDTO dto, int usuarioId)
        {
            var usuario =
                await ObterUsuarioAtivoAsync(usuarioId);

            if (string.IsNullOrWhiteSpace(dto.Comentario))
            {
                throw new InvalidOperationException(
                    "Informe seu comentário.");
            }

            if (dto.Avaliacao.HasValue &&
                (dto.Avaliacao.Value < 1 ||
                 dto.Avaliacao.Value > 5))
            {
                throw new InvalidOperationException(
                    "A avaliação deve ser de 1 a 5.");
            }

            var depoimento = new Depoimento
            {
                UsuarioId = usuarioId,
                Usuario = usuario,
                Comentario = dto.Comentario.Trim(),
                Avaliacao = dto.Avaliacao,
                Status = "pendente",
                DataCadastro = DateTime.UtcNow
            };

            await _repository.AdicionarAsync(depoimento);

            return ConverterDTO(depoimento);
        }

        // =====================================
        // APROVAR OU REJEITAR - MEDIADOR
        // =====================================

        public async Task<DepoimentoDTO> AvaliarAsync(
            int id,
            AvaliarDepoimentoDTO dto,
            int mediadorId)
        {
            var mediador =
                await ObterUsuarioAtivoAsync(mediadorId);

            if (mediador.Perfil != "mediador")
            {
                throw new UnauthorizedAccessException(
                    "Mediador não autorizado.");
            }

            var depoimento =
                await _repository.ObterPorIdAsync(id);

            if (depoimento == null)
            {
                throw new KeyNotFoundException(
                    "Depoimento não encontrado.");
            }

            if (depoimento.Status != "pendente")
            {
                throw new InvalidOperationException(
                    "Este depoimento já foi avaliado.");
            }

            if (dto.Status != "aprovado" &&
                dto.Status != "rejeitado")
            {
                throw new InvalidOperationException(
                    "Status inválido.");
            }

            depoimento.Status = dto.Status;
            depoimento.MediadorId = mediadorId;
            depoimento.DataAvaliacao = DateTime.UtcNow;

            await _repository.AtualizarAsync(depoimento);

            return ConverterDTO(depoimento);
        }

        // =====================================
        // EXCLUIR DEPOIMENTO
        // =====================================

        public async Task<bool> ExcluirAsync(
            int id, int usuarioId)
        {
            var usuario =
                await ObterUsuarioAtivoAsync(usuarioId);

            var depoimento =
                await _repository.ObterPorIdAsync(id);

            if (depoimento == null)
                return false;

            if (usuario.Perfil != "mediador" &&
                depoimento.UsuarioId != usuarioId)
            {
                throw new UnauthorizedAccessException(
                    "Você não pode excluir este depoimento.");
            }

            return await _repository.ExcluirAsync(id);
        }

        // =====================================
        // VERIFICAR USUÁRIO
        // =====================================

        private async Task<Usuario>
            ObterUsuarioAtivoAsync(int usuarioId)
        {
            var usuario =
                await _usuarioRepository.ObterPorIdAsync(
                    usuarioId);

            if (usuario == null || !usuario.Ativo)
            {
                throw new UnauthorizedAccessException(
                    "Usuário não autorizado.");
            }

            return usuario;
        }

        // =====================================
        // CONVERTER MODEL PARA DTO
        // =====================================

        private static DepoimentoDTO ConverterDTO(
            Depoimento depoimento,
            string? nomeUsuario = null)
        {
            return new DepoimentoDTO
            {
                Id = depoimento.Id,

                NomeUsuario = nomeUsuario
                    ?? depoimento.Usuario?.Nome
                    ?? "Usuário",

                Comentario = depoimento.Comentario,
                Avaliacao = depoimento.Avaliacao,
                DataCadastro = depoimento.DataCadastro,
                Status = depoimento.Status
            };
        }
    }
}
