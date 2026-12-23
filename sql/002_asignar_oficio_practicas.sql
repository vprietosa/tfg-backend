-- 002_asignar_oficio_practicas.sql
-- Asigna un oficio a las 37 prácticas existentes y corrige datos.
-- Ejecutado el 23/12/2026 en dos pasos y sin las líneas de comentario (el editor de Azure no ejecutaba el script con comentarios al inicio).
-- Se busca el oficio por nombre (no por Id) para no depender del orden de inserción.

UPDATE Oficios SET Nombre = N'Restauración de muebles' WHERE Nombre = N'Restauración';

UPDATE Practicas SET DescripcionPracticas = N'Elaboración de pan artesanal' WHERE Id = 1;

UPDATE p SET OficioId = o.Id FROM Practicas p JOIN Oficios o ON o.Nombre = N'Panadería y pastelería'   WHERE p.Id IN (1, 4, 5, 21);
UPDATE p SET OficioId = o.Id FROM Practicas p JOIN Oficios o ON o.Nombre = N'Mecánica de vehículos'    WHERE p.Id IN (2, 3, 7, 8, 20, 27);
UPDATE p SET OficioId = o.Id FROM Practicas p JOIN Oficios o ON o.Nombre = N'Electricidad'             WHERE p.Id IN (6, 22, 29, 32);
UPDATE p SET OficioId = o.Id FROM Practicas p JOIN Oficios o ON o.Nombre = N'Albañilería'              WHERE p.Id IN (9, 10, 25, 28, 36);
UPDATE p SET OficioId = o.Id FROM Practicas p JOIN Oficios o ON o.Nombre = N'Carpintería'              WHERE p.Id IN (11, 12, 23, 34);
UPDATE p SET OficioId = o.Id FROM Practicas p JOIN Oficios o ON o.Nombre = N'Fontanería'               WHERE p.Id IN (13, 30);
UPDATE p SET OficioId = o.Id FROM Practicas p JOIN Oficios o ON o.Nombre = N'Soldadura'                WHERE p.Id IN (14, 15, 24);
UPDATE p SET OficioId = o.Id FROM Practicas p JOIN Oficios o ON o.Nombre = N'Agricultura'              WHERE p.Id IN (16, 35);
UPDATE p SET OficioId = o.Id FROM Practicas p JOIN Oficios o ON o.Nombre = N'Maquinaria agrícola'      WHERE p.Id IN (17);
UPDATE p SET OficioId = o.Id FROM Practicas p JOIN Oficios o ON o.Nombre = N'Ganadería'                WHERE p.Id IN (18, 19, 37);
UPDATE p SET OficioId = o.Id FROM Practicas p JOIN Oficios o ON o.Nombre = N'Climatización'            WHERE p.Id IN (26);
UPDATE p SET OficioId = o.Id FROM Practicas p JOIN Oficios o ON o.Nombre = N'Restauración de muebles'  WHERE p.Id IN (31);
UPDATE p SET OficioId = o.Id FROM Practicas p JOIN Oficios o ON o.Nombre = N'Cerámica'                 WHERE p.Id IN (33);

-- Comprobación: ninguna fila debe quedar con Oficio NULL
SELECT p.Id, p.DescripcionPracticas, o.Nombre AS Oficio
FROM Practicas p LEFT JOIN Oficios o ON o.Id = p.OficioId
ORDER BY p.Id;
