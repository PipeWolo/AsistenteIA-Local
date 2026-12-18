using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AsistenteIA.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class InicialFuentesDeDatos : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "FuentesDeDatos",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Nombre = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    Motor = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    ConnectionStringEncriptado = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    EsquemaCacheado = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    FechaUltimaSincronizacion = table.Column<DateTime>(type: "datetime2", nullable: true),
                    Activo = table.Column<bool>(type: "bit", nullable: false),
                    FechaCreacion = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_FuentesDeDatos", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "FuenteDeDatosDepartamentos",
                columns: table => new
                {
                    FuenteDeDatosId = table.Column<int>(type: "int", nullable: false),
                    DepartamentoId = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_FuenteDeDatosDepartamentos", x => new { x.FuenteDeDatosId, x.DepartamentoId });
                    table.ForeignKey(
                        name: "FK_FuenteDeDatosDepartamentos_Departamentos_DepartamentoId",
                        column: x => x.DepartamentoId,
                        principalTable: "Departamentos",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_FuenteDeDatosDepartamentos_FuentesDeDatos_FuenteDeDatosId",
                        column: x => x.FuenteDeDatosId,
                        principalTable: "FuentesDeDatos",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_FuenteDeDatosDepartamentos_DepartamentoId",
                table: "FuenteDeDatosDepartamentos",
                column: "DepartamentoId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "FuenteDeDatosDepartamentos");

            migrationBuilder.DropTable(
                name: "FuentesDeDatos");
        }
    }
}
