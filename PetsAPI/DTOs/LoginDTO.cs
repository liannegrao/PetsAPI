
using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace PetsAPI.DTOs
{
    public class LoginDTO
    {
        [Required(ErrorMessage = "Informe seu e-mail.")]
        [EmailAddress]
        [MaxLength(255)]
        public string Email { get; set; } = string.Empty;

        [JsonPropertyName("password")]
        [Required(ErrorMessage = "Informe sua senha.")]
        [MaxLength(128)]
        public string Senha { get; set; } = string.Empty;
    }
}
