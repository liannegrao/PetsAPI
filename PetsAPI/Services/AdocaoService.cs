using System.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using PetsAPI.Data;
using PetsAPI.DTOs;
using PetsAPI.Models;
using PetsAPI.Repositories;

namespace PetsAPI.Services
{
    public class AdocaoService : IAdocaoService
    {
        private readonly AppDbContext _context;
        private readonly IAdocaoRepository _repository;

        public AdocaoService(
            AppDbContext context,
            IAdocaoRepository repository)
        {
            _context = context;
            _repository = repository;
        }

        // =====================================
        // CONSULTA COM RELACIONAMENTOS
        // =====================================

        private IQueryable<SolicitacaoAdocao> Consultar()
        {
            return _context.SolicitacoesAdocao
                .Include(s => s.Pet)
                .Include(s => s.Adotante)
                .Include(s => s.Mediador);
        }

        // =====================================
        // TODAS AS SOLICITAÇÕES - MEDIADOR
        // =====================================

        public async Task<List<AdocaoDTO>>
            ObterTodosAsync()
        {
            var solicitacoes = await Consultar()
                .OrderByDescending(s => s.DataSolicitacao)
                .ToListAsync();

            return solicitacoes
                .Select(s => ConverterDTO(s, true))
                .ToList();
        }

        // SOLICITAÇÕES PENDENTES
        public async Task<List<AdocaoDTO>>
            ObterPendentesAsync()
        {
            var solicitacoes = await Consultar()
                .Where(s => s.Status == "pendente")
                .OrderBy(s => s.DataSolicitacao)
                .ToListAsync();

            return solicitacoes
                .Select(s => ConverterDTO(s, true))
                .ToList();
        }

        // =====================================
        // HISTÓRICO DO ADOTANTE
        // =====================================

        public async Task<List<AdocaoDTO>>
            ObterPorAdotanteAsync(int adotanteId)
        {
            var solicitacoes = await Consultar()
                .Where(s => s.AdotanteId == adotanteId)
                .OrderByDescending(s => s.DataSolicitacao)
                .ToListAsync();

            return solicitacoes
                .Select(s => ConverterDTO(s, true))
                .ToList();
        }

        // =====================================
        // SOLICITAÇÕES DOS ANIMAIS DO DOADOR
        // =====================================

        public async Task<List<AdocaoDTO>>
            ObterPorDoadorAsync(int doadorId)
        {
            var solicitacoes = await Consultar()
                .Where(s => s.Pet.DoadorId == doadorId)
                .OrderByDescending(s => s.DataSolicitacao)
                .ToListAsync();

            return solicitacoes
                .Select(s => ConverterDTO(s, false))
                .ToList();
        }

        // =====================================
        // CRIAR SOLICITAÇÃO DE ADOÇÃO
        // =====================================

        public async Task<AdocaoDTO> SolicitarAsync(
            CriarAdocaoDTO dto, int adotanteId)
        {
            await using var transacao =
                await _context.Database
                    .BeginTransactionAsync(
                        IsolationLevel.Serializable);

            var adotante = await _context.Usuarios
                .FindAsync(adotanteId);

            if (adotante == null ||
                !adotante.Ativo ||
                adotante.Perfil != "adotante")
            {
                throw new UnauthorizedAccessException(
                    "Adotante não autorizado.");
            }

            await BloquearAnimalAsync(dto.PetId);

            var pet = await _context.Pets
                .FindAsync(dto.PetId);

            if (pet == null)
            {
                throw new KeyNotFoundException(
                    "Animal não encontrado.");
            }

            await _context.Entry(pet).ReloadAsync();

            if (!PetDisponibilidade.ParaAdocao(
                    pet.Adotado, pet.Status))
            {
                throw new InvalidOperationException(
                    "Animal indisponível para adoção.");
            }

            var existe = await _repository
                .ExisteSolicitacaoPendenteAsync(
                    dto.PetId, adotanteId);

            if (existe)
            {
                throw new InvalidOperationException(
                    "Você já possui uma solicitação pendente.");
            }

            var solicitacao = new SolicitacaoAdocao
            {
                PetId = pet.Id,
                Pet = pet,
                AdotanteId = adotanteId,
                Adotante = adotante,
                Motivacao = dto.Motivacao,
                Status = "pendente",
                DataSolicitacao = DateTime.UtcNow
            };

            await _repository.AdicionarAsync(solicitacao);

            await transacao.CommitAsync();

            return ConverterDTO(solicitacao, true);
        }

        // =====================================
        // APROVAR OU REJEITAR ADOÇÃO
        // =====================================

