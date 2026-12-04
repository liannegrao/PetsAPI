using PetsAPI.DTOs;

namespace PetsAPI.Services
{
    public interface IAuthService
    {
        Task<LoginRespostaDTO> CadastrarAsync(
            CadastroDTO dto);

        Task<LoginRespostaDTO> LoginAsync(
            LoginDTO dto);
    }
}
