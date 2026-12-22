
using Microsoft.EntityFrameworkCore;
using PetsAPI.Models;

namespace PetsAPI.Data
{
    public class AppDbContext : DbContext
    {
        public AppDbContext(
            DbContextOptions<AppDbContext> options)
            : base(options)
        {
        }

        protected AppDbContext(DbContextOptions options)
            : base(options)
        {
        }

        // =====================================
        // TABELAS DO SISTEMA
        // =====================================

        public DbSet<Usuario> Usuarios { get; set; } = null!;

        public DbSet<Pet> Pets { get; set; } = null!;

        public DbSet<SolicitacaoAdocao> SolicitacoesAdocao
        { get; set; } = null!;

        public DbSet<Depoimento> Depoimentos
        { get; set; } = null!;

        // =====================================
        // CONFIGURAÇÕES DO BANCO DE DADOS
        // =====================================

        protected override void OnModelCreating(
            ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            // O MySQL de Production ainda não tem Pets.Genero.
            // Ignore evita SELECT nessa coluna no Render.
            if (!MapearColunaGenero())
            {
                modelBuilder.Entity<Pet>()
                    .Ignore(p => p.Genero);
            }


            // =====================================
            // PROTEÇÃO CONTRA CONFLITOS DE ADOÇÃO
            // =====================================

            modelBuilder.Entity<Pet>()
                .Property(p => p.Status)
                .IsConcurrencyToken();

            modelBuilder.Entity<Pet>()
                .Property(p => p.Adotado)
                .IsConcurrencyToken();

            modelBuilder.Entity<SolicitacaoAdocao>()
                .Property(s => s.Status)
                .IsConcurrencyToken();


            // =====================================
            // USUÁRIO - E-MAIL ÚNICO
            // =====================================

            modelBuilder.Entity<Usuario>()
                .HasIndex(u => u.Email)
                .IsUnique();

            // =====================================
            // RELACIONAMENTO PET / DOADOR
            // =====================================

            modelBuilder.Entity<Pet>()
                .HasOne(p => p.Doador)
                .WithMany()
                .HasForeignKey(p => p.DoadorId)
                .OnDelete(DeleteBehavior.Restrict);

            // =====================================
            // SOLICITAÇÃO / PET
            // =====================================

            modelBuilder.Entity<SolicitacaoAdocao>()
                .HasOne(s => s.Pet)
                .WithMany()
                .HasForeignKey(s => s.PetId)
                .OnDelete(DeleteBehavior.Restrict);

            // =====================================
            // SOLICITAÇÃO / ADOTANTE
            // =====================================

            modelBuilder.Entity<SolicitacaoAdocao>()
                .HasOne(s => s.Adotante)
                .WithMany()
                .HasForeignKey(s => s.AdotanteId)
                .OnDelete(DeleteBehavior.Restrict);

            // =====================================
            // SOLICITAÇÃO / MEDIADOR
            // =====================================

            modelBuilder.Entity<SolicitacaoAdocao>()
                .HasOne(s => s.Mediador)
                .WithMany()
                .HasForeignKey(s => s.MediadorId)
                .OnDelete(DeleteBehavior.Restrict);

            // =====================================
            // DEPOIMENTO / USUÁRIO
            // =====================================

            modelBuilder.Entity<Depoimento>()
                .HasOne(d => d.Usuario)
                .WithMany()
                .HasForeignKey(d => d.UsuarioId)
                .OnDelete(DeleteBehavior.Restrict);

            // =====================================
            // DEPOIMENTO / MEDIADOR
            // =====================================

            modelBuilder.Entity<Depoimento>()
                .HasOne(d => d.Mediador)
                .WithMany()
                .HasForeignKey(d => d.MediadorId)
                .OnDelete(DeleteBehavior.Restrict);

            DadosIniciais.Aplicar(modelBuilder);
        }

        internal static bool MapearColunaGenero()
        {
            if (bool.TryParse(
                Environment.GetEnvironmentVariable(
                    "PETS_MAPEAR_GENERO"),
                out var definido))
            {
                return definido;
            }

            var ambiente = Environment.GetEnvironmentVariable(
                "ASPNETCORE_ENVIRONMENT") ?? "";

            return !ambiente.Equals(
                "Production",
                StringComparison.OrdinalIgnoreCase);
        }
    }
}
