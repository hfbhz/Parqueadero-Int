-- Ejecutar si Perfil falla con "Invalid column name 'FotoUrl'"
IF COL_LENGTH('dbo.Vehiculos', 'FotoUrl') IS NULL
BEGIN
    ALTER TABLE [dbo].[Vehiculos] ADD [FotoUrl] nvarchar(300) NULL;
END
GO

IF NOT EXISTS (
    SELECT 1 FROM [dbo].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260524240000_AddVehiculoFotoUrl'
)
BEGIN
    INSERT INTO [dbo].[__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20260524240000_AddVehiculoFotoUrl', N'8.0.11');
END
GO
