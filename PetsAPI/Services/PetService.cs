
using PetsAPI.DTOs;
using PetsAPI.Models;
using PetsAPI.Repositories;

namespace PetsAPI.Services
{
    public class PetService : IPetService
    {
        private readonly IPetRepository _repository;
        private readonly IUsuarioRepository _usuarioRepository;

        public PetService(
            IPetRepository repository,
            IUsuarioRepository usuarioRepository)
        {
            _repository = repository;
            _usuarioRepository = usuarioRepository;
        }

        // =====================================
        // LISTAR TODOS OS ANIMAIS
        // PAINEL DO MEDIADOR
        // =====================================

        public async Task<List<PetDTO>> ObterTodosAsync()
        {
            var pets = await _repository.ObterTodosAsync();

            return pets.Select(ConverterDTO).ToList();
        }

        // BUSCAR ANIMAL PELO ID
        public async Task<PetDTO?> ObterPorIdAsync(int id)
        {
            var pet = await _repository.ObterPorIdAsync(id);

            return pet == null ? null : ConverterDTO(pet);
        }

        // =====================================
        // ANIMAIS DISPONÍVEIS
        // PAINEL DO ADOTANTE
        // =====================================

        public async Task<List<PetDTO>>
            ObterDisponiveisAsync()
        {
            var pets =
                await _repository.ObterDisponiveisAsync();

            return pets.Select(ConverterDTO).ToList();
        }

        // FILTRAR POR ESPÉCIE
        public async Task<List<PetDTO>>
            ObterPorEspecieAsync(string especie)
        {
            var pets =
                await _repository.ObterPorEspecieAsync(
                    especie.Trim().ToLowerInvariant());

            return pets.Select(ConverterDTO).ToList();
        }

        // =====================================
        // ANIMAIS CADASTRADOS PELO DOADOR
        // =====================================

        public async Task<List<PetDTO>>
            ObterPorDoadorAsync(int doadorId)
        {
            var pets =
                await _repository.ObterPorDoadorAsync(
                    doadorId);

            return pets.Select(ConverterDTO).ToList();
        }

        // =====================================
        // CADASTRAR ANIMAL
        // =====================================

        public async Task<PetDTO> CadastrarAsync(
            CadastroPetDTO dto, int doadorId)
        {
            var doador =
                await _usuarioRepository.ObterPorIdAsync(
                    doadorId);

            if (doador == null ||
                !doador.Ativo ||
                doador.Perfil != "doador")
            {
                throw new UnauthorizedAccessException(
                    "Doador não autorizado.");
            }

            var pet = new Pet
            {
                DoadorId = doadorId,
                Status = "pendente",
                Adotado = false,
                DataCadastro = DateTime.UtcNow
            };

            PreencherDados(pet, dto);

            await _repository.AdicionarAsync(pet);

            return ConverterDTO(pet);
        }

        // =====================================
        // ATUALIZAR ANIMAL
        // =====================================

        public async Task<PetDTO> AtualizarAsync(
            int id, CadastroPetDTO dto, int doadorId)
        {
            var pet = await _repository.ObterPorIdAsync(id);

            if (pet == null)
            {
                throw new KeyNotFoundException(
                    "Animal não encontrado.");
            }

            if (pet.DoadorId != doadorId)
            {
                throw new UnauthorizedAccessException(
                    "Você não pode editar este animal.");
            }

            if (pet.Adotado)
            {
                throw new InvalidOperationException(
                    "Este animal já foi adotado.");
            }

            PreencherDados(pet, dto);

            // Enviar novamente para avaliação
            pet.Status = "pendente";

            await _repository.AtualizarAsync(pet);

            return ConverterDTO(pet);
        }

        // =====================================
        // APROVAR OU REJEITAR ANIMAL
        // PAINEL DO MEDIADOR
        // =====================================

