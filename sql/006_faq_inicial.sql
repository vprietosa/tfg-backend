-- 006_faq_inicial.sql
-- Preguntas frecuentes iniciales del asistente y ajuste de las respuestas sobre el convenio
-- al apartado 3.2.3 de la memoria del TFG de ADET.
-- Ejecutado en BaseDatos_tfg el 26/12/2026 (Editor de consultas de Azure), en tres pasos:
-- 1) INSERT, 2) UPDATE de "¿Qué debe incluir el convenio?", 3) UPDATE de las otras dos.

INSERT INTO PreguntasFrecuentes (Pregunta, Respuesta, Categoria, Rol, Orden) VALUES
(N'¿Qué es Oficios en Vivo?', N'Es una plataforma que pone en contacto a estudiantes con empresas y autónomos de oficios para hacer prácticas cortas y conocer el oficio desde dentro.', N'General', 'todos', 10),
(N'¿Cómo cambio mi foto de perfil?', N'Entra en Mi perfil y pulsa Añadir foto o Cambiar foto. Elige una imagen de tu galería y se guardará automáticamente.', N'Mi cuenta', 'todos', 20),
(N'¿Qué es un convenio de prácticas?', N'Es el documento que firman el centro educativo y la empresa o autónomo para que el alumno pueda hacer las prácticas. Recoge las fechas, el horario, las tareas y los responsables de cada parte.', N'Convenios', 'todos', 30),

(N'¿Cómo busco prácticas?', N'En Buscar ofertas puedes filtrar por oficio, comunidad autónoma, ciudad y duración en días. Pulsa una oferta para ver todos sus detalles.', N'Buscar prácticas', 'alumno', 100),
(N'¿Cómo reservo una práctica?', N'Abre el detalle de la oferta y pulsa Reservar. La solicitud queda pendiente hasta que la empresa o el autónomo la confirme.', N'Buscar prácticas', 'alumno', 110),
(N'¿Puedo ver cómo es el taller antes de reservar?', N'Sí. En el detalle de cada práctica aparecen las fotos del establecimiento y, si el ofertante lo ha subido, su vídeo de presentación.', N'Buscar prácticas', 'alumno', 120),
(N'¿Qué significan las estrellas de cada ofertante?', N'Es la valoración media que le han dado los alumnos que ya hicieron prácticas con él.', N'Buscar prácticas', 'alumno', 130),
(N'¿Qué necesito para empezar las prácticas?', N'Que la empresa o el autónomo confirme tu solicitud y que tu centro educativo y el ofertante firmen el convenio de prácticas.', N'Convenios', 'alumno', 140),

(N'¿Cómo publico una práctica?', N'Entra en Añadir prácticas, rellena el oficio, la comunidad, la ciudad, la duración, el horario y la descripción, y pulsa publicar.', N'Publicar prácticas', 'ofertante', 200),
(N'¿Cómo gestiono las solicitudes de los alumnos?', N'Las solicitudes llegan como pendientes. Desde tus prácticas puedes revisarlas y confirmar al alumno.', N'Publicar prácticas', 'ofertante', 210),
(N'¿Para qué sirven las fotos del establecimiento?', N'Ayudan a los alumnos a ver dónde van a trabajar. Añádelas desde Mi perfil, en Fotos del establecimiento, con un título para cada una.', N'Mi perfil', 'ofertante', 220),
(N'¿Cómo subo un vídeo de presentación?', N'En Mi perfil, en Vídeo de presentación, pulsa Subir y elige un vídeo .mp4 o .mov de 50 MB como máximo. Los alumnos lo verán en el detalle de tus prácticas.', N'Mi perfil', 'ofertante', 230),
(N'¿Qué debe incluir el convenio?', N'Como mínimo, los datos del centro, de la empresa o autónomo y del alumno, las fechas y el horario, las tareas, los tutores de cada parte y las firmas.', N'Convenios', 'ofertante', 240);

UPDATE PreguntasFrecuentes
SET Respuesta = N'El convenio de colaboración educativa debe incluir:
1. Identificación de las partes: director del centro educativo, titular de la empresa o autónomo, tutor que supervisará al alumno (puede ser el mismo titular) y el alumno. Si es menor de edad, la autorización firmada por sus padres o tutores legales.
2. Objeto y naturaleza: la estancia es solo formativa y de orientación profesional. No hay relación laboral, contrato, salario ni alta en la Seguridad Social, y el alumno no ocupa un puesto de trabajo.
3. Plan formativo: competencias y actividades concretas, adaptadas a la edad. Para menores de 16 años, sobre todo observación y tareas sin riesgo ni carga física.
4. Horario y jornada: compatible con el calendario escolar, máximo 8 horas diarias, en horario diurno salvo excepción, con los descansos legales y los días acordados.
5. Seguros: Seguro Escolar o un seguro de accidentes específico, póliza de responsabilidad civil del ofertante y qué hacer ante un incidente.
6. Confidencialidad y normas: secreto sobre la información del negocio, normas de seguridad, higiene y comportamiento, uso del móvil y autorización para difundir imágenes.
7. Rescisión: causas por las que el ofertante, el centro o el alumno pueden terminar la estancia y cómo se comunica a las demás partes.
Además, antes de firmar, quien vaya a estar en contacto con menores debe acreditar el certificado negativo de delitos de naturaleza sexual.'
WHERE Pregunta = N'¿Qué debe incluir el convenio?';

UPDATE PreguntasFrecuentes
SET Respuesta = N'Es el convenio de colaboración educativa que firman la empresa o autónomo, el centro educativo y, si el alumno es menor de edad, sus padres o tutores legales. Deja claro que la estancia es solo formativa, sin contrato ni salario, y recoge el plan de actividades, el horario, los seguros y las normas.'
WHERE Pregunta = N'¿Qué es un convenio de prácticas?';

UPDATE PreguntasFrecuentes
SET Respuesta = N'Que la empresa o el autónomo confirme tu solicitud y que se firme el convenio de colaboración educativa con tu centro. Si eres menor de edad, también necesitas la autorización firmada de tus padres o tutores legales.'
WHERE Pregunta = N'¿Qué necesito para empezar las prácticas?';
