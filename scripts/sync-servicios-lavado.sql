-- Sincroniza los 3 servicios de lavado oficiales (ejecutar si la app aún no reinició el seeder).
UPDATE ServiciosLavado SET Activo = 0 WHERE Nombre NOT IN (
    N'Lavado premium + aspirado',
    N'Lavado premium',
    N'Solo aspirada'
);

MERGE ServiciosLavado AS t
USING (VALUES
    (N'Lavado premium + aspirado', N'Lavado exterior premium con cera y aspirado express del interior.', 55000, 15),
    (N'Lavado premium', N'Lavado exterior premium con cera express.', 45000, 10),
    (N'Solo aspirada', N'Aspirado express del interior.', 15000, 5)
) AS s (Nombre, Descripcion, Precio, DuracionEstimadaMinutos)
ON t.Nombre = s.Nombre
WHEN MATCHED THEN
    UPDATE SET Descripcion = s.Descripcion, Precio = s.Precio,
               DuracionEstimadaMinutos = s.DuracionEstimadaMinutos, Activo = 1
WHEN NOT MATCHED THEN
    INSERT (Nombre, Descripcion, Precio, DuracionEstimadaMinutos, Activo)
    VALUES (s.Nombre, s.Descripcion, s.Precio, s.DuracionEstimadaMinutos, 1);

-- Tiempos hiper rápidos (lavadero express)
UPDATE ServiciosLavado SET DuracionEstimadaMinutos = 15, Descripcion = N'Lavado exterior premium con cera y aspirado express del interior.' WHERE Nombre = N'Lavado premium + aspirado';
UPDATE ServiciosLavado SET DuracionEstimadaMinutos = 10, Descripcion = N'Lavado exterior premium con cera express.' WHERE Nombre = N'Lavado premium';
UPDATE ServiciosLavado SET DuracionEstimadaMinutos = 5, Descripcion = N'Aspirado express del interior.' WHERE Nombre = N'Solo aspirada';
