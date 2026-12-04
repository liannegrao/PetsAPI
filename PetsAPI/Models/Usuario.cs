
using System.ComponentModel.DataAnnotations;

namespace PetsAPI.Models
{
    public class Usuario
    {
        public int Id { get; set; }

        // Nome completo
        [Required]
        [MaxLength(120)]
        public string Nome { get; set; } = string.Empty;

        // E-mail para login
        [Required]
        [EmailAddress]
        [MaxLength(255)]
        public string Email { get; set; } = string.Empty;

        // Senha protegida por hash
        [Required]
        public string SenhaHash { get; set; } = string.Empty;

        // Telefone para contato
        [MaxLength(20)]
        public string? Telefone { get; set; }

        // Adotante, Doador ou Mediador
        [Required]
        [MaxLength(30)]
        public string Perfil { get; set; } = "Adotante";

        // Foto de perfil
        [MaxLength(2048)]
        public string? FotoUrl { get; set; }

        // Data de cadastro
        public DateTime DataCadastro { get; set; }
            = DateTime.UtcNow;

        // Situação da conta
        public bool Ativo { get; set; } = true;
    }
}
