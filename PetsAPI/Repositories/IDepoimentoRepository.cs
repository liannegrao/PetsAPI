
using PetsAPI.Models;

namespace PetsAPI.Repositories
{
    public interface IDepoimentoRepository
    {
        Task<List<Depoimento>> ObterTodosAsync();

        Task<Depoimento?> ObterPorIdAsync(int id);

        Task<List<Depoimento>> ObterAprovadosAsync();

        Task<List<Depoimento>> ObterPendentesAsync();

        Task<List<Depoimento>> ObterPorUsuarioAsync(
            int usuarioId);

        Task<Depoimento> AdicionarAsync(
            Depoimento depoimento);

        Task AtualizarAsync(Depoimento depoimento);

        Task<bool> ExcluirAsync(int id);
    }
}
