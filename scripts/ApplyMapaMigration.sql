IF NOT EXISTS (SELECT 1 FROM sys.tables WHERE name = 'ElementosMapa')
BEGIN
    CREATE TABLE ElementosMapa (
        Id int IDENTITY(1,1) NOT NULL PRIMARY KEY,
        Tipo int NOT NULL,
        Etiqueta nvarchar(80) NOT NULL,
        PosicionX int NOT NULL,
        PosicionY int NOT NULL,
        Ancho int NOT NULL,
        Alto int NOT NULL,
        Capa int NOT NULL
    );
END

IF NOT EXISTS (SELECT 1 FROM [__EFMigrationsHistory] WHERE MigrationId = N'20260524190000_AddMapaElementos')
    INSERT INTO [__EFMigrationsHistory] (MigrationId, ProductVersion) VALUES (N'20260524190000_AddMapaElementos', N'8.0.0');
