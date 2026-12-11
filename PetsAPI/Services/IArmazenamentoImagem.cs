namespace PetsAPI.Services
{
    public interface IArmazenamentoImagem
    {
        Task<string> SalvarAsync(
            byte[] conteudo,
            string nomeArquivo,
            string contentType,
            string urlLocal,
            CancellationToken cancellationToken);

        string? CaminhoLocal(string nomeArquivo);
    }
}
