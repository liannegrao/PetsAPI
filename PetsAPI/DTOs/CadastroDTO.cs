
using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace PetsAPI.DTOs
{
    public class CadastroDTO
    {
        [Required(ErrorMessage = "Informe seu nome.")]
        [MinLength(2)]
        [MaxLength(120)]
        public string Nome { get; set; } = string.Empty;

        [Required(ErrorMessage = "Informe seu e-mail.")]
        [EmailAddress]
        [MaxLength(255)]
        public string Email { get; set; } = string.Empty;

        [JsonPropertyName("password")]
        [Required(ErrorMessage = "Informe sua senha.")]
        [MinLength(8, ErrorMessage =
            "A senha deve ter pelo menos 8 caracteres.")]
        [MaxLength(128)]
        public string Senha { get; set; } = string.Empty;

        [JsonPropertyName("role")]
        [Required]
        [RegularExpression(
            "^(adotante|doador|mediador)$",
            ErrorMessage = "Perfil inválido.")]
        public string Perfil { get; set; } = "adotante";

        [MaxLength(20)]
        public string? Telefone { get; set; }

        // Aceite da política de privacidade
        public bool Lgpd { get; set; }

        // Autorização exclusiva para mediadores
        [MaxLength(256)]
        public string? CodigoConvite { get; set; }
    }
}
