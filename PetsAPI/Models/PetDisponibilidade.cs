namespace PetsAPI.Models
{
    // Catálogo público e adoção: aprovado (doador) e disponivel.
    // Pendente, rejeitado, indisponivel e adotado ficam de fora.
    public static class PetDisponibilidade
    {
        public const string Aprovado = "aprovado";
        public const string Disponivel = "disponivel";

        public static bool StatusPublico(string? status)
        {
            var atual = status?.Trim().ToLowerInvariant();

            return atual == Disponivel || atual == Aprovado;
        }

        public static bool ParaAdocao(
            bool adotado, string? status)
        {
            return !adotado && StatusPublico(status);
        }
    }
}
