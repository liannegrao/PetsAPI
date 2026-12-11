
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

            var statusAtual = pet.Status;
            var adotadoAtual = pet.Adotado;
            var fotoAtual = pet.FotoUrl;
            var antes = CapturarDados(pet);

            PreencherDados(pet, dto);

            var somenteFoto = MesmosDadosExcetoFoto(antes, pet);

            if (adotadoAtual && !somenteFoto)
            {
                RestaurarDados(
                    pet, antes, statusAtual, true, fotoAtual);

                throw new InvalidOperationException(
                    "Este animal já foi adotado.");
            }

            // Qualquer outro dado volta para avaliação.
            // Troca isolada da foto mantém status e adoção.
            pet.Adotado = adotadoAtual;
            pet.Status = somenteFoto
                ? statusAtual
                : "pendente";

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

        private readonly record struct DadosEditaveis(
            string Nome,
            string Especie,
            string Raca,
            int? IdadeMeses,
            string Porte,
            string Energia,
            string Personalidade,
            string Descricao,
            string? BeneficioEmocional,
            string? CaracteristicasPositivas,
            string? Historia,
            string? CasaIdeal,
            string? Saude,
            string? Cuidados,
            bool? Vacinado,
            bool? Vermifugado,
            bool? Castrado,
            string? NecessidadesEspeciais,
            string? Localizacao);

        private static DadosEditaveis CapturarDados(Pet pet)
        {
            return new DadosEditaveis(
                pet.Nome,
                pet.Especie,
                pet.Raca,
                pet.IdadeMeses,
                pet.Porte,
                pet.Energia,
                pet.Personalidade,
                pet.Descricao,
                pet.BeneficioEmocional,
                pet.CaracteristicasPositivas,
                pet.Historia,
                pet.CasaIdeal,
                pet.Saude,
                pet.Cuidados,
                pet.Vacinado,
                pet.Vermifugado,
                pet.Castrado,
                pet.NecessidadesEspeciais,
                pet.Localizacao);
        }

        private static void RestaurarDados(
            Pet pet,
            DadosEditaveis antes,
            string status,
            bool adotado,
            string? fotoUrl)
        {
            pet.Nome = antes.Nome;
            pet.Especie = antes.Especie;
            pet.Raca = antes.Raca;
            pet.IdadeMeses = antes.IdadeMeses;
            pet.Porte = antes.Porte;
            pet.Energia = antes.Energia;
            pet.Personalidade = antes.Personalidade;
            pet.Descricao = antes.Descricao;
            pet.BeneficioEmocional = antes.BeneficioEmocional;
            pet.CaracteristicasPositivas =
                antes.CaracteristicasPositivas;
            pet.Historia = antes.Historia;
            pet.CasaIdeal = antes.CasaIdeal;
            pet.Saude = antes.Saude;
            pet.Cuidados = antes.Cuidados;
            pet.Vacinado = antes.Vacinado;
            pet.Vermifugado = antes.Vermifugado;
            pet.Castrado = antes.Castrado;
            pet.NecessidadesEspeciais =
                antes.NecessidadesEspeciais;
            pet.Localizacao = antes.Localizacao;
            pet.FotoUrl = fotoUrl;
            pet.Status = status;
            pet.Adotado = adotado;
        }

        private static bool MesmosDadosExcetoFoto(
            DadosEditaveis antes, Pet pet)
        {
            var depois = CapturarDados(pet);

            return antes.Nome == depois.Nome &&
                   antes.Especie == depois.Especie &&
                   antes.Raca == depois.Raca &&
                   antes.IdadeMeses == depois.IdadeMeses &&
                   antes.Porte == depois.Porte &&
                   antes.Energia == depois.Energia &&
                   antes.Personalidade == depois.Personalidade &&
                   antes.Descricao == depois.Descricao &&
                   antes.BeneficioEmocional == depois.BeneficioEmocional &&
                   antes.CaracteristicasPositivas ==
                       depois.CaracteristicasPositivas &&
                   antes.Historia == depois.Historia &&
                   antes.CasaIdeal == depois.CasaIdeal &&
                   antes.Saude == depois.Saude &&
                   antes.Cuidados == depois.Cuidados &&
                   antes.Vacinado == depois.Vacinado &&
                   antes.Vermifugado == depois.Vermifugado &&
                   antes.Castrado == depois.Castrado &&
                   antes.NecessidadesEspeciais ==
                       depois.NecessidadesEspeciais &&
                   antes.Localizacao == depois.Localizacao;
        }

        // =====================================
        // PREENCHER OS DADOS DO ANIMAL
        // =====================================

        private static string? ValidarFotoUrl(string? url)
        {
            if (string.IsNullOrWhiteSpace(url))
            {
                return url;
            }

            var valor = url.Trim();

            try
            {
                valor = Uri.UnescapeDataString(valor);
            }
            catch (UriFormatException)
            {
                // Mantém o texto original se a URL estiver malformada.
            }

            if (valor.Contains(
                "THUNDERPETS (4) (1).png",
                StringComparison.OrdinalIgnoreCase))
            {
                throw new InvalidOperationException(
                    "Envie a foto do animal. O logotipo do site não pode ser gravado como foto.");
            }

            return url.Trim();
        }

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
            pet.FotoUrl = ValidarFotoUrl(dto.FotoUrl);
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
