
using PetsAPI.DTOs;

namespace PetsAPI.Services
{
    public interface IMatchingService
    {
        Task<List<PetDTO>> BuscarCompativeisAsync(
            string? energia);
    }
}
