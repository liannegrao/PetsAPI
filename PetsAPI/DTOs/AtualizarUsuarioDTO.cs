
using System.ComponentModel.DataAnnotations;

namespace PetsAPI.DTOs
{
    public class AtualizarUsuarioDTO
    {
        [Required]
        [MinLength(2)]
        [MaxLength(120)]
        public string Nome { get; set; } = string.Empty;

        [Required]
        [EmailAddress]
        [MaxLength(255)]
        public string Email { get; set; } = string.Empty;

        [MaxLength(20)]
        public string? Telefone { get; set; }
    }
}
