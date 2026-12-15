using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Agenda.Api.Infraestrutura.Migracoes
{
    /// <inheritdoc />
    public partial class RecuperacaoEOutbox : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "EmailsPendentes",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "TEXT", nullable: false),
                    Conteudo = table.Column<string>(type: "TEXT", nullable: true),
                    ExpiraEm = table.Column<DateTime>(type: "TEXT", nullable: false),
                    ProximaTentativa = table.Column<DateTime>(type: "TEXT", nullable: false),
                    RegistroId = table.Column<long>(type: "INTEGER", nullable: true),
                    Tentativas = table.Column<int>(type: "INTEGER", nullable: false),
                    Publicado = table.Column<bool>(type: "INTEGER", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_EmailsPendentes", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Recuperacoes",
                columns: table => new
                {
                    Hash = table.Column<string>(type: "TEXT", nullable: false),
                    UsuarioId = table.Column<string>(type: "TEXT", nullable: false),
                    Carimbo = table.Column<string>(type: "TEXT", nullable: false),
                    ExpiraEm = table.Column<DateTime>(type: "TEXT", nullable: false),
                    Consumido = table.Column<bool>(type: "INTEGER", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Recuperacoes", x => x.Hash);
                });

            migrationBuilder.CreateIndex(
                name: "IX_EmailsPendentes_Publicado_ProximaTentativa",
                table: "EmailsPendentes",
                columns: new[] { "Publicado", "ProximaTentativa" });

            migrationBuilder.CreateIndex(
                name: "IX_Recuperacoes_UsuarioId_ExpiraEm",
                table: "Recuperacoes",
                columns: new[] { "UsuarioId", "ExpiraEm" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "EmailsPendentes");

            migrationBuilder.DropTable(
                name: "Recuperacoes");
        }
    }
}
