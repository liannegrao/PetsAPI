using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace PetsAPI.Migrations
{
    /// <inheritdoc />
    public partial class SeedDadosIniciais : Migration
    {
        /// <inheritdoc />
        // Banco vazio: insere os 7 usuários, 15 animais e 5 solicitações.
        // Em um banco que já tenha esses IDs, o INSERT conflita com a chave primária.
        // Não aplicar no MySQL do SENAI CIMATEC (porta 3309).
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.InsertData(
                table: "Usuarios",
                columns: new[] { "Id", "Ativo", "DataCadastro", "Email", "FotoUrl", "Nome", "Perfil", "SenhaHash", "Telefone" },
                values: new object[,]
                {
                    { 1, false, new DateTime(2026, 12, 7, 18, 29, 10, 397, DateTimeKind.Unspecified).AddTicks(9300), "adotante1@exemplo.local", null, "Adotante 1", "adotante", "AQAAAAIAAYagAAAAEIcaKnsiLzn19deZK5iwcXkajDJbtOcmijXsGeppgz1PkC2la9v7bmqqkY1WC6l3Aw==", null },
                    { 2, false, new DateTime(2026, 12, 10, 17, 48, 25, 999, DateTimeKind.Unspecified).AddTicks(6750), "adotante2@exemplo.local", null, "Adotante 2", "adotante", "AQAAAAIAAYagAAAAEIcaKnsiLzn19deZK5iwcXkajDJbtOcmijXsGeppgz1PkC2la9v7bmqqkY1WC6l3Aw==", null },
                    { 3, true, new DateTime(2026, 12, 10, 19, 3, 7, 68, DateTimeKind.Unspecified).AddTicks(3930), "mediador3@exemplo.local", null, "Mediador 3", "mediador", "AQAAAAIAAYagAAAAEIcaKnsiLzn19deZK5iwcXkajDJbtOcmijXsGeppgz1PkC2la9v7bmqqkY1WC6l3Aw==", null },
                    { 4, false, new DateTime(2026, 12, 10, 19, 22, 55, 414, DateTimeKind.Unspecified).AddTicks(3490), "adotante4@exemplo.local", null, "Adotante 4", "adotante", "AQAAAAIAAYagAAAAEIcaKnsiLzn19deZK5iwcXkajDJbtOcmijXsGeppgz1PkC2la9v7bmqqkY1WC6l3Aw==", null },
                    { 5, true, new DateTime(2026, 12, 10, 20, 3, 39, 703, DateTimeKind.Unspecified).AddTicks(4390), "adotante5@exemplo.local", null, "Adotante 5", "adotante", "AQAAAAIAAYagAAAAEIcaKnsiLzn19deZK5iwcXkajDJbtOcmijXsGeppgz1PkC2la9v7bmqqkY1WC6l3Aw==", null },
                    { 6, true, new DateTime(2026, 12, 11, 16, 9, 4, 222, DateTimeKind.Unspecified).AddTicks(2280), "doador6@exemplo.local", null, "Doador 6", "doador", "AQAAAAIAAYagAAAAEIcaKnsiLzn19deZK5iwcXkajDJbtOcmijXsGeppgz1PkC2la9v7bmqqkY1WC6l3Aw==", null },
                    { 7, false, new DateTime(2026, 12, 15, 12, 37, 19, 661, DateTimeKind.Unspecified).AddTicks(2890), "adotante7@exemplo.local", null, "Adotante 7", "adotante", "AQAAAAIAAYagAAAAEIcaKnsiLzn19deZK5iwcXkajDJbtOcmijXsGeppgz1PkC2la9v7bmqqkY1WC6l3Aw==", null }
                });

            migrationBuilder.InsertData(
                table: "Pets",
                columns: new[] { "Id", "Adotado", "BeneficioEmocional", "CaracteristicasPositivas", "CasaIdeal", "Castrado", "Cuidados", "DataCadastro", "Descricao", "DoadorId", "Energia", "Especie", "FotoUrl", "Historia", "IdadeMeses", "Localizacao", "NecessidadesEspeciais", "Nome", "Personalidade", "Porte", "Raca", "Saude", "Status", "Vacinado", "Vermifugado" },
                values: new object[,]
                {
                    { 1, true, null, "Dócil", null, false, null, new DateTime(2026, 12, 11, 16, 9, 46, 426, DateTimeKind.Unspecified).AddTicks(5670), "Teste filtros adoção", 6, "baixo", "cachorro", "https://localhost:7032/api/Pets/imagens/02effe7040844c309e873f0d4e4b238f.jpg", null, 24, "Porto Alegre", null, "Thor Filtro Teste", "Calmo", "pequeno", "Dachshund", null, "adotado", true, true },
                    { 2, true, null, null, null, true, null, new DateTime(2026, 12, 11, 17, 3, 39, 538, DateTimeKind.Unspecified).AddTicks(1000), "Ela é ativa e apegada", 6, "medio", "gato", "https://localhost:7032/api/Pets/imagens/760e331556514c8f9c9ae4fa2e31343d.webp", null, 14, "Salvador", "Nenhuma", "Milica", "Brincalhão, Dócil, Ativo, Fiel", "medio", "Laranja", null, "adotado", true, true },
                    { 3, true, null, null, null, false, null, new DateTime(2026, 12, 11, 17, 32, 40, 253, DateTimeKind.Unspecified).AddTicks(1310), "Cao cadastrado para o fluxo de adocao. Aguarda aprovacao do mediador.", 6, "alto", "cachorro", "https://localhost:7032/api/Pets/imagens/22104cc1229b4786a2a896c2508fd949.jpg", null, 36, "Sao Paulo", null, "Nina Adocao Teste", "Brincalhao, sociavel e ativo", "medio", "Welsh Corgi Pembroke", null, "adotado", false, false },
                    { 4, true, null, null, null, false, null, new DateTime(2026, 12, 14, 13, 26, 48, 501, DateTimeKind.Unspecified).AddTicks(420), "Adoravel e com energia de sobra", 6, "alto", "cachorro", "https://localhost:7032/api/Pets/imagens/9716356e31f444dcab072758a87f33d7.webp", null, 3, "Simões Filhos", null, "Marcelinho", "Eletrico", "pequeno", "Dogman", null, "adotado", false, false },
                    { 5, false, null, null, null, false, null, new DateTime(2026, 12, 15, 11, 29, 28, 341, DateTimeKind.Unspecified).AddTicks(8060), "Brincalhão e humilde", 6, "baixo", "cachorro", "https://localhost:7032/api/Pets/imagens/6cca37d601484795b2917529457f7d3f.jpg", null, 2, "Mato-Grosso", null, "Cacau", "Amoroso", "pequeno", "Pastor Alemão", null, "disponivel", false, false },
                    { 11, false, null, null, null, false, "tp-catalogo:cachorro:MKcOaZZgKR", new DateTime(2026, 12, 15, 14, 8, 39, 484, DateTimeKind.Unspecified).AddTicks(1160), "Expectativa de vida da raça: 12-15.", 6, "medio", "cachorro", "https://cdn4.thedogapi.com/optimized/MKcOaZZgKR.jpg", null, 0, null, null, "East Siberian Laika", "independente, alerta, inteligente, corajoso, leal, focado no trabalho", "medio", "East Siberian Laika", null, "disponivel", false, false },
                    { 12, false, null, null, null, false, "tp-catalogo:cachorro:CquQ40nBBE", new DateTime(2026, 12, 15, 14, 8, 39, 484, DateTimeKind.Unspecified).AddTicks(1130), "", 6, "medio", "cachorro", "https://cdn4.thedogapi.com/optimized/CquQ40nBBE.jpg", null, 0, null, null, "Alpine Mastiff", "unknown - breed extinct since mid-1800s", "medio", "Alpine Mastiff", null, "disponivel", false, false },
                    { 18, true, null, null, null, false, "tp-catalogo:cachorro:GZbsnFkqD", new DateTime(2026, 12, 15, 14, 9, 36, 541, DateTimeKind.Unspecified).AddTicks(9890), "", 6, "medio", "cachorro", "https://cdn2.thedogapi.com/images/GZbsnFkqD.jpg", null, 0, null, null, "Shiba Inu", "alerta, confiante, inteligente, independente, leal, corajoso", "medio", "Shiba Inu", null, "adotado", false, false },
                    { 19, false, null, null, null, false, "tp-catalogo:cachorro:BtMPhXN9d", new DateTime(2026, 12, 15, 14, 9, 39, 84, DateTimeKind.Unspecified).AddTicks(5640), "Expectativa de vida da raça: 12-13.", 6, "medio", "cachorro", "https://cdn2.thedogapi.com/images/BtMPhXN9d.jpg", null, 0, null, null, "Bull Terrier", "brincalhão, corajoso, enérgico, leal, travesso", "medio", "Bull Terrier", null, "disponivel", false, false },
                    { 20, false, null, null, null, false, "tp-catalogo:cachorro:jwJk8jyWx5", new DateTime(2026, 12, 15, 14, 9, 39, 636, DateTimeKind.Unspecified).AddTicks(1140), "Expectativa de vida da raça: 12-14.", 6, "medio", "cachorro", "https://cdn4.thedogapi.com/optimized/jwJk8jyWx5.jpg", null, 0, null, null, "Braque Saint-Germain", "gentil, inteligente, afetuoso, gosta de agradar, leal", "medio", "Braque Saint-Germain", null, "disponivel", false, false },
                    { 21, false, null, null, null, false, "tp-catalogo:cachorro:61HAAlrXzC", new DateTime(2026, 12, 15, 14, 9, 41, 596, DateTimeKind.Unspecified).AddTicks(4300), "", 6, "medio", "cachorro", "https://cdn4.thedogapi.com/optimized/61HAAlrXzC.jpg", null, 0, null, null, "Manchester Terrier", "alerta, inteligente, leal, enérgico, spirited, independente", "medio", "Manchester Terrier", null, "disponivel", false, false },
                    { 22, false, null, null, null, false, "tp-catalogo:cachorro:HkC31gcNm", new DateTime(2026, 12, 15, 14, 9, 43, 430, DateTimeKind.Unspecified).AddTicks(8780), "Expectativa de vida da raça: 12-16.", 6, "medio", "cachorro", "https://cdn2.thedogapi.com/images/HkC31gcNm_1280.png", null, 0, null, null, "American Pit Bull Terrier", "confiante, inteligente, leal, afetuoso, gosta de agradar, enérgico", "medio", "American Pit Bull Terrier", null, "disponivel", false, false },
                    { 23, false, null, null, null, false, "tp-catalogo:cachorro:ihTQ9wvul", new DateTime(2026, 12, 15, 14, 9, 44, 93, DateTimeKind.Unspecified).AddTicks(3800), "Expectativa de vida da raça: 8-10.", 6, "medio", "cachorro", "https://cdn2.thedogapi.com/images/ihTQ9wvul.jpg", null, 0, null, null, "Saint Bernard", "gentil, amigável, calmo, paciente, leal, protetor", "medio", "Saint Bernard", null, "disponivel", false, false },
                    { 24, false, null, null, null, false, "tp-catalogo:gato:5txKBK89Y", new DateTime(2026, 12, 16, 11, 59, 57, 556, DateTimeKind.Unspecified).AddTicks(8350), "Expectativa de vida da raça: 11-14.", 6, "medio", "gato", "https://cdn2.thecatapi.com/images/5txKBK89Y.jpg", null, 0, null, null, "Scottish Fold", "afetuoso, inteligente, leal, brincalhão, sociável, doce, carinhoso, gentil", "medio", "Scottish Fold", null, "disponivel", false, false },
                    { 25, false, null, null, null, false, "tp-catalogo:gato:-ZBBqoWNQ", new DateTime(2026, 12, 16, 11, 59, 58, 703, DateTimeKind.Unspecified).AddTicks(5870), "Expectativa de vida da raça: 14-16.", 6, "medio", "gato", "https://cdn2.thecatapi.com/images/-ZBBqoWNQ.jpg", null, 0, null, null, "Norwegian Forest Cat", "doce, ativo, inteligente, sociável, brincalhão, vivaz, curioso, independente", "medio", "Norwegian Forest Cat", null, "disponivel", false, false }
                });

            migrationBuilder.InsertData(
                table: "SolicitacoesAdocao",
                columns: new[] { "Id", "AdotanteId", "DataAvaliacao", "DataSolicitacao", "MediadorId", "Motivacao", "Observacao", "PetId", "Status" },
                values: new object[,]
                {
                    { 1, 5, new DateTime(2026, 12, 11, 16, 53, 10, 351, DateTimeKind.Unspecified).AddTicks(8210), new DateTime(2026, 12, 11, 16, 52, 25, 425, DateTimeKind.Unspecified).AddTicks(3620), 3, "Solicitação de adoção via Painel Adotante", null, 1, "aprovada" },
                    { 2, 5, new DateTime(2026, 12, 11, 17, 7, 41, 102, DateTimeKind.Unspecified).AddTicks(2640), new DateTime(2026, 12, 11, 17, 7, 20, 589, DateTimeKind.Unspecified).AddTicks(5040), 3, "Solicitação de adoção via Painel Adotante", null, 2, "aprovada" },
                    { 3, 5, new DateTime(2026, 12, 11, 18, 25, 48, 429, DateTimeKind.Unspecified).AddTicks(1830), new DateTime(2026, 12, 11, 18, 18, 49, 102, DateTimeKind.Unspecified).AddTicks(8960), 3, "Solicitação de adoção via Painel Adotante", null, 3, "aprovada" },
                    { 4, 5, new DateTime(2026, 12, 14, 13, 30, 28, 635, DateTimeKind.Unspecified).AddTicks(9270), new DateTime(2026, 12, 14, 13, 30, 1, 139, DateTimeKind.Unspecified).AddTicks(5290), 3, "Pois ira me fazer feliz", null, 4, "aprovada" },
                    { 6, 5, new DateTime(2026, 12, 16, 12, 2, 27, 525, DateTimeKind.Unspecified).AddTicks(3560), new DateTime(2026, 12, 16, 12, 1, 29, 342, DateTimeKind.Unspecified).AddTicks(4500), 3, "por que eu me sinto solitaio e preciso de companhia", null, 18, "aprovada" }
                });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DeleteData(
                table: "Pets",
                keyColumn: "Id",
                keyValue: 5);

            migrationBuilder.DeleteData(
                table: "Pets",
                keyColumn: "Id",
                keyValue: 11);

            migrationBuilder.DeleteData(
                table: "Pets",
                keyColumn: "Id",
                keyValue: 12);

            migrationBuilder.DeleteData(
                table: "Pets",
                keyColumn: "Id",
                keyValue: 19);

            migrationBuilder.DeleteData(
                table: "Pets",
                keyColumn: "Id",
                keyValue: 20);

            migrationBuilder.DeleteData(
                table: "Pets",
                keyColumn: "Id",
                keyValue: 21);

            migrationBuilder.DeleteData(
                table: "Pets",
                keyColumn: "Id",
                keyValue: 22);

            migrationBuilder.DeleteData(
                table: "Pets",
                keyColumn: "Id",
                keyValue: 23);

            migrationBuilder.DeleteData(
                table: "Pets",
                keyColumn: "Id",
                keyValue: 24);

            migrationBuilder.DeleteData(
                table: "Pets",
                keyColumn: "Id",
                keyValue: 25);

            migrationBuilder.DeleteData(
                table: "SolicitacoesAdocao",
                keyColumn: "Id",
                keyValue: 1);

            migrationBuilder.DeleteData(
                table: "SolicitacoesAdocao",
                keyColumn: "Id",
                keyValue: 2);

            migrationBuilder.DeleteData(
                table: "SolicitacoesAdocao",
                keyColumn: "Id",
                keyValue: 3);

            migrationBuilder.DeleteData(
                table: "SolicitacoesAdocao",
                keyColumn: "Id",
                keyValue: 4);

            migrationBuilder.DeleteData(
                table: "SolicitacoesAdocao",
                keyColumn: "Id",
                keyValue: 6);

            migrationBuilder.DeleteData(
                table: "Usuarios",
                keyColumn: "Id",
                keyValue: 1);

            migrationBuilder.DeleteData(
                table: "Usuarios",
                keyColumn: "Id",
                keyValue: 2);

            migrationBuilder.DeleteData(
                table: "Usuarios",
                keyColumn: "Id",
                keyValue: 4);

            migrationBuilder.DeleteData(
                table: "Usuarios",
                keyColumn: "Id",
                keyValue: 7);

            migrationBuilder.DeleteData(
                table: "Pets",
                keyColumn: "Id",
                keyValue: 1);

            migrationBuilder.DeleteData(
                table: "Pets",
                keyColumn: "Id",
                keyValue: 2);

            migrationBuilder.DeleteData(
                table: "Pets",
                keyColumn: "Id",
                keyValue: 3);

            migrationBuilder.DeleteData(
                table: "Pets",
                keyColumn: "Id",
                keyValue: 4);

            migrationBuilder.DeleteData(
                table: "Pets",
                keyColumn: "Id",
                keyValue: 18);

            migrationBuilder.DeleteData(
                table: "Usuarios",
                keyColumn: "Id",
                keyValue: 3);

            migrationBuilder.DeleteData(
                table: "Usuarios",
                keyColumn: "Id",
                keyValue: 5);

            migrationBuilder.DeleteData(
                table: "Usuarios",
                keyColumn: "Id",
                keyValue: 6);
        }
    }
}
