
using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace PetsAPI.DTOs
{
    // Dados recebidos no cadastro do animal
    public class CadastroPetDTO
    {
        [Required]
        [MaxLength(120)]
        public string Nome { get; set; } = string.Empty;

        [Required]
        [MaxLength(20)]
        public string Especie { get; set; } = string.Empty;

        [MaxLength(100)]
        public string Raca { get; set; } = string.Empty;

        [JsonPropertyName("idade")]
        [Range(0, 600)]
        public int? IdadeMeses { get; set; }

        [MaxLength(20)]
        public string Porte { get; set; } = string.Empty;

        [MaxLength(20)]
        public string? Genero { get; set; }

        [MaxLength(30)]
        public string Energia { get; set; } = string.Empty;

        public string Personalidade { get; set; }
            = string.Empty;

        public string Descricao { get; set; }
            = string.Empty;

        public string? BeneficioEmocional { get; set; }

        [JsonPropertyName("caracteristicas_positivas")]
        public string? CaracteristicasPositivas { get; set; }

        public string? Historia { get; set; }

        public string? CasaIdeal { get; set; }

        public string? Saude { get; set; }

        public string? Cuidados { get; set; }

        public bool? Vacinado { get; set; }

        public bool? Vermifugado { get; set; }

        public bool? Castrado { get; set; }

        public string? NecessidadesEspeciais { get; set; }

        [JsonPropertyName("foto_url")]
        [MaxLength(2048)]
        public string? FotoUrl { get; set; }

        [MaxLength(255)]
        public string? Localizacao { get; set; }

        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public int? ResponsavelId { get; set; }

        // Mediador publica a raça já como disponível. Doador ignora este campo.
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public bool? Disponibilizar { get; set; }

        // Vínculo idExterno + tipo. Não é texto mostrado na adoção.
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public string? CodigoCatalogo { get; set; }
    }

    // Dados retornados para o Angular
    public class PetDTO : CadastroPetDTO
    {
        public int Id { get; set; }

        public string Status { get; set; }
            = string.Empty;

        public bool Adotado { get; set; }

        public DateTime DataCadastro { get; set; }

        public int DoadorId { get; set; }

        public string? NomeDoador { get; set; }
    }

    // Avaliação do cadastro pelo mediador
    public class AvaliacaoPetDTO
    {
        [Required]
        [RegularExpression("^(aprovado|rejeitado)$")]
        public string Status { get; set; }
            = string.Empty;

        public bool Disponibilizar { get; set; }
    }

    public class DisponibilidadePetDTO
    {
        [Required]
        [RegularExpression("^(disponivel|indisponivel)$",
            ErrorMessage = "Status inválido.")]
        public string Status { get; set; }
            = string.Empty;
    }
}
