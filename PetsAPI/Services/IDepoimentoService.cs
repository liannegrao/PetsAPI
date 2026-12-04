
using PetsAPI.DTOs;

namespace PetsAPI.Services
{
    public interface IDepoimentoService
    {
        Task<List<DepoimentoDTO>> ObterTodosAsync();

        Task<List<DepoimentoDTO>> ObterAprovadosAsync();

        Task<List<DepoimentoDTO>> ObterPendentesAsync();

        Task<List<DepoimentoDTO>> ObterPorUsuarioAsync(
            int usuarioId);

        Task<DepoimentoDTO> CadastrarAsync(
            CriarDepoimentoDTO dto, int usuarioId);

        Task<DepoimentoDTO> AvaliarAsync(
            int id,
            AvaliarDepoimentoDTO dto,
            int mediadorId);

        Task<bool> ExcluirAsync(
            int id, int usuarioId);
    }
}
