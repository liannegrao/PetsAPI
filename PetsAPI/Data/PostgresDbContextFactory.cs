using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace PetsAPI.Data
{
    // A connection string abaixo não é a do Supabase e não é usada
    // quando a API sobe. Ela só permite ao dotnet-ef montar o modelo.
    public class PostgresDbContextFactory
        : IDesignTimeDbContextFactory<PostgresDbContext>
    {
        public const string ConexaoDeDesenho =
            "Host=127.0.0.1;Port=5432;Database=pets_db;" +
            "Username=postgres;Password=postgres";

        public PostgresDbContext CreateDbContext(string[] args)
        {
            var options = new DbContextOptionsBuilder<PostgresDbContext>()
                .UseNpgsql(ConexaoDeDesenho)
                .Options;

            return new PostgresDbContext(options);
        }
    }
}
