
using System.ComponentModel.DataAnnotations;

namespace PetsAPI.Models
{
    public class SolicitacaoAdocao
    {
        public int Id { get; set; }

        // =====================================
        // ANIMAL SOLICITADO
        // =====================================

        public int PetId { get; set; }

        public Pet Pet { get; set; } = null!;

        // =====================================
        // USUÁRIO ADOTANTE
        // =====================================

        public int AdotanteId { get; set; }

        public Usuario Adotante { get; set; } = null!;

        // =====================================
        // INFORMAÇÕES DA SOLICITAÇÃO
        // =====================================

        [MaxLength(2000)]
        public string? Motivacao { get; set; }

        [Required]
        [MaxLength(30)]
        public string Status { get; set; } = "pendente";

        public DateTime DataSolicitacao { get; set; }
            = DateTime.UtcNow;

        // =====================================
        // AVALIAÇÃO DO MEDIADOR
        // =====================================

        public int? MediadorId { get; set; }

        public Usuario? Mediador { get; set; }

        public DateTime? DataAvaliacao { get; set; }

        [MaxLength(2000)]
        public string? Observacao { get; set; }
    }
}
