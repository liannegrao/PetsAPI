
using System.ComponentModel.DataAnnotations;

namespace PetsAPI.DTOs
{
    // =====================================
    // CADASTRAR DEPOIMENTO
    // =====================================

    public class CriarDepoimentoDTO
    {
        [Required(ErrorMessage =
            "Informe seu comentário.")]
        [MaxLength(2000)]
        public string Comentario { get; set; }
            = string.Empty;

        [Range(1, 5)]
        public int? Avaliacao { get; set; }
    }

    // =====================================
    // RETORNAR DEPOIMENTOS PARA O ANGULAR
    // =====================================

    public class DepoimentoDTO
    {
        public int Id { get; set; }

        public string NomeUsuario { get; set; }
            = string.Empty;

        public string Comentario { get; set; }
            = string.Empty;

        public int? Avaliacao { get; set; }

        public DateTime DataCadastro { get; set; }

        public string Status { get; set; }
            = string.Empty;
    }

    // =====================================
    // APROVAR OU REJEITAR DEPOIMENTO
    // =====================================

    public class AvaliarDepoimentoDTO
    {
        [Required]
        [RegularExpression(
            "^(aprovado|rejeitado)$",
            ErrorMessage = "Status inválido.")]
        public string Status { get; set; }
            = string.Empty;
    }
}
