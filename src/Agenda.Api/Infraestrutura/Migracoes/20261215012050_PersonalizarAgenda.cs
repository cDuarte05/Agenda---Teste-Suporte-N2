using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Agenda.Api.Infraestrutura.Migracoes
{
    /// <inheritdoc />
    public partial class PersonalizarAgenda : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "PapelDeParede",
                table: "PerfisDaAgenda",
                type: "TEXT",
                nullable: false,
                defaultValue: "padrao");

            migrationBuilder.AddColumn<string>(
                name: "Tema",
                table: "PerfisDaAgenda",
                type: "TEXT",
                nullable: false,
                defaultValue: "claro");

            migrationBuilder.CreateTable(
                name: "Midias",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "TEXT", nullable: false),
                    UsuarioId = table.Column<string>(type: "TEXT", nullable: false),
                    ContatoId = table.Column<Guid>(type: "TEXT", nullable: true),
                    Finalidade = table.Column<string>(type: "TEXT", nullable: false),
                    Tipo = table.Column<string>(type: "TEXT", nullable: false),
                    Dados = table.Column<byte[]>(type: "BLOB", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Midias", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Midias_AspNetUsers_UsuarioId",
                        column: x => x.UsuarioId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_Midias_Contatos_ContatoId",
                        column: x => x.ContatoId,
                        principalTable: "Contatos",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Midias_ContatoId",
                table: "Midias",
                column: "ContatoId");

            migrationBuilder.CreateIndex(
                name: "IX_Midias_UsuarioId_Finalidade_ContatoId",
                table: "Midias",
                columns: new[] { "UsuarioId", "Finalidade", "ContatoId" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "Midias");

            migrationBuilder.DropColumn(
                name: "PapelDeParede",
                table: "PerfisDaAgenda");

            migrationBuilder.DropColumn(
                name: "Tema",
                table: "PerfisDaAgenda");
        }
    }
}
