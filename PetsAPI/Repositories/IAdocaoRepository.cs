
using PetsAPI.Models;

namespace PetsAPI.Repositories
{
    public interface IAdocaoRepository
    {
        Task<List<SolicitacaoAdocao>> ObterTodosAsync();

        Task<SolicitacaoAdocao?> ObterPorIdAsync(int id);

        Task<List<SolicitacaoAdocao>> ObterPorAdotanteAsync(
            int adotanteId);

        Task<List<SolicitacaoAdocao>> ObterPorPetAsync(
            int petId);

        Task<List<SolicitacaoAdocao>> ObterPendentesAsync();

        Task<bool> ExisteSolicitacaoPendenteAsync(
            int petId, int adotanteId);

        Task<SolicitacaoAdocao> AdicionarAsync(
            SolicitacaoAdocao solicitacao);

        Task AtualizarAsync(
            SolicitacaoAdocao solicitacao);
    }
}
