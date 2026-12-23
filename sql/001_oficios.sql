-- 001_oficios.sql
-- Tabla de oficios y relación de cada práctica con su oficio.
-- Ejecutado en BaseDatos_tfg el 23/12/2026 (Editor de consultas de Azure, en dos ejecuciones).

-- Ejecución 1
CREATE TABLE Oficios (
    Id          INT IDENTITY(1,1) PRIMARY KEY,
    Nombre      NVARCHAR(100) NOT NULL,
    Descripcion NVARCHAR(500) NULL,
    CONSTRAINT UQ_Oficios_Nombre UNIQUE (Nombre)
);

INSERT INTO Oficios (Nombre) VALUES
 (N'Agricultura'), (N'Albañilería'), (N'Cantería y piedra natural'),
 (N'Carpintería'), (N'Cerámica'), (N'Climatización'), (N'Electricidad'),
 (N'Fontanería'), (N'Ganadería'), (N'Herrería'), (N'Mantenimiento industrial'),
 (N'Maquinaria agrícola'), (N'Mecánica de vehículos'),
 (N'Panadería y pastelería'), (N'Restauración'), (N'Soldadura');

ALTER TABLE Practicas
    ADD OficioId INT NULL
    CONSTRAINT FK_Practicas_Oficios REFERENCES Oficios(Id);

-- Ejecución 2
CREATE INDEX IX_Practicas_OficioId ON Practicas(OficioId);
