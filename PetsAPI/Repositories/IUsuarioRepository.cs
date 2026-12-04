
using PetsAPI.Models;

namespace PetsAPI.Repositories
{
    public interface IUsuarioRepository
    {
        Task<List<Usuario>> ObterTodosAsync();

        Task<Usuario?> ObterPorIdAsync(int id);

        Task<Usuario?> ObterPorEmailAsync(string email);

        Task<bool> EmailExisteAsync(string email);

        Task<Usuario> AdicionarAsync(Usuario usuario);

        Task AtualizarAsync(Usuario usuario);

        Task<bool> DesativarAsync(int id);
    }
}
