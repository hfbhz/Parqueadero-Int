-- Ejecutar si dotnet ef database update no aplica la migración AddLprModule
-- Base de datos: ParqueaderoInteligente (LocalDB)

IF NOT EXISTS (SELECT 1 FROM INFORMATION_SCHEMA.TABLES WHERE TABLE_NAME = 'Cameras')
BEGIN
    CREATE TABLE [Cameras] (
        [Id] int NOT NULL IDENTITY,
        [Nombre] nvarchar(80) NOT NULL,
        [Tipo] int NOT NULL,
        [Url] nvarchar(500) NULL,
        [RtspUrl] nvarchar(500) NULL,
        [Ubicacion] nvarchar(120) NOT NULL,
        [Activa] bit NOT NULL,
        [EsPredeterminada] bit NOT NULL,
        [Estado] int NOT NULL,
        [ModoOperacion] int NOT NULL,
        [FechaCreacion] datetime2 NOT NULL,
        [UltimaConexion] datetime2 NULL,
        CONSTRAINT [PK_Cameras] PRIMARY KEY ([Id])
    );
END
GO

IF NOT EXISTS (SELECT 1 FROM INFORMATION_SCHEMA.TABLES WHERE TABLE_NAME = 'PlateDetections')
BEGIN
    CREATE TABLE [PlateDetections] (
        [Id] int NOT NULL IDENTITY,
        [PlacaDetectada] nvarchar(10) NOT NULL,
        [Confianza] decimal(5,4) NOT NULL,
        [TipoOperacion] int NOT NULL,
        [CameraId] int NOT NULL,
        [UsuarioId] nvarchar(450) NULL,
        [VehiculoId] int NULL,
        [ParqueoId] int NULL,
        [Exitoso] bit NOT NULL,
        [Mensaje] nvarchar(500) NULL,
        [TiempoProcesoMs] int NOT NULL,
        [Fecha] datetime2 NOT NULL,
        CONSTRAINT [PK_PlateDetections] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_PlateDetections_AspNetUsers_UsuarioId] FOREIGN KEY ([UsuarioId]) REFERENCES [AspNetUsers] ([Id]) ON DELETE SET NULL,
        CONSTRAINT [FK_PlateDetections_Cameras_CameraId] FOREIGN KEY ([CameraId]) REFERENCES [Cameras] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_PlateDetections_Parqueos_ParqueoId] FOREIGN KEY ([ParqueoId]) REFERENCES [Parqueos] ([Id]) ON DELETE SET NULL,
        CONSTRAINT [FK_PlateDetections_Vehiculos_VehiculoId] FOREIGN KEY ([VehiculoId]) REFERENCES [Vehiculos] ([Id]) ON DELETE SET NULL
    );
    CREATE INDEX [IX_PlateDetections_CameraId] ON [PlateDetections] ([CameraId]);
    CREATE INDEX [IX_PlateDetections_Fecha] ON [PlateDetections] ([Fecha]);
    CREATE INDEX [IX_PlateDetections_ParqueoId] ON [PlateDetections] ([ParqueoId]);
    CREATE INDEX [IX_PlateDetections_PlacaDetectada] ON [PlateDetections] ([PlacaDetectada]);
    CREATE INDEX [IX_PlateDetections_UsuarioId] ON [PlateDetections] ([UsuarioId]);
    CREATE INDEX [IX_PlateDetections_VehiculoId] ON [PlateDetections] ([VehiculoId]);
END
GO

IF NOT EXISTS (SELECT 1 FROM INFORMATION_SCHEMA.TABLES WHERE TABLE_NAME = 'PlateImages')
BEGIN
    CREATE TABLE [PlateImages] (
        [Id] int NOT NULL IDENTITY,
        [PlateDetectionId] int NOT NULL,
        [RutaImagen] nvarchar(300) NOT NULL,
        [RutaRecorte] nvarchar(300) NULL,
        [EsOriginal] bit NOT NULL,
        [Fecha] datetime2 NOT NULL,
        CONSTRAINT [PK_PlateImages] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_PlateImages_PlateDetections_PlateDetectionId] FOREIGN KEY ([PlateDetectionId]) REFERENCES [PlateDetections] ([Id]) ON DELETE CASCADE
    );
    CREATE INDEX [IX_PlateImages_PlateDetectionId] ON [PlateImages] ([PlateDetectionId]);
END
GO

IF NOT EXISTS (SELECT 1 FROM INFORMATION_SCHEMA.TABLES WHERE TABLE_NAME = 'LprLogs')
BEGIN
    CREATE TABLE [LprLogs] (
        [Id] int NOT NULL IDENTITY,
        [PlateDetectionId] int NULL,
        [CameraId] int NULL,
        [Nivel] int NOT NULL,
        [Mensaje] nvarchar(300) NOT NULL,
        [Detalle] nvarchar(2000) NULL,
        [Fecha] datetime2 NOT NULL,
        CONSTRAINT [PK_LprLogs] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_LprLogs_Cameras_CameraId] FOREIGN KEY ([CameraId]) REFERENCES [Cameras] ([Id]) ON DELETE SET NULL,
        CONSTRAINT [FK_LprLogs_PlateDetections_PlateDetectionId] FOREIGN KEY ([PlateDetectionId]) REFERENCES [PlateDetections] ([Id]) ON DELETE SET NULL
    );
    CREATE INDEX [IX_LprLogs_CameraId] ON [LprLogs] ([CameraId]);
    CREATE INDEX [IX_LprLogs_PlateDetectionId] ON [LprLogs] ([PlateDetectionId]);
END
GO

IF NOT EXISTS (SELECT 1 FROM [__EFMigrationsHistory] WHERE [MigrationId] = N'20260524153000_AddLprModule')
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion]) VALUES (N'20260524153000_AddLprModule', N'8.0.11');
END
GO
