
using System.Collections.Concurrent;
using System.Globalization;
using System.Text;
using PetsAPI.DTOs;
using PetsAPI.Models;
using PetsAPI.Repositories;

namespace PetsAPI.Services
{
    public class PetService : IPetService
    {
        private const string PrefixoCatalogo = "tp-catalogo:";

        private static readonly ConcurrentDictionary<string, SemaphoreSlim>
            TravasCatalogo = new();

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
            CadastroPetDTO dto, int doadorId, bool publicar = false)
        {
            var codigo = CodigoCatalogo(dto.CodigoCatalogo);

            if (!string.IsNullOrWhiteSpace(dto.CodigoCatalogo) &&
                codigo == null)
            {
                throw new InvalidOperationException(
                    "Identificador da raça inválido.");
            }

            if (codigo == null)
            {
                return await CadastrarPetAsync(
                    dto, doadorId, false, null);
            }

            return await ComTravaCatalogoAsync(
                codigo,
                () => CadastrarPetAsync(
                    dto, doadorId, publicar, codigo));
        }

        private async Task<PetDTO> CadastrarPetAsync(
            CadastroPetDTO dto,
            int doadorId,
            bool publicar,
            string? codigo)
        {
            if (codigo != null)
            {
                var existente =
                    await _repository.ObterPorCodigoCatalogoAsync(
                        codigo);

                if (existente != null)
                {
                    if (existente.Adotado ||
                        existente.Status == "adotado")
                    {
                        throw new InvalidOperationException(
                            "Um animal adotado não pode voltar a ficar disponível.");
                    }

                    if (publicar && existente.Status != "disponivel")
                    {
                        existente.Status = "disponivel";
                        existente.Adotado = false;

                        await _repository.AtualizarAsync(existente);
                    }

                    return ConverterDTO(existente);
                }
            }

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

            if (codigo == null)
            {
                ExigirFoto(dto.FotoUrl);
            }

            var pet = new Pet
            {
                DoadorId = doadorId,
                Status = publicar ? "disponivel" : "pendente",
                Adotado = false,
                DataCadastro = DateTime.UtcNow
            };

            PreencherDados(pet, dto);

            if (codigo != null)
                pet.Cuidados = codigo;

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

            var codigoAntes = CodigoCatalogo(pet.Cuidados);
            var statusAtual = pet.Status;
            var adotadoAtual = pet.Adotado;
            var fotoAtual = pet.FotoUrl;
            var antes = CapturarDados(pet);

            if (string.IsNullOrWhiteSpace(dto.FotoUrl) &&
                FotoInformadaValida(fotoAtual))
            {
                dto.FotoUrl = fotoAtual;
            }

            if (!FotoInformadaValida(dto.FotoUrl) &&
                !FotoInformadaValida(fotoAtual))
            {
                throw new InvalidOperationException(
                    "Selecione uma foto do animal para continuar.");
            }

            PreencherDados(pet, dto);
            AplicarVinculoCatalogo(
                pet, codigoAntes, dto.CodigoCatalogo);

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

            if (dto.Disponibilizar && dto.Status != "aprovado")
            {
                throw new InvalidOperationException(
                    "Só um animal aprovado pode ser disponibilizado.");
            }

            // Aprovar publica no catálogo. Disponibilizar=true
            // continua válido; aprovado sem essa flag também
            // fica disponível para adoção.
            if (dto.Status == PetDisponibilidade.Aprovado)
            {
                pet.Status = PetDisponibilidade.Disponivel;
                pet.DataCadastro = DateTime.UtcNow;
            }
            else
            {
                pet.Status = dto.Status;
            }

            await _repository.AtualizarAsync(pet);

            return ConverterDTO(pet);
        }

        // =====================================
        // DISPONIBILIDADE - MEDIADOR
        // =====================================

        public async Task<PetDTO> AlterarDisponibilidadeAsync(
            int id, string status)
        {
            var pet = await _repository.ObterPorIdAsync(id);

            if (pet == null)
            {
                throw new KeyNotFoundException(
                    "Animal não encontrado.");
            }

            if (pet.Adotado || pet.Status == "adotado")
            {
                throw new InvalidOperationException(
                    "Um animal adotado não pode voltar a ficar disponível.");
            }

            var catalogo = CodigoCatalogo(pet.Cuidados) != null;

            var permitido = catalogo
                ? status == "disponivel" || status == "indisponivel"
                : (pet.Status == "aprovado" && status == "disponivel") ||
                  (pet.Status == "disponivel" && status == "indisponivel") ||
                  (pet.Status == "indisponivel" && status == "disponivel");

            if (!permitido)
            {
                throw new InvalidOperationException(
                    "Esta mudança de disponibilidade não é permitida.");
            }

            pet.Status = status;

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

            if (pet.Adotado || pet.Status == "adotado")
                return false;

            return await _repository.ExcluirAsync(id, isMediador);
        }

