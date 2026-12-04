
using System.ComponentModel.DataAnnotations;

namespace PetsAPI.Models
{
    public class Depoimento
    {
        public int Id { get; set; }

        // =====================================
        // USUÁRIO RESPONSÁVEL PELO DEPOIMENTO
        // =====================================

        public int UsuarioId { get; set; }

        public Usuario Usuario { get; set; } = null!;

        // =====================================
        // INFORMAÇÕES DO DEPOIMENTO
        // =====================================

        [Required]
        [MaxLength(2000)]
        public string Comentario { get; set; }
            = string.Empty;

        [Range(1, 5)]
        public int? Avaliacao { get; set; }

        public DateTime DataCadastro { get; set; }
            = DateTime.UtcNow;

        // =====================================
        // CONTROLE DE PUBLICAÇÃO
        // =====================================

        [Required]
        [MaxLength(30)]
        public string Status { get; set; }
            = "pendente";

        public int? MediadorId { get; set; }

        public Usuario? Mediador { get; set; }

        public DateTime? DataAvaliacao { get; set; }
    }
}
