
using System.Text.Json.Serialization;

namespace PetsAPI.DTOs
{
    public class UsuarioDTO
    {
        public int Id { get; set; }

        public string Nome { get; set; } = string.Empty;

        public string Email { get; set; } = string.Empty;

        [JsonPropertyName("role")]
        public string Perfil { get; set; } = string.Empty;

        public string? Telefone { get; set; }

        [JsonPropertyName("foto")]
        public string? FotoUrl { get; set; }

        [JsonPropertyName("createdAt")]
        public DateTime DataCadastro { get; set; }

        public bool Ativo { get; set; }
    }
}