        public async Task<PetDTO> AvaliarAsync(
            int id, AvaliacaoPetDTO dto)
        {
            var pet = await _repository.ObterPorIdAsync(id);

            if (pet == null)
            {
                throw new KeyNotFoundException(
                    "Animal não encontrado.");
            }

            if (pet.Adotado || pet.Status != "pendente")
            {
                throw new InvalidOperationException(
                    "Este animal não está pendente de avaliação.");
            }

            if (dto.Status != "aprovado" &&
                dto.Status != "rejeitado")
            {
                throw new InvalidOperationException(
                    "Status inválido.");
            }

            pet.Status = dto.Status;

            await _repository.AtualizarAsync(pet);

            return ConverterDTO(pet);
        }

        // =====================================
        // EXCLUIR ANIMAL
        // =====================================

        public async Task<bool> ExcluirAsync(
            int id, int usuarioId, bool isMediador)
        {
            var pet = await _repository.ObterPorIdAsync(id);

            if (pet == null)
                return false;

            if (!isMediador && pet.DoadorId != usuarioId)
            {
                throw new UnauthorizedAccessException(
                    "Você não pode excluir este animal.");
            }

            return await _repository.ExcluirAsync(id);
        }

        // =====================================
        // PREENCHER OS DADOS DO ANIMAL
        // =====================================

        private static void PreencherDados(
            Pet pet, CadastroPetDTO dto)
        {
            if (string.IsNullOrWhiteSpace(dto.Nome) ||
                string.IsNullOrWhiteSpace(dto.Especie))
            {
                throw new InvalidOperationException(
                    "Informe o nome e a espécie do animal.");
            }

            pet.Nome = dto.Nome.Trim();
            pet.Especie = dto.Especie.Trim().ToLowerInvariant();
            pet.Raca = dto.Raca;
            pet.IdadeMeses = dto.IdadeMeses;
            pet.Porte = dto.Porte;
            pet.Energia = dto.Energia;
            pet.Personalidade = dto.Personalidade;
            pet.Descricao = dto.Descricao;
            pet.BeneficioEmocional = dto.BeneficioEmocional;
            pet.CaracteristicasPositivas =
                dto.CaracteristicasPositivas;
            pet.Historia = dto.Historia;
            pet.CasaIdeal = dto.CasaIdeal;
            pet.Saude = dto.Saude;
            pet.Cuidados = dto.Cuidados;
            pet.Vacinado = dto.Vacinado;
            pet.Vermifugado = dto.Vermifugado;
            pet.Castrado = dto.Castrado;
            pet.NecessidadesEspeciais =
                dto.NecessidadesEspeciais;
            pet.FotoUrl = dto.FotoUrl;
            pet.Localizacao = dto.Localizacao;
        }

        // =====================================
        // CONVERTER MODEL PARA DTO
        // =====================================

        internal static PetDTO ConverterDTO(Pet pet)
        {
            return new PetDTO
            {
                Id = pet.Id,
                Nome = pet.Nome,
                Especie = pet.Especie,
                Raca = pet.Raca,
                IdadeMeses = pet.IdadeMeses,
                Porte = pet.Porte,
                Energia = pet.Energia,
                Personalidade = pet.Personalidade,
                Descricao = pet.Descricao,
                BeneficioEmocional = pet.BeneficioEmocional,
                CaracteristicasPositivas =
                    pet.CaracteristicasPositivas,
                Historia = pet.Historia,
                CasaIdeal = pet.CasaIdeal,
                Saude = pet.Saude,
                Cuidados = pet.Cuidados,
                Vacinado = pet.Vacinado,
                Vermifugado = pet.Vermifugado,
                Castrado = pet.Castrado,
                NecessidadesEspeciais =
                    pet.NecessidadesEspeciais,
                FotoUrl = pet.FotoUrl,
                Localizacao = pet.Localizacao,
                Status = pet.Status,
                Adotado = pet.Adotado,
                DataCadastro = pet.DataCadastro,
                DoadorId = pet.DoadorId,
                NomeDoador = pet.Doador?.Nome
            };
        }
    }
}
