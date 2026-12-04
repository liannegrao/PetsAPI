
using PetsAPI.DTOs;

namespace PetsAPI.Services
{
    public interface IAdocaoService
    {
        Task<List<AdocaoDTO>> ObterTodosAsync();

        Task<List<AdocaoDTO>> ObterPendentesAsync();

        Task<List<AdocaoDTO>> ObterPorAdotanteAsync(
            int adotanteId);

        Task<List<AdocaoDTO>> ObterPorDoadorAsync(
            int doadorId);

        Task<AdocaoDTO> SolicitarAsync(
            CriarAdocaoDTO dto, int adotanteId);

        Task<AdocaoDTO> AvaliarAsync(
            int id, AvaliarAdocaoDTO dto, int mediadorId);
    }
}
