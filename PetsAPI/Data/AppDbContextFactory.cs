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
                .AddUserSecrets(typeof(AppDbContext).Assembly, optional: true)
                .AddEnvironmentVariables()
                .Build();

            var conexao = configuracao.GetConnectionString("ConexaoBanco");
            if (string.IsNullOrWhiteSpace(conexao))
            {
                conexao = "Server=127.0.0.1;Port=3306;Database=pets_db;User=app_pets;Password=nao-conecta";
            }

            var options = new DbContextOptionsBuilder<AppDbContext>();
            options.UseMySql(conexao, new MySqlServerVersion(new Version(8, 0, 36)));
            return new AppDbContext(options.Options);
        }
    }
}
