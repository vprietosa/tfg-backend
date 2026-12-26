-- 004_video_presentacion.sql
-- Columna para la URL del vídeo de presentación de empresas y autónomos.
-- Ejecutado en BaseDatos_tfg el 24/12/2026 (Editor de consultas de Azure).
-- El vídeo se guarda en el contenedor privado "videos" de oficiosenvivostorage; aquí solo se guarda su URL base (sin SAS).

ALTER TABLE Empresas ADD VideoUrl NVARCHAR(500) NULL;
ALTER TABLE Autonomos ADD VideoUrl NVARCHAR(500) NULL;

SELECT TABLE_NAME, COLUMN_NAME, DATA_TYPE, CHARACTER_MAXIMUM_LENGTH, IS_NULLABLE
FROM INFORMATION_SCHEMA.COLUMNS WHERE COLUMN_NAME = 'VideoUrl';   -- resultado: 2 filas (Autonomos, Empresas)