        public async Task<AdocaoDTO> AvaliarAsync(
            int id,
            AvaliarAdocaoDTO dto,
            int mediadorId)
        {
            await using var transacao =
                await _context.Database
                    .BeginTransactionAsync(
                        IsolationLevel.Serializable);

            var mediador = await _context.Usuarios
                .FindAsync(mediadorId);

            if (mediador == null ||
                !mediador.Ativo ||
                mediador.Perfil != "mediador")
            {
                throw new UnauthorizedAccessException(
                    "Mediador não autorizado.");
            }

            var solicitacao =
                await _repository.ObterPorIdAsync(id);

            if (solicitacao == null)
            {
                throw new KeyNotFoundException(
                    "Solicitação não encontrada.");
            }

            await BloquearAnimalAsync(solicitacao.PetId);
            await _context.Entry(solicitacao).ReloadAsync();

            if (solicitacao.Pet == null)
            {
                throw new KeyNotFoundException(
                    "Animal não encontrado.");
            }

            await _context.Entry(solicitacao.Pet).ReloadAsync();

            if (solicitacao.Status != "pendente")
            {
                throw new InvalidOperationException(
                    "Esta solicitação já foi avaliada.");
            }

            if (dto.Status != "aprovada" &&
                dto.Status != "rejeitada")
            {
                throw new InvalidOperationException(
                    "Status inválido.");
            }

            if (dto.Status == "aprovada")
            {
                if (!PetDisponibilidade.ParaAdocao(
                        solicitacao.Pet.Adotado,
                        solicitacao.Pet.Status))
                {
                    throw new InvalidOperationException(
                        "Este animal não está disponível.");
                }

                // Atualizar a situação do animal
                solicitacao.Pet.Adotado = true;
                solicitacao.Pet.Status = "adotado";

                // Rejeitar outras solicitações pendentes
                var outrasSolicitacoes =
                    await _context.SolicitacoesAdocao
                        .Where(s =>
                            s.PetId == solicitacao.PetId &&
                            s.Id != id &&
                            s.Status == "pendente")
                        .ToListAsync();

                foreach (var outra in outrasSolicitacoes)
                {
                    outra.Status = "rejeitada";
                    outra.MediadorId = mediadorId;
                    outra.DataAvaliacao = DateTime.UtcNow;
                    outra.Observacao =
                        "O animal foi adotado.";
                }
            }

            solicitacao.Status = dto.Status;
            solicitacao.MediadorId = mediadorId;
            solicitacao.Mediador = mediador;
            solicitacao.DataAvaliacao = DateTime.UtcNow;
            solicitacao.Observacao = dto.Observacao;

            // Salvar todas as alterações juntas
            await _context.SaveChangesAsync();

            await transacao.CommitAsync();

            return ConverterDTO(solicitacao, true);
        }

        // =====================================
        // TRAVA O ANIMAL ATÉ O FIM DA TRANSAÇÃO
        // =====================================

        private async Task BloquearAnimalAsync(int petId)
        {
            var conexao = _context.Database.GetDbConnection();

            if (conexao.State != ConnectionState.Open)
            {
                await conexao.OpenAsync();
            }

            await using var comando = conexao.CreateCommand();
            comando.Transaction =
                _context.Database.CurrentTransaction?
                    .GetDbTransaction();
            comando.CommandText =
                "SELECT Id FROM Pets WHERE Id = @id FOR UPDATE";

            var parametro = comando.CreateParameter();
            parametro.ParameterName = "@id";
            parametro.Value = petId;
            comando.Parameters.Add(parametro);

            await using var leitor =
                await comando.ExecuteReaderAsync();

            if (!await leitor.ReadAsync())
            {
                throw new KeyNotFoundException(
                    "Animal não encontrado.");
            }
        }

        // =====================================
        // CONVERTER MODEL PARA DTO
        // =====================================

        private static AdocaoDTO ConverterDTO(
            SolicitacaoAdocao s,
            bool exibirDadosPrivados)
        {
            return new AdocaoDTO
            {
                Id = s.Id,
                PetId = s.PetId,
                NomePet = s.Pet.Nome,
                RacaPet = s.Pet.Raca,
                FotoPet = FotoUrlPublica.Resolver(s.Pet.FotoUrl),

                AdotanteId = s.AdotanteId,
                NomeAdotante = s.Adotante?.Nome,

                EmailAdotante = exibirDadosPrivados
                    ? s.Adotante?.Email : null,

                TelefoneAdotante = exibirDadosPrivados
                    ? s.Adotante?.Telefone : null,

                DoadorId = s.Pet.DoadorId,

                Motivacao = exibirDadosPrivados
                    ? s.Motivacao : null,

                Status = s.Status,
                DataSolicitacao = s.DataSolicitacao,

                MediadorId = s.MediadorId,
                NomeMediador = s.Mediador?.Nome,
                DataAvaliacao = s.DataAvaliacao,

                Observacao = exibirDadosPrivados
                    ? s.Observacao : null,

                Pet = PetService.ConverterDTO(s.Pet)
            };
        }
    }
}
