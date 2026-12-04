
using Microsoft.EntityFrameworkCore;
using PetsAPI.Data;
using PetsAPI.Models;

namespace PetsAPI.Repositories
{
    public class AdocaoRepository : IAdocaoRepository
    {
        private readonly AppDbContext _context;

        public AdocaoRepository(AppDbContext context)
        {
            _context = context;
        }

        // Buscar todas as solicitações
        public async Task<List<SolicitacaoAdocao>>
            ObterTodosAsync()
        {
            return await _context.SolicitacoesAdocao
                .Include(s => s.Pet)
                .Include(s => s.Adotante)
                .Include(s => s.Mediador)
                .OrderByDescending(s => s.DataSolicitacao)
                .ToListAsync();
        }

        // Buscar solicitação pelo ID
        public async Task<SolicitacaoAdocao?>
            ObterPorIdAsync(int id)
        {
            return await _context.SolicitacoesAdocao
                .Include(s => s.Pet)
                .Include(s => s.Adotante)
                .Include(s => s.Mediador)
                .FirstOrDefaultAsync(s => s.Id == id);
        }

        // Buscar solicitações de um adotante
        public async Task<List<SolicitacaoAdocao>>
            ObterPorAdotanteAsync(int adotanteId)
        {
            return await _context.SolicitacoesAdocao
                .Include(s => s.Pet)
                .Where(s => s.AdotanteId == adotanteId)
                .OrderByDescending(s => s.DataSolicitacao)
                .ToListAsync();
        }

        // Buscar solicitações de um animal
        public async Task<List<SolicitacaoAdocao>>
            ObterPorPetAsync(int petId)
        {
            return await _context.SolicitacoesAdocao
                .Include(s => s.Adotante)
                .Where(s => s.PetId == petId)
                .ToListAsync();
        }

        // Buscar solicitações pendentes
        public async Task<List<SolicitacaoAdocao>>
            ObterPendentesAsync()
        {
            return await _context.SolicitacoesAdocao
                .Include(s => s.Pet)
                .Include(s => s.Adotante)
                .Where(s => s.Status == "pendente")
                .OrderBy(s => s.DataSolicitacao)
                .ToListAsync();
        }

        // Verificar solicitação pendente duplicada
        public async Task<bool>
            ExisteSolicitacaoPendenteAsync(
                int petId, int adotanteId)
        {
            return await _context.SolicitacoesAdocao
                .AnyAsync(s =>
                    s.PetId == petId &&
                    s.AdotanteId == adotanteId &&
                    s.Status == "pendente");
        }

        // Registrar nova solicitação
        public async Task<SolicitacaoAdocao>
            AdicionarAsync(SolicitacaoAdocao solicitacao)
        {
            _context.SolicitacoesAdocao.Add(solicitacao);

            await _context.SaveChangesAsync();

            return solicitacao;
        }

        // Atualizar solicitação
        public async Task AtualizarAsync(
            SolicitacaoAdocao solicitacao)
        {
            _context.SolicitacoesAdocao.Update(solicitacao);

            await _context.SaveChangesAsync();
        }
    }
}
