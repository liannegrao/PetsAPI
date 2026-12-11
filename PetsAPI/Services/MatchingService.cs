
using PetsAPI.DTOs;
using PetsAPI.Repositories;

namespace PetsAPI.Services
{
    public class MatchingService : IMatchingService
    {
        private readonly IPetRepository _repository;

        public MatchingService(IPetRepository repository)
        {
            _repository = repository;
        }

        // =====================================
        // BUSCAR ANIMAIS COMPATÍVEIS
        // =====================================

        public async Task<List<PetDTO>>
            BuscarCompativeisAsync(string? energia)
        {
            // Buscar somente animais disponíveis
            var pets =
                await _repository.ObterDisponiveisAsync();

            // Se nenhuma energia foi selecionada,
            // retornar os animais disponíveis
            if (string.IsNullOrWhiteSpace(energia))
            {
                return pets
                    .Select(PetService.ConverterDTO)
                    .ToList();
            }

            var energiaDesejada =
                NormalizarEnergia(energia);

            if (energiaDesejada == "nao-informado")
            {
                throw new InvalidOperationException(
                    "Nível de energia inválido.");
            }

            // Buscar animais com energia compatível
            var compativeis = pets
                .Where(p =>
                    NormalizarEnergia(p.Energia)
                    == energiaDesejada)
                .OrderByDescending(p => p.DataCadastro)
                .Select(PetService.ConverterDTO)
                .ToList();

            return compativeis;
        }

        // =====================================
        // PADRONIZAR NÍVEIS DE ENERGIA
        // =====================================

        private static string NormalizarEnergia(
            string? energia)
        {
            return energia?.Trim().ToLowerInvariant()
                switch
            {
                "baixo" => "baixo",
                "baixa" => "baixo",
                "calmo" => "baixo",
                "calmo-caseiro" => "baixo",

                "medio" => "medio",
                "médio" => "medio",
                "moderado" => "medio",

                "alto" => "alto",
                "alta" => "alto",
                "ativo" => "alto",
                "hiperativo" => "alto",
                "ativo-aventurado" => "alto",

                _ => "nao-informado"
            };
        }
    }
}
