using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ParqueaderoInteligente.Infrastructure.Migrations;

public partial class AddTipoMembresiaMesesLavado : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<int>(
            name: "DuracionMeses",
            table: "TiposMembresia",
            type: "int",
            nullable: false,
            defaultValue: 0);

        migrationBuilder.AddColumn<bool>(
            name: "LavadoGratisIncluido",
            table: "TiposMembresia",
            type: "bit",
            nullable: false,
            defaultValue: true);
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropColumn(
            name: "DuracionMeses",
            table: "TiposMembresia");

        migrationBuilder.DropColumn(
            name: "LavadoGratisIncluido",
            table: "TiposMembresia");
    }
}
