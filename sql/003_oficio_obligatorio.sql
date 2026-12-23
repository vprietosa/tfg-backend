-- 003_oficio_obligatorio.sql
-- Hace obligatorio el oficio de cada práctica.
-- Ejecutado en BaseDatos_tfg el 23/12/2026 (Editor de consultas de Azure, en dos pasos y sin comentarios).
-- Se quitan antes el índice y la clave foránea porque SQL Server no permite cambiar la columna mientras dependen de ella.

-- Paso A
DROP INDEX IX_Practicas_OficioId ON Practicas;
ALTER TABLE Practicas DROP CONSTRAINT FK_Practicas_Oficios;
ALTER TABLE Practicas ALTER COLUMN OficioId INT NOT NULL;

-- Paso B
ALTER TABLE Practicas ADD CONSTRAINT FK_Practicas_Oficios FOREIGN KEY (OficioId) REFERENCES Oficios(Id);
CREATE INDEX IX_Practicas_OficioId ON Practicas(OficioId);
SELECT COUNT(*) AS SinOficio FROM Practicas WHERE OficioId IS NULL;   -- resultado: 0
