
namespace PetsAPI.DTOs
{
    public class LoginRespostaDTO
    {
        public bool Success { get; set; }

        public string? Error { get; set; }

        public string? Token { get; set; }

        public DateTime? Expiracao { get; set; }

        public UsuarioDTO? Usuario { get; set; }
    }
}
