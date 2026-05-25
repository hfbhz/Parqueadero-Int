using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ParqueaderoInteligente.Infrastructure.Migrations;

/// <inheritdoc />
public partial class AddLprModule : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "Cameras",
            columns: table => new
            {
                Id = table.Column<int>(type: "int", nullable: false)
                    .Annotation("SqlServer:Identity", "1, 1"),
                Nombre = table.Column<string>(type: "nvarchar(80)", maxLength: 80, nullable: false),
                Tipo = table.Column<int>(type: "int", nullable: false),
                Url = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                RtspUrl = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                Ubicacion = table.Column<string>(type: "nvarchar(120)", maxLength: 120, nullable: false),
                Activa = table.Column<bool>(type: "bit", nullable: false),
                EsPredeterminada = table.Column<bool>(type: "bit", nullable: false),
                Estado = table.Column<int>(type: "int", nullable: false),
                ModoOperacion = table.Column<int>(type: "int", nullable: false),
                FechaCreacion = table.Column<DateTime>(type: "datetime2", nullable: false),
                UltimaConexion = table.Column<DateTime>(type: "datetime2", nullable: true)
            },
            constraints: table => table.PrimaryKey("PK_Cameras", x => x.Id));

        migrationBuilder.CreateTable(
            name: "PlateDetections",
            columns: table => new
            {
                Id = table.Column<int>(type: "int", nullable: false)
                    .Annotation("SqlServer:Identity", "1, 1"),
                PlacaDetectada = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: false),
                Confianza = table.Column<decimal>(type: "decimal(5,4)", precision: 5, scale: 4, nullable: false),
                TipoOperacion = table.Column<int>(type: "int", nullable: false),
                CameraId = table.Column<int>(type: "int", nullable: false),
                UsuarioId = table.Column<string>(type: "nvarchar(450)", nullable: true),
                VehiculoId = table.Column<int>(type: "int", nullable: true),
                ParqueoId = table.Column<int>(type: "int", nullable: true),
                Exitoso = table.Column<bool>(type: "bit", nullable: false),
                Mensaje = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                TiempoProcesoMs = table.Column<int>(type: "int", nullable: false),
                Fecha = table.Column<DateTime>(type: "datetime2", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_PlateDetections", x => x.Id);
                table.ForeignKey(
                    name: "FK_PlateDetections_AspNetUsers_UsuarioId",
                    column: x => x.UsuarioId,
                    principalTable: "AspNetUsers",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.SetNull);
                table.ForeignKey(
                    name: "FK_PlateDetections_Cameras_CameraId",
                    column: x => x.CameraId,
                    principalTable: "Cameras",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "FK_PlateDetections_Parqueos_ParqueoId",
                    column: x => x.ParqueoId,
                    principalTable: "Parqueos",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.SetNull);
                table.ForeignKey(
                    name: "FK_PlateDetections_Vehiculos_VehiculoId",
                    column: x => x.VehiculoId,
                    principalTable: "Vehiculos",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.SetNull);
            });

        migrationBuilder.CreateTable(
            name: "LprLogs",
            columns: table => new
            {
                Id = table.Column<int>(type: "int", nullable: false)
                    .Annotation("SqlServer:Identity", "1, 1"),
                PlateDetectionId = table.Column<int>(type: "int", nullable: true),
                CameraId = table.Column<int>(type: "int", nullable: true),
                Nivel = table.Column<int>(type: "int", nullable: false),
                Mensaje = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: false),
                Detalle = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: true),
                Fecha = table.Column<DateTime>(type: "datetime2", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_LprLogs", x => x.Id);
                table.ForeignKey(
                    name: "FK_LprLogs_Cameras_CameraId",
                    column: x => x.CameraId,
                    principalTable: "Cameras",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.SetNull);
                table.ForeignKey(
                    name: "FK_LprLogs_PlateDetections_PlateDetectionId",
                    column: x => x.PlateDetectionId,
                    principalTable: "PlateDetections",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.SetNull);
            });

        migrationBuilder.CreateTable(
            name: "PlateImages",
            columns: table => new
            {
                Id = table.Column<int>(type: "int", nullable: false)
                    .Annotation("SqlServer:Identity", "1, 1"),
                PlateDetectionId = table.Column<int>(type: "int", nullable: false),
                RutaImagen = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: false),
                RutaRecorte = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: true),
                EsOriginal = table.Column<bool>(type: "bit", nullable: false),
                Fecha = table.Column<DateTime>(type: "datetime2", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_PlateImages", x => x.Id);
                table.ForeignKey(
                    name: "FK_PlateImages_PlateDetections_PlateDetectionId",
                    column: x => x.PlateDetectionId,
                    principalTable: "PlateDetections",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateIndex(name: "IX_LprLogs_CameraId", table: "LprLogs", column: "CameraId");
        migrationBuilder.CreateIndex(name: "IX_LprLogs_PlateDetectionId", table: "LprLogs", column: "PlateDetectionId");
        migrationBuilder.CreateIndex(name: "IX_PlateDetections_CameraId", table: "PlateDetections", column: "CameraId");
        migrationBuilder.CreateIndex(name: "IX_PlateDetections_Fecha", table: "PlateDetections", column: "Fecha");
        migrationBuilder.CreateIndex(name: "IX_PlateDetections_ParqueoId", table: "PlateDetections", column: "ParqueoId");
        migrationBuilder.CreateIndex(name: "IX_PlateDetections_PlacaDetectada", table: "PlateDetections", column: "PlacaDetectada");
        migrationBuilder.CreateIndex(name: "IX_PlateDetections_UsuarioId", table: "PlateDetections", column: "UsuarioId");
        migrationBuilder.CreateIndex(name: "IX_PlateDetections_VehiculoId", table: "PlateDetections", column: "VehiculoId");
        migrationBuilder.CreateIndex(name: "IX_PlateImages_PlateDetectionId", table: "PlateImages", column: "PlateDetectionId");
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(name: "LprLogs");
        migrationBuilder.DropTable(name: "PlateImages");
        migrationBuilder.DropTable(name: "PlateDetections");
        migrationBuilder.DropTable(name: "Cameras");
    }
}
