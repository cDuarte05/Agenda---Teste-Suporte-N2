using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Agenda.Api.Infraestrutura.Migracoes
{
    /// <inheritdoc />
    public partial class CadastrarComVerificacaoEddi : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "PaisTelefone",
                table: "Contatos",
                type: "TEXT",
                nullable: false,
                defaultValue: "BR");

            migrationBuilder.Sql("UPDATE Contatos SET Telefone = substr(Telefone, 2) WHERE Telefone LIKE '+%'");

            migrationBuilder.CreateTable(
                name: "PerfisDaAgenda",
                columns: table => new
                {
                    UsuarioId = table.Column<string>(type: "TEXT", nullable: false),
                    Nome = table.Column<string>(type: "TEXT", nullable: false),
                    PaisTelefone = table.Column<string>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PerfisDaAgenda", x => x.UsuarioId);
                    table.ForeignKey(
                        name: "FK_PerfisDaAgenda_AspNetUsers_UsuarioId",
                        column: x => x.UsuarioId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "RegistrosPendentes",
                columns: table => new
                {
                    Id = table.Column<long>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    Email = table.Column<string>(type: "TEXT", nullable: false),
                    EmailNormalizado = table.Column<string>(type: "TEXT", nullable: false),
                    HashToken = table.Column<string>(type: "TEXT", nullable: false),
                    CriadoEm = table.Column<DateTime>(type: "TEXT", nullable: false),
                    ExpiraEm = table.Column<DateTime>(type: "TEXT", nullable: false),
                    Enviado = table.Column<bool>(type: "INTEGER", nullable: false),
                    HashAutorizacao = table.Column<string>(type: "TEXT", nullable: true),
                    AutorizacaoExpiraEm = table.Column<DateTime>(type: "TEXT", nullable: true),
                    Concluido = table.Column<bool>(type: "INTEGER", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_RegistrosPendentes", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_RegistrosPendentes_EmailNormalizado_Id",
                table: "RegistrosPendentes",
                columns: new[] { "EmailNormalizado", "Id" });

            migrationBuilder.CreateIndex(
                name: "IX_RegistrosPendentes_HashAutorizacao",
                table: "RegistrosPendentes",
                column: "HashAutorizacao",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_RegistrosPendentes_HashToken",
                table: "RegistrosPendentes",
                column: "HashToken",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("UPDATE Contatos SET Telefone = '+' || Telefone WHERE Telefone NOT LIKE '+%'");
            migrationBuilder.DropTable(
                name: "PerfisDaAgenda");

            migrationBuilder.DropTable(
                name: "RegistrosPendentes");

            migrationBuilder.DropColumn(
                name: "PaisTelefone",
                table: "Contatos");
        }
    }
}
