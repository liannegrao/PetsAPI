
using System.ComponentModel.DataAnnotations;

namespace PetsAPI.Models
{
    public class Pet
    {
        public int Id { get; set; }

        // =====================================
        // INFORMAÇÕES DO ANIMAL
        // =====================================

        [Required]
        [MaxLength(120)]
        public string Nome { get; set; } = string.Empty;

        [Required]
        [MaxLength(20)]
        public string Especie { get; set; } = string.Empty;

        [MaxLength(100)]
        public string Raca { get; set; } = string.Empty;

        // Idade em meses
        [Range(0, 600)]
        public int? IdadeMeses { get; set; }

        // Pequeno, médio ou grande
        [MaxLength(20)]
        public string Porte { get; set; } = string.Empty;

        // macho, femea ou null. Requer a coluna Pets.Genero.
        [MaxLength(20)]
        public string? Genero { get; set; }

        [MaxLength(30)]
        public string Energia { get; set; } = string.Empty;

        // =====================================
        // PERSONALIDADE E CARACTERÍSTICAS
        // =====================================

        public string Personalidade { get; set; } = string.Empty;

        public string Descricao { get; set; } = string.Empty;

        public string? BeneficioEmocional { get; set; }

        public string? CaracteristicasPositivas { get; set; }

        public string? Historia { get; set; }

        public string? CasaIdeal { get; set; }

        // =====================================
        // SAÚDE E CUIDADOS
        // =====================================

        public string? Saude { get; set; }

        public string? Cuidados { get; set; }

        public bool? Vacinado { get; set; }

        public bool? Vermifugado { get; set; }

        public bool? Castrado { get; set; }

        public string? NecessidadesEspeciais { get; set; }

        // =====================================
        // IMAGEM E LOCALIZAÇÃO
        // =====================================

        [MaxLength(2048)]
        public string? FotoUrl { get; set; }

        [MaxLength(255)]
        public string? Localizacao { get; set; }

        // =====================================
        // SITUAÇÃO DA ADOÇÃO
        // =====================================

        // pendente, aprovado, disponivel,
        // indisponivel, rejeitado ou adotado
        [MaxLength(30)]
        public string Status { get; set; } = "pendente";

        public bool Adotado { get; set; } = false;

        public DateTime DataCadastro { get; set; }
            = DateTime.UtcNow;

        // =====================================
        // RELACIONAMENTO COM O DOADOR
        // =====================================

        public int DoadorId { get; set; }

        public Usuario Doador { get; set; } = null!;
    }
}
