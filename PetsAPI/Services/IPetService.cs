
using PetsAPI.DTOs;

namespace PetsAPI.Services
{
    public interface IPetService
    {
        Task<List<PetDTO>> ObterTodosAsync();

        Task<PetDTO?> ObterPorIdAsync(int id);

        Task<List<PetDTO>> ObterDisponiveisAsync();

        Task<List<PetDTO>> ObterPorEspecieAsync(
            string especie);

        Task<List<PetDTO>> ObterPorDoadorAsync(
            int doadorId);

        Task<PetDTO> CadastrarAsync(
            CadastroPetDTO dto, int doadorId);

        Task<PetDTO> AtualizarAsync(
            int id, CadastroPetDTO dto, int doadorId);

        Task<PetDTO> AvaliarAsync(
            int id, AvaliacaoPetDTO dto);

        Task<bool> ExcluirAsync(
            int id, int usuarioId, bool isMediador);
    }
}
