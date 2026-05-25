using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ParqueaderoInteligente.Infrastructure.Migrations;

public partial class AddMapaElementos : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "ElementosMapa",
            columns: table => new
            {
                Id = table.Column<int>(type: "int", nullable: false)
                    .Annotation("SqlServer:Identity", "1, 1"),
                Tipo = table.Column<int>(type: "int", nullable: false),
                Etiqueta = table.Column<string>(type: "nvarchar(80)", maxLength: 80, nullable: false),
                PosicionX = table.Column<int>(type: "int", nullable: false),
                PosicionY = table.Column<int>(type: "int", nullable: false),
                Ancho = table.Column<int>(type: "int", nullable: false),
                Alto = table.Column<int>(type: "int", nullable: false),
                Capa = table.Column<int>(type: "int", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_ElementosMapa", x => x.Id);
            });
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(name: "ElementosMapa");
    }
}
