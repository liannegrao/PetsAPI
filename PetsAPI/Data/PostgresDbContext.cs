using Microsoft.EntityFrameworkCore;

namespace PetsAPI.Data
{
    // Contexto usado só para gerar as migrations do PostgreSQL.
    // A API em execução continua injetando AppDbContext.
    public class PostgresDbContext : AppDbContext
    {
        public PostgresDbContext(
            DbContextOptions<PostgresDbContext> options)
            : base(options)
        {
        }
    }
}
