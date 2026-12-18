using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;
using Microsoft.Extensions.Configuration;

namespace PetsAPI.Data
{
    public class AppDbContextFactory : IDesignTimeDbContextFactory<AppDbContext>
    {
        public AppDbContext CreateDbContext(string[] args)
        {
            var pasta = Path.GetDirectoryName(typeof(AppDbContextFactory).Assembly.Location)!;
            var configuracao = new ConfigurationBuilder()
                .SetBasePath(pasta)
                .AddJsonFile("appsettings.json", optional: true)
                .AddJsonFile("appsettings.Development.json", optional: true)
                .AddUserSecrets(typeof(AppDbContext).Assembly, optional: true)
                .AddEnvironmentVariables()
                .Build();

            var conexao = configuracao.GetConnectionString("ConexaoBanco");
            if (string.IsNullOrWhiteSpace(conexao))
            {
                conexao = ConfiguracaoAmbiente.ConexaoDemonstracao;
            }

            if (ConfiguracaoAmbiente.BancoTemRegistros(conexao))
            {
                throw new InvalidOperationException(
                    "O banco pets_db já possui registros. Nenhuma migration foi aplicada e nenhum dado foi alterado.");
            }

            var options = new DbContextOptionsBuilder<AppDbContext>();
            options.UseMySql(conexao, new MySqlServerVersion(new Version(8, 0, 36)));
            return new AppDbContext(options.Options);
        }
    }
}
