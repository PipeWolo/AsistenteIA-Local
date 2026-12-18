using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AsistenteIA.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AnalisisCalidadDocumentos : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "Advertencias",
                table: "Documentos",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "CalidadDetectada",
                table: "Documentos",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "NombreSugerido",
                table: "Documentos",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ResumenGenerado",
                table: "Documentos",
                type: "nvarchar(max)",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "Advertencias",
                table: "Documentos");

            migrationBuilder.DropColumn(
                name: "CalidadDetectada",
                table: "Documentos");

            migrationBuilder.DropColumn(
                name: "NombreSugerido",
                table: "Documentos");

            migrationBuilder.DropColumn(
                name: "ResumenGenerado",
                table: "Documentos");
        }
    }
}
