using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ParqueaderoInteligente.Infrastructure.Migrations;

public partial class FixEspacioNumeroIndexActivo : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropIndex(
            name: "IX_Espacios_Numero",
            table: "Espacios");

        migrationBuilder.CreateIndex(
            name: "IX_Espacios_Numero_Activos",
            table: "Espacios",
            column: "Numero",
            unique: true,
            filter: "[Activo] = 1");
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropIndex(
            name: "IX_Espacios_Numero_Activos",
            table: "Espacios");

        migrationBuilder.CreateIndex(
            name: "IX_Espacios_Numero",
            table: "Espacios",
            column: "Numero",
            unique: true);
    }
}
