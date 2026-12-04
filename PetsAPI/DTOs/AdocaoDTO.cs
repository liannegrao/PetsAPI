
using System.ComponentModel.DataAnnotations;

namespace PetsAPI.DTOs
{
    // =====================================
    // CRIAR SOLICITAÇÃO DE ADOÇÃO
    // =====================================

    public class CriarAdocaoDTO
    {
        [Range(1, int.MaxValue)]
        public int PetId { get; set; }

        [MaxLength(2000)]
        public string? Motivacao { get; set; }
    }

    // =====================================
    // RESPOSTA PARA OS PAINÉIS
    // =====================================

    public class AdocaoDTO
    {
        public int Id { get; set; }

        public int PetId { get; set; }

        public string NomePet { get; set; }
            = string.Empty;

        public string RacaPet { get; set; }
            = string.Empty;

        public string? FotoPet { get; set; }

        public int AdotanteId { get; set; }

        public string? NomeAdotante { get; set; }

        public string? EmailAdotante { get; set; }

        public string? TelefoneAdotante { get; set; }

        public int DoadorId { get; set; }

        public string? Motivacao { get; set; }

        public string Status { get; set; }
            = string.Empty;

        public DateTime DataSolicitacao { get; set; }

        public int? MediadorId { get; set; }

        public string? NomeMediador { get; set; }

        public DateTime? DataAvaliacao { get; set; }

        public string? Observacao { get; set; }

        public PetDTO? Pet { get; set; }
    }

    // =====================================
    // AVALIAÇÃO PELO MEDIADOR
    // =====================================

    public class AvaliarAdocaoDTO
    {
        [Required]
        [RegularExpression("^(aprovada|rejeitada)$",
            ErrorMessage = "Status inválido.")]
        public string Status { get; set; }
            = string.Empty;

        [MaxLength(2000)]
        public string? Observacao { get; set; }
    }
}
