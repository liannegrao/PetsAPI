
namespace PetsAPI.DTOs
{
    public class AnimalDTO
    {
        public string IdExterno { get; set; } = "";

        public string Tipo { get; set; } = "";

        public string Raca { get; set; } = "";

        public string Imagem { get; set; } = "";

        public string Origem { get; set; } = "";

        public string Temperamento { get; set; } = "";

        public string ExpectativaVida { get; set; } = "";

        public string Peso { get; set; } = "";
    }

    // Catálogo compartilhado. IdExterno identifica a raça na API
    // externa. PetId, quando existe, é o id interno do MySQL.
    public class CatalogoAnimalDTO : AnimalDTO
    {
        public string CodigoCatalogo { get; set; } = "";

        public int? PetId { get; set; }

        public string Status { get; set; } = "indisponivel";

        public bool Adotado { get; set; }
    }
}
