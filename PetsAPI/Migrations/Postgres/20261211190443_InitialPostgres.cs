using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace PetsAPI.Migrations.Postgres
{
    /// <inheritdoc />
    public partial class InitialPostgres : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            if (migrationBuilder.ActiveProvider !=
                "Npgsql.EntityFrameworkCore.PostgreSQL")
            {
                throw new InvalidOperationException(
                    "A migration InitialPostgres é só do PostgreSQL.");
            }

            migrationBuilder.CreateTable(
                name: "Usuarios",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    Nome = table.Column<string>(type: "character varying(120)", maxLength: 120, nullable: false),
                    Email = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: false),
                    SenhaHash = table.Column<string>(type: "text", nullable: false),
                    Telefone = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: true),
                    Perfil = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    FotoUrl = table.Column<string>(type: "character varying(2048)", maxLength: 2048, nullable: true),
                    DataCadastro = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    Ativo = table.Column<bool>(type: "boolean", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Usuarios", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Depoimentos",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    UsuarioId = table.Column<int>(type: "integer", nullable: false),
                    Comentario = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: false),
                    Avaliacao = table.Column<int>(type: "integer", nullable: true),
                    DataCadastro = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    Status = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    MediadorId = table.Column<int>(type: "integer", nullable: true),
                    DataAvaliacao = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Depoimentos", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Depoimentos_Usuarios_MediadorId",
                        column: x => x.MediadorId,
                        principalTable: "Usuarios",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Depoimentos_Usuarios_UsuarioId",
                        column: x => x.UsuarioId,
                        principalTable: "Usuarios",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "Pets",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    Nome = table.Column<string>(type: "character varying(120)", maxLength: 120, nullable: false),
                    Especie = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    Raca = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    IdadeMeses = table.Column<int>(type: "integer", nullable: true),
                    Porte = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    Energia = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    Personalidade = table.Column<string>(type: "text", nullable: false),
                    Descricao = table.Column<string>(type: "text", nullable: false),
                    BeneficioEmocional = table.Column<string>(type: "text", nullable: true),
                    CaracteristicasPositivas = table.Column<string>(type: "text", nullable: true),
                    Historia = table.Column<string>(type: "text", nullable: true),
                    CasaIdeal = table.Column<string>(type: "text", nullable: true),
                    Saude = table.Column<string>(type: "text", nullable: true),
                    Cuidados = table.Column<string>(type: "text", nullable: true),
                    Vacinado = table.Column<bool>(type: "boolean", nullable: true),
                    Vermifugado = table.Column<bool>(type: "boolean", nullable: true),
                    Castrado = table.Column<bool>(type: "boolean", nullable: true),
                    NecessidadesEspeciais = table.Column<string>(type: "text", nullable: true),
                    FotoUrl = table.Column<string>(type: "character varying(2048)", maxLength: 2048, nullable: true),
                    Localizacao = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: true),
                    Status = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    Adotado = table.Column<bool>(type: "boolean", nullable: false),
                    DataCadastro = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    DoadorId = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Pets", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Pets_Usuarios_DoadorId",
                        column: x => x.DoadorId,
                        principalTable: "Usuarios",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "SolicitacoesAdocao",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    PetId = table.Column<int>(type: "integer", nullable: false),
                    AdotanteId = table.Column<int>(type: "integer", nullable: false),
                    Motivacao = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: true),
                    Status = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    DataSolicitacao = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    MediadorId = table.Column<int>(type: "integer", nullable: true),
                    DataAvaliacao = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    Observacao = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SolicitacoesAdocao", x => x.Id);
                    table.ForeignKey(
                        name: "FK_SolicitacoesAdocao_Pets_PetId",
                        column: x => x.PetId,
                        principalTable: "Pets",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_SolicitacoesAdocao_Usuarios_AdotanteId",
                        column: x => x.AdotanteId,
                        principalTable: "Usuarios",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_SolicitacoesAdocao_Usuarios_MediadorId",
                        column: x => x.MediadorId,
                        principalTable: "Usuarios",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Depoimentos_MediadorId",
                table: "Depoimentos",
                column: "MediadorId");

            migrationBuilder.CreateIndex(
                name: "IX_Depoimentos_UsuarioId",
                table: "Depoimentos",
                column: "UsuarioId");

            migrationBuilder.CreateIndex(
                name: "IX_Pets_DoadorId",
                table: "Pets",
                column: "DoadorId");

            migrationBuilder.CreateIndex(
                name: "IX_SolicitacoesAdocao_AdotanteId",
                table: "SolicitacoesAdocao",
                column: "AdotanteId");

            migrationBuilder.CreateIndex(
                name: "IX_SolicitacoesAdocao_MediadorId",
                table: "SolicitacoesAdocao",
                column: "MediadorId");

            migrationBuilder.CreateIndex(
                name: "IX_SolicitacoesAdocao_PetId",
                table: "SolicitacoesAdocao",
                column: "PetId");

            migrationBuilder.CreateIndex(
                name: "IX_Usuarios_Email",
                table: "Usuarios",
                column: "Email",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            if (migrationBuilder.ActiveProvider !=
                "Npgsql.EntityFrameworkCore.PostgreSQL")
            {
                throw new InvalidOperationException(
                    "A migration InitialPostgres é só do PostgreSQL.");
            }

            migrationBuilder.DropTable(
                name: "Depoimentos");

            migrationBuilder.DropTable(
                name: "SolicitacoesAdocao");

            migrationBuilder.DropTable(
                name: "Pets");

            migrationBuilder.DropTable(
                name: "Usuarios");
        }
    }
}