        private readonly record struct DadosEditaveis(
            string Nome,
            string Especie,
            string Raca,
            int? IdadeMeses,
            string Porte,
            string? Genero,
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
                pet.Genero,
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
            pet.Genero = antes.Genero;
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
                   antes.Genero == depois.Genero &&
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

        private static bool FotoInformadaValida(string? url)
        {
            if (string.IsNullOrWhiteSpace(url))
            {
                return false;
            }

            try
            {
                return !string.IsNullOrWhiteSpace(ValidarFotoUrl(url));
            }
            catch (InvalidOperationException)
            {
                return false;
            }
        }

        private static void ExigirFoto(string? url)
        {
            if (!FotoInformadaValida(url))
            {
                throw new InvalidOperationException(
                    "Selecione uma foto do animal para continuar.");
            }
        }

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

        private static string? NormalizarGenero(string? valor)
        {
            if (string.IsNullOrWhiteSpace(valor))
            {
                return null;
            }

            var chave = valor.Trim()
                .ToLowerInvariant()
                .Normalize(NormalizationForm.FormD);

            var semAcento = string.Concat(chave.Where(c =>
                CharUnicodeInfo.GetUnicodeCategory(c) !=
                UnicodeCategory.NonSpacingMark));

            return semAcento switch
            {
                "macho" or "m" or "masculino" => "macho",
                "femea" or "f" or "feminino" => "femea",
                _ => throw new InvalidOperationException(
                    "Gênero inválido. Use macho, fêmea ou deixe em branco.")
            };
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
            pet.Genero = NormalizarGenero(dto.Genero);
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
        // VÍNCULO DA RAÇA EXTERNA COM O PET
        // Gravado em Cuidados. O DTO não devolve
        // esse texto como cuidado do animal.
        // =====================================

        internal static string? MontarCodigoCatalogo(
            string tipo, string? idExterno)
        {
            var especie = tipo.Trim().ToLowerInvariant() switch
            {
                "gato" => "gato",
                "cachorro" => "cachorro",
                _ => null
            };

            if (especie == null ||
                string.IsNullOrWhiteSpace(idExterno))
            {
                return null;
            }

            return CodigoCatalogo(
                PrefixoCatalogo + especie + ":" + idExterno.Trim());
        }

        private static string? CodigoCatalogo(string? valor)
        {
            if (string.IsNullOrWhiteSpace(valor))
                return null;

            var texto = valor.Trim();

            if (!texto.StartsWith(
                    PrefixoCatalogo,
                    StringComparison.Ordinal))
            {
                return null;
            }

            var partes = texto.Split(':', 3);

            if (partes.Length != 3 ||
                partes[1] is not ("cachorro" or "gato") ||
                partes[2].Length is 0 or > 200)
            {
                return null;
            }

            foreach (var caractere in partes[2])
            {
                if (char.IsWhiteSpace(caractere))
                    return null;
            }

            return PrefixoCatalogo + partes[1] + ":" + partes[2];
        }

        private static void AplicarVinculoCatalogo(
            Pet pet,
            string? codigoAntes,
            string? codigoInformado)
        {
            var codigoNovo = CodigoCatalogo(codigoInformado);

            if (codigoNovo != null)
            {
                pet.Cuidados = codigoNovo;
                return;
            }

            if (codigoAntes != null &&
                string.IsNullOrWhiteSpace(pet.Cuidados))
            {
                pet.Cuidados = codigoAntes;
            }
        }

        private static async Task<T> ComTravaCatalogoAsync<T>(
            string codigo,
            Func<Task<T>> acao)
        {
            var trava = TravasCatalogo.GetOrAdd(
                codigo,
                _ => new SemaphoreSlim(1, 1));

            await trava.WaitAsync();

            try
            {
                return await acao();
            }
            finally
            {
                trava.Release();
            }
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
                Genero = pet.Genero,
                Energia = pet.Energia,
                Personalidade = pet.Personalidade,
                Descricao = pet.Descricao,
                BeneficioEmocional = pet.BeneficioEmocional,
                CaracteristicasPositivas =
                    pet.CaracteristicasPositivas,
                Historia = pet.Historia,
                CasaIdeal = pet.CasaIdeal,
                Saude = pet.Saude,
                Cuidados = CodigoCatalogo(pet.Cuidados) == null
                    ? pet.Cuidados
                    : null,
                CodigoCatalogo = CodigoCatalogo(pet.Cuidados),
                Vacinado = pet.Vacinado,
                Vermifugado = pet.Vermifugado,
                Castrado = pet.Castrado,
                NecessidadesEspeciais =
                    pet.NecessidadesEspeciais,
                FotoUrl = FotoUrlPublica.Resolver(pet.FotoUrl),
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
