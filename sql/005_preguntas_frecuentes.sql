-- 005_preguntas_frecuentes.sql
-- Tabla de preguntas frecuentes del asistente (respuestas fijas, sin IA).
-- Ejecutado en BaseDatos_tfg el 26/12/2026 (Editor de consultas de Azure).

CREATE TABLE PreguntasFrecuentes (
    Id INT IDENTITY(1,1) PRIMARY KEY,
    Pregunta NVARCHAR(300) NOT NULL,
    Respuesta NVARCHAR(2000) NOT NULL,
    Categoria NVARCHAR(100) NOT NULL,
    Rol NVARCHAR(20) NOT NULL CONSTRAINT DF_Faq_Rol DEFAULT 'todos',
    Orden INT NOT NULL CONSTRAINT DF_Faq_Orden DEFAULT 0,
    Activa BIT NOT NULL CONSTRAINT DF_Faq_Activa DEFAULT 1,
    CONSTRAINT CK_Faq_Rol CHECK (Rol IN ('alumno', 'ofertante', 'todos'))
);

-- Comprobación
SELECT COLUMN_NAME, DATA_TYPE, CHARACTER_MAXIMUM_LENGTH, IS_NULLABLE
FROM INFORMATION_SCHEMA.COLUMNS
WHERE TABLE_NAME = 'PreguntasFrecuentes';
