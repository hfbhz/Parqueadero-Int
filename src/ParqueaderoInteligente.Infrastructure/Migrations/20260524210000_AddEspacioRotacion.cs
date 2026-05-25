using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ParqueaderoInteligente.Infrastructure.Migrations;

public partial class AddEspacioRotacion : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<int>(
            name: "Rotacion",
            table: "Espacios",
            type: "int",
            nullable: false,
            defaultValue: 0);
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropColumn(name: "Rotacion", table: "Espacios");
    }
}
