namespace PetsAPI.Services
{
    public sealed class ArmazenamentoImagemLocal : IArmazenamentoImagem
    {
        public static string Diretorio
        {
            get
            {
                var raiz = Environment.GetFolderPath(
                    Environment.SpecialFolder.LocalApplicationData);

                if (string.IsNullOrWhiteSpace(raiz))
                {
                    raiz = Environment.GetFolderPath(
                        Environment.SpecialFolder.UserProfile);
                }

                if (string.IsNullOrWhiteSpace(raiz))
                {
                    raiz = Path.GetTempPath();
                }

                return Path.GetFullPath(Path.Combine(
                    raiz,
                    "ThunderPets",
                    "Imagens"));
            }
        }

        public static string? CaminhoSeExistir(string nomeArquivo)
        {
            if (string.IsNullOrWhiteSpace(nomeArquivo) ||
                nomeArquivo.Contains('/') ||
                nomeArquivo.Contains('\\') ||
                nomeArquivo.Contains("..", StringComparison.Ordinal))
            {
                return null;
            }

            var caminho = Path.GetFullPath(
                Path.Combine(Diretorio, nomeArquivo));

            return File.Exists(caminho) ? caminho : null;
        }

        public async Task<string> SalvarAsync(
            byte[] conteudo,
            string nomeArquivo,
            string contentType,
            string urlLocal,
            CancellationToken cancellationToken)
        {
            Directory.CreateDirectory(Diretorio);

            var caminho = Path.GetFullPath(
                Path.Combine(Diretorio, nomeArquivo));

            await File.WriteAllBytesAsync(
                caminho, conteudo, cancellationToken);

            return urlLocal;
        }

        public string? CaminhoLocal(string nomeArquivo)
        {
            return CaminhoSeExistir(nomeArquivo);
        }
    }
}
