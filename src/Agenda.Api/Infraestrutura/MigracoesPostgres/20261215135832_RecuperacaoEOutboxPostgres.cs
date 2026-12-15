using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Agenda.Api.Infraestrutura.MigracoesPostgres
{
    /// <inheritdoc />
    public partial class RecuperacaoEOutboxPostgres : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "EmailsPendentes",
                schema: "agenda",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    Conteudo = table.Column<string>(type: "text", nullable: true),
                    ExpiraEm = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    ProximaTentativa = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    RegistroId = table.Column<long>(type: "bigint", nullable: true),
                    Tentativas = table.Column<int>(type: "integer", nullable: false),
                    Publicado = table.Column<bool>(type: "boolean", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_EmailsPendentes", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Recuperacoes",
                schema: "agenda",
                columns: table => new
                {
                    Hash = table.Column<string>(type: "text", nullable: false),
                    UsuarioId = table.Column<string>(type: "text", nullable: false),
                    Carimbo = table.Column<string>(type: "text", nullable: false),
                    ExpiraEm = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    Consumido = table.Column<bool>(type: "boolean", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Recuperacoes", x => x.Hash);
                });

            migrationBuilder.CreateIndex(
                name: "IX_EmailsPendentes_Publicado_ProximaTentativa",
                schema: "agenda",
                table: "EmailsPendentes",
                columns: new[] { "Publicado", "ProximaTentativa" });

            migrationBuilder.CreateIndex(
                name: "IX_Recuperacoes_UsuarioId_ExpiraEm",
                schema: "agenda",
                table: "Recuperacoes",
                columns: new[] { "UsuarioId", "ExpiraEm" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "EmailsPendentes",
                schema: "agenda");

            migrationBuilder.DropTable(
                name: "Recuperacoes",
                schema: "agenda");
        }
    }
}
