
using PetsAPI.Models;

namespace PetsAPI.Repositories
{
    public interface IPetRepository
    {
        Task<List<Pet>> ObterTodosAsync();

        Task<Pet?> ObterPorIdAsync(int id);

        Task<List<Pet>> ObterDisponiveisAsync();

        Task<List<Pet>> ObterPorEspecieAsync(string especie);

        Task<List<Pet>> ObterPorDoadorAsync(int doadorId);

        Task<Pet?> ObterPorCodigoCatalogoAsync(string codigo);

        Task<List<Pet>> ObterVinculosCatalogoAsync();

        Task<Pet> AdicionarAsync(Pet pet);

        Task AtualizarAsync(Pet pet);

        Task<bool> ExcluirAsync(
            int id,
            bool removerSolicitacoes = false);
    }
}
