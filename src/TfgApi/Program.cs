using Azure.Storage.Blobs;
using Azure.Storage.Sas;
using Microsoft.EntityFrameworkCore;
using TfgApi.Data;
using TfgApi.Models;
using TfgApi.Dtos;
using TfgApi.Services;
using System.Security.Claims;
using System.Text;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;

var builder = WebApplication.CreateBuilder(args);



builder.Services.AddDbContext<TfgDbContext>(options =>
    options.UseSqlServer(
        builder.Configuration.GetConnectionString("DefaultConnection"),
        sql => sql.EnableRetryOnFailure(
            maxRetryCount: 5,
            maxRetryDelay: TimeSpan.FromSeconds(10),
            errorNumbersToAdd: null
        )
    )
);


builder.Services.AddOpenApi();
builder.Services.AddHttpClient<OpenAiService>();
builder.Services.AddScoped<ConvenioService>();
builder.Services.AddScoped<ChatService>();


// =========================
//    AUTENTICACIÓN (JWT)
// =========================

var jwtKey = builder.Configuration["Jwt:Key"];
if (string.IsNullOrWhiteSpace(jwtKey) || jwtKey.Length < 32)
    throw new InvalidOperationException("Falta la clave Jwt:Key en la configuración (mínimo 32 caracteres).");

var jwtIssuer = builder.Configuration["Jwt:Issuer"] ?? "OficiosEnVivoApi";
var jwtAudience = builder.Configuration["Jwt:Audience"] ?? "OficiosEnVivoApp";
var jwtHoras = int.TryParse(builder.Configuration["Jwt:ExpiraHoras"], out var h) ? h : 12;
var claveJwt = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtKey));

builder.Services
    .AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidIssuer = jwtIssuer,
            ValidateAudience = true,
            ValidAudience = jwtAudience,
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = claveJwt,
            ValidateLifetime = true,
            ClockSkew = TimeSpan.FromMinutes(1)
        };
    });

// Por defecto, todos los endpoints exigen un token válido (salvo los marcados con AllowAnonymous)
builder.Services.AddAuthorization(options =>
{
    options.FallbackPolicy = new AuthorizationPolicyBuilder()
        .RequireAuthenticatedUser()
        .Build();
});

// Crea el token que se devuelve al iniciar sesión
string CrearToken(int userId, string rol, string email)
{
    var descriptor = new SecurityTokenDescriptor
    {
        Subject = new ClaimsIdentity(new[]
        {
            new Claim(ClaimTypes.NameIdentifier, userId.ToString()),
            new Claim(ClaimTypes.Role, rol),
            new Claim(ClaimTypes.Email, email)
        }),
        Issuer = jwtIssuer,
        Audience = jwtAudience,
        Expires = DateTime.UtcNow.AddHours(jwtHoras),
        SigningCredentials = new SigningCredentials(claveJwt, SecurityAlgorithms.HmacSha256)
    };

    return new JsonWebTokenHandler().CreateToken(descriptor);
}

// CORS para la web de itinerarios (solo lectura)
var origenesWeb = builder.Configuration.GetSection("Cors:WebItinerarios").Get<string[]>()
    ?? new[] { "http://localhost:5200", "https://localhost:7200" };

builder.Services.AddCors(options =>
    options.AddPolicy("WebItinerarios", policy =>
        policy.WithOrigins(origenesWeb)
              .WithMethods("GET")
              .AllowAnyHeader()));

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi().AllowAnonymous();
};

app.UseHttpsRedirection();
app.UseCors();
app.UseAuthentication();
app.UseAuthorization();

// =========================
//           AUTH
// =========================

app.MapPost("/api/auth/login", async (LoginRequest req, TfgDbContext context) =>
{
    var role = (req.Role ?? "").Trim().ToLowerInvariant();
    var email = (req.Email ?? "").Trim();
    var password = req.Password ?? "";

    if (string.IsNullOrWhiteSpace(role) || string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(password))
        return Results.BadRequest("Faltan datos");

    if (role == "alumno")
    {
        var user = await context.Alumnos.AsNoTracking().FirstOrDefaultAsync(x => x.Email == email); //Context=base de datos entera // .Alumnos // AsNoTracking (Solo quiero leer los datos, no voy a modificarlos. SOLO LECTURA) // .FirstOrDefaultAsync(...) Busca el primero que coincida.si no encuentra nada devuelve null // (x => x.Email == email); lambda
        if (user is null) return Results.Unauthorized();

        var ok = BCrypt.Net.BCrypt.Verify(password, user.PasswordHash);
        return ok
            ? Results.Ok(new { ok = true, userId = user.Id, token = CrearToken(user.Id, "alumno", user.Email) })
            : Results.Unauthorized();
    }

    if (role == "autonomo")
    {
        var user = await context.Autonomos.AsNoTracking().FirstOrDefaultAsync(x => x.Email == email);
        if (user is null) return Results.Unauthorized();

        var ok = BCrypt.Net.BCrypt.Verify(password, user.PasswordHash);
        return ok
            ? Results.Ok(new { ok = true, userId = user.Id, token = CrearToken(user.Id, "autonomo", user.Email) })
            : Results.Unauthorized();
    }

    if (role == "empresa")
    {
        var user = await context.Empresas.AsNoTracking().FirstOrDefaultAsync(x => x.Email == email);
        if (user is null) return Results.Unauthorized();

        var ok = BCrypt.Net.BCrypt.Verify(password, user.PasswordHash);
        return ok
            ? Results.Ok(new { ok = true, userId = user.Id, token = CrearToken(user.Id, "empresa", user.Email) })
            : Results.Unauthorized();
    }

    return Results.BadRequest("Role inválido");
})
.AllowAnonymous();


// =========================
//   DTOs mínimos 
// =========================

// =========================
//          ALUMNOS
// =========================


app.MapGet("/api/alumnos", async (TfgDbContext context) =>
{
    var alumnos = await context.Alumnos
        .AsNoTracking()
        .Select(a => new
        {
            a.Id,
            a.Nombre,
            a.Apellidos,
            a.Email,
            a.Edad,
            a.Ciudad,
            a.InstitucionEducativa,
            a.FechaRegistro,
            a.FotoPerfilUrl
        })
        .ToListAsync();

    return Results.Ok(alumnos);
});


app.MapGet("/api/alumnos/{id:int}", async (int id, TfgDbContext context) =>
{
    var a = await context.Alumnos
        .AsNoTracking()
        .Where(x => x.Id == id)
        .Select(alumno => new
        {
            alumno.Id,
            alumno.Nombre,
            alumno.Apellidos,
            alumno.Email,
            alumno.Edad,
            alumno.Ciudad,
            alumno.InstitucionEducativa,
            alumno.FechaRegistro,
            alumno.FotoPerfilUrl
        })
        .FirstOrDefaultAsync();

    return a is null ? Results.NotFound() : Results.Ok(a);
});


app.MapPost("/api/alumnos", async (AlumnoCreateRequest req, TfgDbContext context) =>
{
    if (await context.Alumnos.AnyAsync(a => a.Email == req.Email))
        return Results.Conflict("Ese email ya existe");

    var alumno = new Alumno
    {
        Nombre = req.Nombre,
        Apellidos = req.Apellidos,
        Email = req.Email,
        Edad = req.Edad,
        Ciudad = req.Ciudad,
        InstitucionEducativa = req.InstitucionEducativa,
        PasswordHash = BCrypt.Net.BCrypt.HashPassword(req.PasswordHash),
        FechaRegistro = DateTime.UtcNow,
        FotoPerfilUrl = null
    };

    context.Alumnos.Add(alumno);
    await context.SaveChangesAsync();

    return Results.Created($"/api/alumnos/{alumno.Id}", new
    {
        alumno.Id,
        alumno.Nombre,
        alumno.Apellidos,
        alumno.Email,
        alumno.FechaRegistro
    });
}).AllowAnonymous();



app.MapPut("/api/alumnos/{id:int}", async (int id, Alumno alumno, TfgDbContext context) =>
{
    var existing = await context.Alumnos.FindAsync(id);
    if (existing is null) return Results.NotFound();

    existing.Nombre = alumno.Nombre;
    existing.Apellidos = alumno.Apellidos;
    existing.Edad = alumno.Edad;
    existing.Ciudad = alumno.Ciudad;
    existing.InstitucionEducativa = alumno.InstitucionEducativa;



    await context.SaveChangesAsync();
    return Results.NoContent();
}).SoloElPropio("alumno");


app.MapDelete("/api/alumnos/{id:int}", async (int id, TfgDbContext context) =>
{
    var alumno = await context.Alumnos.FindAsync(id);
    if (alumno is null) return Results.NotFound();

    context.Alumnos.Remove(alumno);
    await context.SaveChangesAsync();
    return Results.NoContent();
}).SoloElPropio("alumno");


// =========================
//         AUTONOMOS
// =========================


app.MapGet("/api/autonomos", async (TfgDbContext context) =>
{
    var autonomos = await context.Autonomos
        .AsNoTracking()
        .Select(a => new
        {
            a.Id,
            a.Nombre,
            a.Apellidos,
            a.Oficio,
            a.Ciudad,
            a.Email,
            a.Telefono,
            a.Descripcion,
            a.FechaRegistro,
            a.FotoPerfilUrl
        })
        .ToListAsync();

    return Results.Ok(autonomos);
});


app.MapGet("/api/autonomos/{id:int}", async (int id, TfgDbContext context) =>
{
    var a = await context.Autonomos
        .AsNoTracking()
        .Where(x => x.Id == id)
        .Select(x => new
        {
            x.Id,
            x.Nombre,
            x.Apellidos,
            x.Oficio,
            x.Ciudad,
            x.Email,
            x.Telefono,
            x.Descripcion,
            x.FechaRegistro,
            x.FotoPerfilUrl
        })
        .FirstOrDefaultAsync();

    return a is null ? Results.NotFound() : Results.Ok(a);
});


app.MapPost("/api/autonomos", async (AutonomoCreateRequest req, TfgDbContext context) =>
{
    if (await context.Autonomos.AnyAsync(a => a.Email == req.Email))
        return Results.Conflict("Ese email ya existe");

    var autonomo = new Autonomo
    {
        Nombre = req.Nombre,
        Apellidos = req.Apellidos,
        Oficio = req.Oficio,
        Ciudad = req.Ciudad,
        Email = req.Email,
        Telefono = req.Telefono,        
        Descripcion = req.Descripcion,  
        PasswordHash = BCrypt.Net.BCrypt.HashPassword(req.PasswordHash),
        FechaRegistro = DateTime.UtcNow,
        FotoPerfilUrl = null     
    };

    context.Autonomos.Add(autonomo);
    await context.SaveChangesAsync();

    return Results.Created($"/api/autonomos/{autonomo.Id}", new
    {
        autonomo.Id,
        autonomo.Nombre,
        autonomo.Apellidos,
        autonomo.Oficio,
        autonomo.Ciudad,
        autonomo.Email,
        autonomo.Telefono,      
        autonomo.Descripcion,   
        autonomo.FechaRegistro,
        autonomo.FotoPerfilUrl 
    });
}).AllowAnonymous();



app.MapPut("/api/autonomos/{id:int}", async (int id, Autonomo autonomo, TfgDbContext context) =>
{
    var existing = await context.Autonomos.FindAsync(id);
    if (existing is null) return Results.NotFound();

    existing.Nombre = autonomo.Nombre;
    existing.Apellidos = autonomo.Apellidos;
    existing.Oficio = autonomo.Oficio;
    existing.Ciudad = autonomo.Ciudad;
    existing.Telefono = autonomo.Telefono;      
    existing.Descripcion = autonomo.Descripcion; 

    await context.SaveChangesAsync();
    return Results.NoContent();
}).SoloElPropio("autonomo");

// DELETE
app.MapDelete("/api/autonomos/{id:int}", async (int id, TfgDbContext context) =>
{
    var item = await context.Autonomos.FindAsync(id);
    if (item is null) return Results.NotFound();

    context.Autonomos.Remove(item);
    await context.SaveChangesAsync();
    return Results.NoContent();
}).SoloElPropio("autonomo");


// =========================
//          EMPRESAS
// =========================


app.MapGet("/api/empresas", async (TfgDbContext context) =>
{
    var empresas = await context.Empresas
        .AsNoTracking()
        .Select(e => new
        {
            e.Id,
            e.NombreEmpresa,
            e.Direccion,
            e.Ciudad,
            e.Telefono,
            e.DescripcionEmpresa,
            e.Email,
            e.FechaRegistro,
            e.FotoPerfilUrl
        })
        .ToListAsync();

    return Results.Ok(empresas);
});


app.MapGet("/api/empresas/{id:int}", async (int id, TfgDbContext context) =>
{
    var e = await context.Empresas
        .AsNoTracking()
        .Where(x => x.Id == id)
        .Select(x => new
        {
            x.Id,
            x.NombreEmpresa,
            x.Direccion,
            x.Ciudad,
            x.Telefono,
            x.DescripcionEmpresa,
            x.Email,
            x.FechaRegistro,
            x.FotoPerfilUrl
        })
        .FirstOrDefaultAsync();

    return e is null ? Results.NotFound() : Results.Ok(e);
});


app.MapPost("/api/empresas", async (EmpresaCreateRequest req, TfgDbContext context) =>
{
    if (await context.Empresas.AnyAsync(e => e.Email == req.Email))
        return Results.Conflict("Ese email ya existe");

    var empresa = new Empresa
    {
        NombreEmpresa = req.NombreEmpresa,
        Direccion = req.Direccion,
        Ciudad = req.Ciudad,
        Telefono = req.Telefono,
        DescripcionEmpresa = req.DescripcionEmpresa,
        Email = req.Email,
        PasswordHash = BCrypt.Net.BCrypt.HashPassword(req.PasswordHash),
        FechaRegistro = DateTime.UtcNow,
        FotoPerfilUrl = null
    };

    context.Empresas.Add(empresa);
    await context.SaveChangesAsync();

    return Results.Created($"/api/empresas/{empresa.Id}", new
    {
        empresa.Id,
        empresa.NombreEmpresa,
        empresa.Email,
        empresa.FechaRegistro
    });
}).AllowAnonymous();



// PUT actualizar (sin tocar email/password/fecha)
app.MapPut("/api/empresas/{id:int}", async (int id, Empresa empresa, TfgDbContext context) =>
{
    var existing = await context.Empresas.FindAsync(id);
    if (existing is null) return Results.NotFound();

    existing.NombreEmpresa = empresa.NombreEmpresa;
    existing.Direccion = empresa.Direccion;
    existing.Ciudad = empresa.Ciudad;
    existing.Telefono = empresa.Telefono;
    existing.DescripcionEmpresa = empresa.DescripcionEmpresa;

    await context.SaveChangesAsync();
    return Results.NoContent();
}).SoloElPropio("empresa");


// DELETE
app.MapDelete("/api/empresas/{id:int}", async (int id, TfgDbContext context) =>
{
    var item = await context.Empresas.FindAsync(id);
    if (item is null) return Results.NotFound();

    context.Empresas.Remove(item);
    await context.SaveChangesAsync();
    return Results.NoContent();
}).SoloElPropio("empresa");




// =========================
//          OFICIOS
// =========================

app.MapGet("/api/oficios", async (TfgDbContext context) =>
{
    var oficios = await context.Oficios
        .AsNoTracking()
        .OrderBy(o => o.Nombre)
        .Select(o => new { o.Id, o.Nombre })
        .ToListAsync();

    return Results.Ok(oficios);
});


// =========================
//    PREGUNTAS FRECUENTES
// =========================

// rol = alumno | ofertante (devuelve también las de 'todos')
app.MapGet("/api/faq", async (string? rol, TfgDbContext context) =>
{
    var rolNormalizado = (rol ?? "").Trim().ToLowerInvariant();

    if (rolNormalizado != "" && rolNormalizado != "alumno" && rolNormalizado != "ofertante")
        return Results.BadRequest("El rol debe ser 'alumno' u 'ofertante'.");

    var faq = await context.PreguntasFrecuentes
        .AsNoTracking()
        .Where(f => f.Activa && (rolNormalizado == "" || f.Rol == "todos" || f.Rol == rolNormalizado))
        .OrderBy(f => f.Orden)
        .ThenBy(f => f.Id)
        .Select(f => new { f.Id, f.Pregunta, f.Respuesta, f.Categoria, f.Rol })
        .ToListAsync();

    return Results.Ok(faq);
});

// =========================
//    ITINERARIOS FORMATIVOS (web pública, solo lectura)
// =========================

static int OrdenNivel(string nivel) => nivel switch
{
    "FP Básica" => 1,
    "Grado Medio" => 2,
    "Grado Superior" => 3,
    "Curso de especialización" => 4,
    "Certificado de profesionalidad" => 5,
    "Artes Plásticas y Diseño" => 6,
    _ => 9
};

var itinerarios = app.MapGroup("/api/itinerarios")
    .AllowAnonymous()
    .RequireCors("WebItinerarios");

// Lista de oficios con cuántos estudios tiene cada uno
itinerarios.MapGet("/oficios", async (TfgDbContext context) =>
{
    var oficios = await context.Oficios
        .AsNoTracking()
        .OrderBy(o => o.Nombre)
        .Select(o => new
        {
            o.Id,
            o.Nombre,
            o.Descripcion,
            NumEstudios = context.OficioEstudios.Count(oe => oe.OficioId == o.Id)
        })
        .ToListAsync();

    return Results.Ok(oficios);
});

// Provincias con al menos un centro (para el desplegable de la web)
itinerarios.MapGet("/provincias", async (TfgDbContext context) =>
{
    var provincias = await context.Centros
        .AsNoTracking()
        .Select(c => c.Provincia)
        .Distinct()
        .OrderBy(p => p)
        .ToListAsync();

    return Results.Ok(provincias);
});

// Detalle de un oficio: estudios ordenados por nivel y centros que los imparten (filtrable por provincia)
itinerarios.MapGet("/oficios/{id:int}", async (int id, string? provincia, TfgDbContext context) =>
{
    var oficio = await context.Oficios
        .AsNoTracking()
        .Where(o => o.Id == id)
        .Select(o => new { o.Id, o.Nombre, o.Descripcion })
        .FirstOrDefaultAsync();

    if (oficio is null)
        return Results.NotFound("Oficio no encontrado.");

    var provinciaFiltro = string.IsNullOrWhiteSpace(provincia) ? null : provincia.Trim();

    var estudios = await (
        from oe in context.OficioEstudios
        join e in context.Estudios on oe.EstudioId equals e.Id
        where oe.OficioId == id
        select e)
        .AsNoTracking()
        .ToListAsync();

    var centros = await (
        from oe in context.OficioEstudios
        join ce in context.CentroEstudios on oe.EstudioId equals ce.EstudioId
        join c in context.Centros on ce.CentroId equals c.Id
        where oe.OficioId == id && (provinciaFiltro == null || c.Provincia == provinciaFiltro)
        select new { ce.EstudioId, c.Id, c.Nombre, c.Titularidad, c.Provincia, c.Localidad, c.Web })
        .ToListAsync();

    var resultado = estudios
        .OrderBy(e => OrdenNivel(e.Nivel))
        .ThenBy(e => e.Nombre)
        .Select(e => new
        {
            e.Id,
            e.Nombre,
            e.Nivel,
            e.FamiliaProfesional,
            e.DuracionHoras,
            e.UrlInfo,
            Centros = centros
                .Where(c => c.EstudioId == e.Id)
                .OrderBy(c => c.Provincia).ThenBy(c => c.Localidad).ThenBy(c => c.Nombre)
                .Select(c => new { c.Id, c.Nombre, c.Titularidad, c.Provincia, c.Localidad, c.Web })
                .ToList()
        })
        .ToList();

    return Results.Ok(new
    {
        oficio.Id,
        oficio.Nombre,
        oficio.Descripcion,
        Provincia = provinciaFiltro,
        Estudios = resultado
    });
});


// =========================
//          PRACTICAS
// =========================

app.MapGet("/api/practicas/list", async (TfgDbContext context) =>
{
    var practicas = await context.Practicas
        .AsNoTracking()
        .Where(p => p.Activa)
        .Select(p => new
        {
            p.Id,
            p.Ciudad,
            p.ComunidadAutonoma,
            p.DescripcionPractica,
            p.NumeroDias,
            p.Activa,
            p.FechaCreacion,
            p.EmpresaId,
            p.AutonomoId,
            p.OficioId
        })
        .ToListAsync();

    var empresaIds = practicas
        .Where(p => p.EmpresaId != null)
        .Select(p => p.EmpresaId!.Value)
        .Distinct()
        .ToList();

    var autonomoIds = practicas
        .Where(p => p.AutonomoId != null)
        .Select(p => p.AutonomoId!.Value)
        .Distinct()
        .ToList();

    var empresasDict = await context.Empresas
        .AsNoTracking()
        .Where(e => empresaIds.Contains(e.Id))
        .Select(e => new { e.Id, e.NombreEmpresa })
        .ToDictionaryAsync(
            x => x.Id,
            x => x.NombreEmpresa
        );

    var autonomosDict = await context.Autonomos
        .AsNoTracking()
        .Where(a => autonomoIds.Contains(a.Id))
        .Select(a => new
        {
            a.Id,
            a.Nombre,
            a.Apellidos
        })
        .ToDictionaryAsync(
            x => x.Id,
            x => $"{x.Nombre} {x.Apellidos}".Trim()
        );

    var oficiosDict = await context.Oficios
        .AsNoTracking()
        .ToDictionaryAsync(o => o.Id, o => o.Nombre);

    var result = practicas.Select(p => new PracticaListItemDto(
        p.Id,
        p.Ciudad,
        p.ComunidadAutonoma,
        p.EmpresaId,
        p.AutonomoId,

        p.EmpresaId != null &&
        empresasDict.TryGetValue(p.EmpresaId.Value, out var en)
            ? en
            : p.AutonomoId != null &&
              autonomosDict.TryGetValue(p.AutonomoId.Value, out var an)
                ? an
                : "—",

        p.EmpresaId != null ? "Empresa" : "Autonomo",
        p.DescripcionPractica,
        p.NumeroDias,
        p.Activa,
        p.FechaCreacion,
        p.OficioId,
        p.OficioId != null &&
        oficiosDict.TryGetValue(p.OficioId.Value, out var on)
            ? on
            : null
    ));

    return Results.Ok(result);
});

app.MapGet("/api/practicas/{id:int}/detail", async (int id, TfgDbContext context) =>
{
    var p = await context.Practicas.AsNoTracking().FirstOrDefaultAsync(x => x.Id == id);
    if (p is null) return Results.NotFound();

    var ofertanteNombre = p.EmpresaId != null
        ? await context.Empresas.Where(e => e.Id == p.EmpresaId).Select(e => e.NombreEmpresa).FirstOrDefaultAsync()
        : await context.Autonomos.Where(a => a.Id == p.AutonomoId).Select(a => a.Nombre + " " + a.Apellidos).FirstOrDefaultAsync();

    var dto = new PracticaDetailDto(
        p.Id,
        p.Ciudad,
        ofertanteNombre ?? "-",
        p.EmpresaId != null ? "Empresa" : "Autonomo",
        p.DescripcionPractica,
        p.DescripcionLarga,
        p.NumeroDias,
        p.Horario,
        p.Activa,
        p.FechaCreacion,
        p.EmpresaId,
        p.AutonomoId

    );

    return Results.Ok(dto);
});

app.MapPost("/api/practicas", async (Practica practica, ClaimsPrincipal user, TfgDbContext context) =>
{
    if (string.IsNullOrWhiteSpace(practica.Ciudad))
        return Results.BadRequest("Ciudad es obligatoria");
    
    if (string.IsNullOrWhiteSpace(practica.ComunidadAutonoma))
    return Results.BadRequest("Comunidad autónoma es obligatoria");

    if (string.IsNullOrWhiteSpace(practica.DescripcionPractica))
        return Results.BadRequest("Descripción es obligatoria");
    
    if (string.IsNullOrWhiteSpace(practica.DescripcionLarga))
    return Results.BadRequest("Descripción larga es obligatoria");

    if (practica.OficioId is null)
        return Results.BadRequest("El oficio es obligatorio");

    if (!await context.Oficios.AnyAsync(o => o.Id == practica.OficioId))
        return Results.BadRequest("El oficio indicado no existe");

    practica.Ciudad = practica.Ciudad.Trim();
    practica.ComunidadAutonoma = practica.ComunidadAutonoma.Trim();
    practica.DescripcionPractica = practica.DescripcionPractica.Trim();

    // El ofertante es siempre el usuario del token, no lo que mande la app
    var rolUsuario = Permisos.Rol(user);
    var idUsuario = Permisos.IdUsuario(user);

    if (rolUsuario == "empresa") { practica.EmpresaId = idUsuario; practica.AutonomoId = null; }
    else if (rolUsuario == "autonomo") { practica.AutonomoId = idUsuario; practica.EmpresaId = null; }
    else return Results.Forbid();

    // ✅ blindaje
    practica.Id = 0;
    practica.FechaCreacion = DateTime.UtcNow;
    practica.Activa = true;

    context.Practicas.Add(practica);
    await context.SaveChangesAsync();
    return Results.Created($"/api/practicas/{practica.Id}", practica);
});

app.MapPut("/api/practicas/{id:int}", async (int id, Practica practica, ClaimsPrincipal user, TfgDbContext context) =>
{
    var existing = await context.Practicas.FindAsync(id);
    if (existing is null) return Results.NotFound();
    if (!Permisos.EsOfertanteDe(user, existing)) return Results.Forbid();

    if (string.IsNullOrWhiteSpace(practica.Ciudad))
        return Results.BadRequest("Ciudad es obligatoria");

    if (practica.OficioId is not null &&
        !await context.Oficios.AnyAsync(o => o.Id == practica.OficioId))
        return Results.BadRequest("El oficio indicado no existe");

    existing.DescripcionPractica = practica.DescripcionPractica;
    existing.NumeroDias = practica.NumeroDias;
    existing.Horario = practica.Horario;
    existing.Ciudad = practica.Ciudad.Trim();
    existing.Activa = practica.Activa;

    if (practica.OficioId is not null)
        existing.OficioId = practica.OficioId;

    // no toques existing.FechaCreacion

    await context.SaveChangesAsync();
    return Results.NoContent();
});

app.MapDelete("/api/practicas/{id:int}", async (int id, ClaimsPrincipal user, TfgDbContext context) =>
{
    var item = await context.Practicas.FindAsync(id);
    if (item is null) return Results.NotFound();
    if (!Permisos.EsOfertanteDe(user, item)) return Results.Forbid();

    context.Practicas.Remove(item);
    await context.SaveChangesAsync();
    return Results.NoContent();
});


// =========================
//     PRACTICAS REALIZADAS
// =========================

// =========================
//           IMÁGENES
// =========================

// SAS SUBIDA: perfil (privado)
app.MapPost("/api/storage/sas/profile/{tipo}/{id:int}", (string tipo, int id, IConfiguration config) =>
{
    tipo = tipo.ToLowerInvariant();
    if (tipo is not ("alumnos" or "empresas" or "autonomos"))
        return Results.BadRequest("tipo debe ser: alumnos | empresas | autonomos");

    var cs = config["AzureStorage:ConnectionString"];
    var containerName = config["AzureStorage:ProfileContainer"];

    if (string.IsNullOrWhiteSpace(cs) || string.IsNullOrWhiteSpace(containerName))
        return Results.Problem("Falta configurar AzureStorage en appsettings.json");

    var blobName = $"{tipo}/{id}/profile.jpg";

    var service = new BlobServiceClient(cs);
    var container = service.GetBlobContainerClient(containerName);
    var blob = container.GetBlobClient(blobName);

    var sas = new BlobSasBuilder
    {
        BlobContainerName = containerName,
        BlobName = blobName,
        Resource = "b",
        ExpiresOn = DateTimeOffset.UtcNow.AddMinutes(15)
    };
    sas.SetPermissions(BlobSasPermissions.Create | BlobSasPermissions.Write);

    return Results.Ok(new
    {
        blobName,
        blobUrl = blob.Uri.ToString(),              
        uploadUrl = blob.GenerateSasUri(sas).ToString() 
    });
}).SoloElPropio();

// SAS SUBIDA: galería establishments (privado)
app.MapPost("/api/storage/sas/establishments/{tipo}/{id:int}", (string tipo, int id, IConfiguration config) =>
{
    tipo = tipo.ToLowerInvariant();
    if (tipo is not ("empresas" or "autonomos"))
        return Results.BadRequest("tipo debe ser: empresas | autonomos");

    var cs = config["AzureStorage:ConnectionString"];
    var containerName = config["AzureStorage:EstablishmentsContainer"];

    if (string.IsNullOrWhiteSpace(cs) || string.IsNullOrWhiteSpace(containerName))
        return Results.Problem("Falta configurar AzureStorage en appsettings.json");

    var fileName = $"{Guid.NewGuid():N}.jpg";
    var blobName = $"{tipo}/{id}/gallery/{fileName}";

    var service = new BlobServiceClient(cs);
    var container = service.GetBlobContainerClient(containerName);
    var blob = container.GetBlobClient(blobName);

    var sas = new BlobSasBuilder
    {
        BlobContainerName = containerName,
        BlobName = blobName,
        Resource = "b",
        ExpiresOn = DateTimeOffset.UtcNow.AddMinutes(15)
    };
    sas.SetPermissions(BlobSasPermissions.Create | BlobSasPermissions.Write);

    return Results.Ok(new
    {
        blobName,
        blobUrl = blob.Uri.ToString(),
        uploadUrl = blob.GenerateSasUri(sas).ToString()
    });
}).SoloElPropio();

// Guardar en BD la URL base (sin SAS) de la foto de perfil del alumno
app.MapPut("/api/alumnos/{id:int}/foto", async (int id, SetFotoRequest body, TfgDbContext context) =>
{
    var alumno = await context.Alumnos.FindAsync(id);
    if (alumno is null) return Results.NotFound("Alumno no encontrado");

    alumno.FotoPerfilUrl = body.FotoUrl;
    await context.SaveChangesAsync();

    return Results.Ok(new { alumno.Id, alumno.FotoPerfilUrl });
}).SoloElPropio("alumno");

// SAS LECTURA: ver perfil (privado)
app.MapGet("/api/storage/sas/read/profile/{tipo}/{id:int}", async (string tipo, int id, IConfiguration config) =>
{
    tipo = tipo.ToLowerInvariant();
    if (tipo is not ("alumnos" or "empresas" or "autonomos"))
        return Results.BadRequest("tipo debe ser: alumnos | empresas | autonomos");

    var cs = config["AzureStorage:ConnectionString"];
    var containerName = config["AzureStorage:ProfileContainer"];

    if (string.IsNullOrWhiteSpace(cs) || string.IsNullOrWhiteSpace(containerName))
        return Results.Problem("Falta configurar AzureStorage en appsettings.json");

    var blobName = $"{tipo}/{id}/profile.jpg";

    var service = new BlobServiceClient(cs);
    var container = service.GetBlobContainerClient(containerName);
    var blob = container.GetBlobClient(blobName);

    if (!await blob.ExistsAsync())
        return Results.NotFound("No existe foto de perfil para ese usuario");

    var sas = new BlobSasBuilder
    {
        BlobContainerName = containerName,
        BlobName = blobName,
        Resource = "b",
        ExpiresOn = DateTimeOffset.UtcNow.AddMinutes(30)
    };
    sas.SetPermissions(BlobSasPermissions.Read);

    return Results.Ok(new
    {
        blobName,
        blobUrl = blob.Uri.ToString(),
        readUrl = blob.GenerateSasUri(sas).ToString()
    });
});

// Guardar en BD la URL base (sin SAS) de la foto de perfil del autonomo
app.MapPut("/api/autonomos/{id:int}/foto", async (int id, SetFotoRequest body, TfgDbContext context) =>
{
    var autonomo = await context.Autonomos.FindAsync(id);
    if (autonomo is null) return Results.NotFound("Autónomo no encontrado");

    autonomo.FotoPerfilUrl = body.FotoUrl;
    await context.SaveChangesAsync();

    return Results.Ok(new { autonomo.Id, autonomo.FotoPerfilUrl });
}).SoloElPropio("autonomo");

// Guardar en BD la URL base (sin SAS) de la foto de perfil de la empresa
app.MapPut("/api/empresas/{id:int}/foto", async (int id, SetFotoRequest body, TfgDbContext context) =>
{
    var empresa = await context.Empresas.FindAsync(id);
    if (empresa is null) return Results.NotFound("Empresa no encontrada");

    empresa.FotoPerfilUrl = body.FotoUrl;
    await context.SaveChangesAsync();

    return Results.Ok(new { empresa.Id, empresa.FotoPerfilUrl });
}).SoloElPropio("empresa");

//Fotos Establecimiento
app.MapPost("/api/fotos-establecimiento", async (FotoEstablecimiento foto, ClaimsPrincipal user, TfgDbContext context) =>
{
    if (string.IsNullOrWhiteSpace(foto.Url))
        return Results.BadRequest("La URL es obligatoria");

    if ((foto.EmpresaId is null && foto.AutonomoId is null) ||
        (foto.EmpresaId is not null && foto.AutonomoId is not null))
        return Results.BadRequest("Debe tener EmpresaId o AutonomoId, pero no ambos");

    var rolUsuario = Permisos.Rol(user);
    var idUsuario = Permisos.IdUsuario(user);
    if (!((rolUsuario == "empresa" && foto.EmpresaId == idUsuario) ||
          (rolUsuario == "autonomo" && foto.AutonomoId == idUsuario)))
        return Results.Forbid();

    foto.Id = 0;
    foto.Url = foto.Url.Trim();
    foto.Titulo = string.IsNullOrWhiteSpace(foto.Titulo) ? null : foto.Titulo.Trim();
    foto.FechaSubida = DateTime.UtcNow;

    context.FotosEstablecimiento.Add(foto);
    await context.SaveChangesAsync();

    return Results.Created($"/api/fotos-establecimiento/{foto.Id}", foto);
});

app.MapGet("/api/fotos-establecimiento/autonomos/{id:int}", async (int id, TfgDbContext context) =>
{
    var fotos = await context.FotosEstablecimiento
        .AsNoTracking()
        .Where(f => f.AutonomoId == id)
        .OrderByDescending(f => f.FechaSubida)
        .ToListAsync();

    return Results.Ok(fotos);
});

app.MapGet("/api/fotos-establecimiento/empresas/{id:int}", async (int id, TfgDbContext context) =>
{
    var fotos = await context.FotosEstablecimiento
        .AsNoTracking()
        .Where(f => f.EmpresaId == id)
        .OrderByDescending(f => f.FechaSubida)
        .ToListAsync();

    return Results.Ok(fotos);
});

// SAS LECTURA: foto de establecimiento (privado)
app.MapGet("/api/storage/sas/read/establishments", (string blobUrl, IConfiguration config) =>
{
    if (string.IsNullOrWhiteSpace(blobUrl))
        return Results.BadRequest("blobUrl es obligatorio");

    var cs = config["AzureStorage:ConnectionString"];
    var containerName = config["AzureStorage:EstablishmentsContainer"];

    if (string.IsNullOrWhiteSpace(cs) || string.IsNullOrWhiteSpace(containerName))
        return Results.Problem("Falta configurar AzureStorage en appsettings.json");

    var service = new BlobServiceClient(cs);
    var container = service.GetBlobContainerClient(containerName);

    var uri = new Uri(blobUrl);
    var prefix = $"/{containerName}/";
    var path = uri.AbsolutePath;

    var index = path.IndexOf(prefix, StringComparison.OrdinalIgnoreCase);
    if (index < 0)
        return Results.BadRequest("La URL no pertenece al contenedor de establecimientos");

    var blobName = Uri.UnescapeDataString(path[(index + prefix.Length)..]);

    var blob = container.GetBlobClient(blobName);

    var sas = new BlobSasBuilder
    {
        BlobContainerName = containerName,
        BlobName = blobName,
        Resource = "b",
        ExpiresOn = DateTimeOffset.UtcNow.AddMinutes(30)
    };

    sas.SetPermissions(BlobSasPermissions.Read);

    return Results.Ok(new
    {
        blobName,
        blobUrl = blob.Uri.ToString(),
        readUrl = blob.GenerateSasUri(sas).ToString()
    });
});

// =========================
//      VÍDEOS DE PRESENTACIÓN
// =========================

const long MaxVideoBytes = 50L * 1024 * 1024; // 50 MB

// SAS SUBIDA: vídeo de presentación (privado)
app.MapPost("/api/storage/sas/video/{tipo}/{id:int}", async (string tipo, int id, string? ext, IConfiguration config, TfgDbContext context) =>
{
    tipo = tipo.ToLowerInvariant();
    if (tipo is not ("empresas" or "autonomos"))
        return Results.BadRequest("tipo debe ser: empresas | autonomos");

    var existe = tipo == "empresas"
        ? await context.Empresas.AnyAsync(e => e.Id == id)
        : await context.Autonomos.AnyAsync(a => a.Id == id);

    if (!existe)
        return Results.NotFound("Usuario no encontrado");

    ext = (ext ?? "mp4").Trim().TrimStart('.').ToLowerInvariant();
    if (ext is not ("mp4" or "mov"))
        return Results.BadRequest("Formato no permitido. Usa un vídeo .mp4 o .mov");

    var cs = config["AzureStorage:ConnectionString"];
    var containerName = config["AzureStorage:VideosContainer"];

    if (string.IsNullOrWhiteSpace(cs) || string.IsNullOrWhiteSpace(containerName))
        return Results.Problem("Falta configurar AzureStorage:VideosContainer");

    // Nombre único: evita que el reproductor muestre un vídeo anterior en caché
    var blobName = $"{tipo}/{id}/presentacion_{DateTime.UtcNow:yyyyMMddHHmmss}.{ext}";

    var container = new BlobServiceClient(cs).GetBlobContainerClient(containerName);
    var blob = container.GetBlobClient(blobName);

    var sas = new BlobSasBuilder
    {
        BlobContainerName = containerName,
        BlobName = blobName,
        Resource = "b",
        ExpiresOn = DateTimeOffset.UtcNow.AddMinutes(15)
    };
    sas.SetPermissions(BlobSasPermissions.Create | BlobSasPermissions.Write);

    return Results.Ok(new
    {
        blobName,
        blobUrl = blob.Uri.ToString(),
        uploadUrl = blob.GenerateSasUri(sas).ToString()
    });
}).SoloElPropio();

// Confirmar subida: valida tamaño y formato, guarda la URL y borra el vídeo anterior
app.MapPut("/api/videos/{tipo}/{id:int}", async (string tipo, int id, SetVideoRequest body, IConfiguration config, TfgDbContext context) =>
{
    tipo = tipo.ToLowerInvariant();
    if (tipo is not ("empresas" or "autonomos"))
        return Results.BadRequest("tipo debe ser: empresas | autonomos");

    if (string.IsNullOrWhiteSpace(body.BlobName) || !body.BlobName.StartsWith($"{tipo}/{id}/"))
        return Results.BadRequest("El vídeo no pertenece a este usuario");

    var cs = config["AzureStorage:ConnectionString"];
    var containerName = config["AzureStorage:VideosContainer"];

    if (string.IsNullOrWhiteSpace(cs) || string.IsNullOrWhiteSpace(containerName))
        return Results.Problem("Falta configurar AzureStorage:VideosContainer");

    var container = new BlobServiceClient(cs).GetBlobContainerClient(containerName);
    var blob = container.GetBlobClient(body.BlobName);

    if (!await blob.ExistsAsync())
        return Results.BadRequest("No se encuentra el vídeo subido");

    var props = (await blob.GetPropertiesAsync()).Value;

    if (props.ContentLength > MaxVideoBytes)
    {
        await blob.DeleteIfExistsAsync();
        return Results.BadRequest("El vídeo supera el tamaño máximo de 50 MB");
    }

    if (props.ContentType is not ("video/mp4" or "video/quicktime"))
    {
        await blob.DeleteIfExistsAsync();
        return Results.BadRequest("Formato no permitido. Usa un vídeo .mp4 o .mov");
    }

    string? anterior;

    if (tipo == "empresas")
    {
        var empresa = await context.Empresas.FindAsync(id);
        if (empresa is null) return Results.NotFound("Empresa no encontrada");
        anterior = empresa.VideoUrl;
        empresa.VideoUrl = blob.Uri.ToString();
    }
    else
    {
        var autonomo = await context.Autonomos.FindAsync(id);
        if (autonomo is null) return Results.NotFound("Autónomo no encontrado");
        anterior = autonomo.VideoUrl;
        autonomo.VideoUrl = blob.Uri.ToString();
    }

    await context.SaveChangesAsync();

    if (!string.IsNullOrWhiteSpace(anterior) && anterior != blob.Uri.ToString())
    {
        var anteriorName = new BlobUriBuilder(new Uri(anterior)).BlobName;
        await container.GetBlobClient(anteriorName).DeleteIfExistsAsync();
    }

    return Results.Ok(new { videoUrl = blob.Uri.ToString(), tamañoBytes = props.ContentLength });
}).SoloElPropio();

// SAS LECTURA: ver vídeo de presentación (privado)
app.MapGet("/api/storage/sas/read/video/{tipo}/{id:int}", async (string tipo, int id, IConfiguration config, TfgDbContext context) =>
{
    tipo = tipo.ToLowerInvariant();
    if (tipo is not ("empresas" or "autonomos"))
        return Results.BadRequest("tipo debe ser: empresas | autonomos");

    var videoUrl = tipo == "empresas"
        ? await context.Empresas.Where(e => e.Id == id).Select(e => e.VideoUrl).FirstOrDefaultAsync()
        : await context.Autonomos.Where(a => a.Id == id).Select(a => a.VideoUrl).FirstOrDefaultAsync();

    if (string.IsNullOrWhiteSpace(videoUrl))
        return Results.NotFound("No hay vídeo de presentación");

    var cs = config["AzureStorage:ConnectionString"];
    var containerName = config["AzureStorage:VideosContainer"];

    if (string.IsNullOrWhiteSpace(cs) || string.IsNullOrWhiteSpace(containerName))
        return Results.Problem("Falta configurar AzureStorage:VideosContainer");

    var blobName = new BlobUriBuilder(new Uri(videoUrl)).BlobName;
    var blob = new BlobServiceClient(cs).GetBlobContainerClient(containerName).GetBlobClient(blobName);

    if (!await blob.ExistsAsync())
        return Results.NotFound("No hay vídeo de presentación");

    var sas = new BlobSasBuilder
    {
        BlobContainerName = containerName,
        BlobName = blobName,
        Resource = "b",
        ExpiresOn = DateTimeOffset.UtcNow.AddMinutes(30)
    };
    sas.SetPermissions(BlobSasPermissions.Read);

    return Results.Ok(new
    {
        blobName,
        blobUrl = blob.Uri.ToString(),
        readUrl = blob.GenerateSasUri(sas).ToString()
    });
});

// Eliminar vídeo de presentación
app.MapDelete("/api/videos/{tipo}/{id:int}", async (string tipo, int id, IConfiguration config, TfgDbContext context) =>
{
    tipo = tipo.ToLowerInvariant();
    if (tipo is not ("empresas" or "autonomos"))
        return Results.BadRequest("tipo debe ser: empresas | autonomos");

    string? videoUrl;

    if (tipo == "empresas")
    {
        var empresa = await context.Empresas.FindAsync(id);
        if (empresa is null) return Results.NotFound("Empresa no encontrada");
        videoUrl = empresa.VideoUrl;
        empresa.VideoUrl = null;
    }
    else
    {
        var autonomo = await context.Autonomos.FindAsync(id);
        if (autonomo is null) return Results.NotFound("Autónomo no encontrado");
        videoUrl = autonomo.VideoUrl;
        autonomo.VideoUrl = null;
    }

    await context.SaveChangesAsync();

    var cs = config["AzureStorage:ConnectionString"];
    var containerName = config["AzureStorage:VideosContainer"];

    if (!string.IsNullOrWhiteSpace(videoUrl) &&
        !string.IsNullOrWhiteSpace(cs) &&
        !string.IsNullOrWhiteSpace(containerName))
    {
        var blobName = new BlobUriBuilder(new Uri(videoUrl)).BlobName;
        await new BlobServiceClient(cs).GetBlobContainerClient(containerName)
            .GetBlobClient(blobName).DeleteIfExistsAsync();
    }

    return Results.NoContent();
}).SoloElPropio();

//RESERVAS

app.MapPost("/api/practicas/{id:int}/reservar", async (int id, ReservarRequest body, ClaimsPrincipal user, TfgDbContext context) =>
{
    // Solo alumnos, y siempre a su nombre (se ignora el AlumnoId que mande la app)
    if (Permisos.Rol(user) != "alumno") return Results.Forbid();
    var alumnoId = Permisos.IdUsuario(user)!.Value;

    var practica = await context.Practicas.FindAsync(id);
    if (practica is null) return Results.NotFound("Práctica no encontrada");
    if (!practica.Activa) return Results.Conflict("Esta práctica ya no está disponible");

    // Evitar duplicados (mismo alumno misma práctica)
    var yaExiste = await context.PracticasRealizadas.AnyAsync(pr =>
        pr.AlumnoId == alumnoId && pr.PracticaId == id);

    if (yaExiste) return Results.Conflict("Ya has solicitado esta práctica");

    var prNueva = new PracticaRealizada
    {
        AlumnoId = alumnoId,
        PracticaId = id,
        Estado = "SOLICITADA",
        Ciudad = practica.Ciudad,
        FechaCreacion = DateTime.UtcNow
    };

    context.PracticasRealizadas.Add(prNueva);
    await context.SaveChangesAsync();

    return Results.Ok(new { prNueva.Id, prNueva.Estado });
});

app.MapGet("/api/ofertas/solicitudes", async (int? empresaId, int? autonomoId, int? alumnoId, ClaimsPrincipal user, TfgDbContext context) =>
{
    // Cada usuario solo ve sus solicitudes, pida lo que pida
    var rolUsuario = Permisos.Rol(user);
    var idUsuario = Permisos.IdUsuario(user);

    if (rolUsuario == "alumno") { alumnoId = idUsuario; empresaId = null; autonomoId = null; }
    else if (rolUsuario == "empresa") { empresaId = idUsuario; autonomoId = null; alumnoId = null; }
    else if (rolUsuario == "autonomo") { autonomoId = idUsuario; empresaId = null; alumnoId = null; }
    else return Results.Forbid();

    if (empresaId is null && autonomoId is null && alumnoId is null)
        return Results.BadRequest("Falta empresaId o autonomoId o alumnoId");

    var query =
        from pr in context.PracticasRealizadas.AsNoTracking()
        join p in context.Practicas.AsNoTracking() on pr.PracticaId equals p.Id
        select new
        {
            pr,
            p
        };

    // ✅ filtrar sobre entities (EF lo traduce bien)
    if (empresaId != null) query = query.Where(x => x.p.EmpresaId == empresaId);
    if (autonomoId != null) query = query.Where(x => x.p.AutonomoId == autonomoId);
    if (alumnoId != null) query = query.Where(x => x.pr.AlumnoId == alumnoId);

    var res = await query
        .OrderByDescending(x => x.pr.FechaCreacion)
        .Select(x => new SolicitudResponse(
            x.pr.Id,
            x.pr.AlumnoId,
            x.pr.PracticaId,
            x.pr.Estado,
            x.pr.FechaCreacion,
            x.pr.FechaInicio,
            x.pr.FechaFin,
            x.pr.Ciudad,
            x.pr.Puntuacion,
            x.pr.Valoracion,
            x.p.EmpresaId,
            x.p.AutonomoId,
            x.p.DescripcionPractica,
            x.p.NumeroDias,
            x.p.OficioId,
            context.Oficios.Where(o => o.Id == x.p.OficioId).Select(o => o.Nombre).FirstOrDefault()
        ))
        .ToListAsync();

    return Results.Ok(res);
});

app.MapPut("/api/solicitudes/{id:int}/estado", async (int id, CambiarEstadoRequest body, ClaimsPrincipal user, TfgDbContext context) =>
{
    var pr = await context.PracticasRealizadas.FindAsync(id);
    if (pr is null) return Results.NotFound("Solicitud no encontrada");

    var estado = (body.Estado ?? "").Trim().ToUpperInvariant();

    var validos = new[] { "ACEPTADA", "CANCELADA", "EN_CURSO", "FINALIZADA" };
    if (!validos.Contains(estado))
        return Results.BadRequest("Estado inválido. Usa 'ACEPTADA', 'CANCELADA', 'EN_CURSO' o 'FINALIZADA'.");

    var practica = await context.Practicas.FindAsync(pr.PracticaId);
    if (practica is null) return Results.NotFound("Práctica no encontrada");

    // El ofertante gestiona la solicitud; el alumno que la hizo solo puede cancelarla
    var esOfertante = Permisos.EsOfertanteDe(user, practica);
    var esAlumnoDeLaSolicitud = Permisos.Rol(user) == "alumno" && pr.AlumnoId == Permisos.IdUsuario(user);

    if (!esOfertante && !(esAlumnoDeLaSolicitud && estado == "CANCELADA"))
        return Results.Forbid();

    if (estado == "ACEPTADA")
    {
        if (pr.Estado != "SOLICITADA")
            return Results.Conflict("Solo se puede aceptar una solicitud en estado SOLICITADA.");

        if (!practica.Activa)
            return Results.Conflict("La práctica ya no está disponible");

        practica.Activa = false;
        pr.Estado = "ACEPTADA";
        pr.FechaInicio ??= DateTime.UtcNow;
    }
    else if (estado == "CANCELADA")
    {
        if (pr.Estado != "SOLICITADA")
        return Results.Conflict("Solo se puede CANCELAR si está SOLICITADA.");

        pr.Estado = "CANCELADA";
    }
    else if (estado == "EN_CURSO")
    {
        if (pr.Estado != "ACEPTADA")
            return Results.Conflict("Solo se puede poner EN_CURSO si está ACEPTADA.");

        pr.Estado = "EN_CURSO";
        pr.FechaInicio ??= DateTime.UtcNow;
    }
    else if (estado == "FINALIZADA")
    {
        if (pr.Estado != "EN_CURSO")
            return Results.Conflict("Solo se puede FINALIZAR si está EN_CURSO.");

        if (body.Puntuacion is null || body.Puntuacion < 1 || body.Puntuacion > 10)
            return Results.BadRequest("Puntuación debe estar entre 1 y 10");

        pr.Estado = "FINALIZADA";
        pr.FechaFin ??= DateTime.UtcNow;
        pr.Puntuacion = body.Puntuacion;
        pr.Valoracion = string.IsNullOrWhiteSpace(body.Valoracion) ? null : body.Valoracion.Trim();
    }

    await context.SaveChangesAsync();

    return Results.Ok(new { pr.Id, pr.Estado, PracticaActiva = practica.Activa });
});

app.MapGet("/api/ofertantes/{tipo}/{id:int}/valoracion", async (string tipo, int id, TfgDbContext context) =>
{
    tipo = tipo.Trim().ToLowerInvariant();

    if (tipo is not ("empresa" or "autonomo"))
        return Results.BadRequest("tipo debe ser empresa o autonomo");

    var practicasIds = tipo == "empresa"
        ? await context.Practicas
            .Where(p => p.EmpresaId == id)
            .Select(p => p.Id)
            .ToListAsync()
        : await context.Practicas
            .Where(p => p.AutonomoId == id)
            .Select(p => p.Id)
            .ToListAsync();

    var puntuaciones = await context.PracticasRealizadas
        .Where(pr => practicasIds.Contains(pr.PracticaId) && pr.Puntuacion != null)
        .Select(pr => pr.Puntuacion!.Value)
        .ToListAsync();

    if (puntuaciones.Count == 0)
    {
        return Results.Ok(new
        {
            media = (double?)null,
            numeroValoraciones = 0
        });
    }

    return Results.Ok(new
    {
        media = Math.Round(puntuaciones.Average(), 1),
        numeroValoraciones = puntuaciones.Count
    });
});

// =========================
//   REVISIÓN DE CONVENIOS
// =========================

// Recibe un PDF, extrae su texto y lo revisa con la checklist del convenio. El PDF no se guarda.
app.MapPost("/api/convenios/revisar", async (IFormFile archivo, ConvenioService convenios, ILogger<Program> logger, CancellationToken ct) =>
{
    if (archivo == null || archivo.Length == 0)
        return Results.BadRequest("No se ha recibido ningún archivo.");

    if (archivo.Length > ConvenioService.MaxBytes)
        return Results.BadRequest("El PDF no puede superar los 5 MB.");

    if (!archivo.FileName.EndsWith(".pdf", StringComparison.OrdinalIgnoreCase))
        return Results.BadRequest("El archivo debe ser un PDF.");

    string texto;
    try
    {
        using var ms = new MemoryStream();
        await archivo.CopyToAsync(ms, ct);
        ms.Position = 0;
        texto = ConvenioService.ExtraerTexto(ms);
    }
    catch (Exception ex)
    {
        logger.LogWarning(ex, "No se pudo leer el PDF");
        return Results.BadRequest("No se ha podido leer el PDF. Comprueba que no está dañado ni protegido con contraseña.");
    }

    if (texto.Length < ConvenioService.MinCaracteres)
        return Results.UnprocessableEntity("El PDF no contiene texto legible. Puede que sea un documento escaneado.");

    try
    {
        var revision = await convenios.RevisarAsync(texto, ct);
        return Results.Ok(revision);
    }
    catch (Exception ex)
    {
        logger.LogError(ex, "Error al revisar el convenio");
        return Results.Problem("No se ha podido revisar el convenio en este momento. Inténtalo de nuevo más tarde.", statusCode: 502);
    }
})
.DisableAntiforgery();

// =========================
//        CHAT CON IA
// =========================

app.MapPost("/api/chat", async (ChatRequest req, ChatService chat, ILogger<Program> logger, CancellationToken ct) =>
{
    if (req.Mensajes == null || req.Mensajes.Count == 0)
        return Results.BadRequest("No hay ningún mensaje.");

    var ultimo = req.Mensajes[^1];
    if (ultimo.Rol != "user" || string.IsNullOrWhiteSpace(ultimo.Texto))
        return Results.BadRequest("El último mensaje debe ser del usuario.");

    if (ultimo.Texto.Length > ChatService.MaxCaracteresMensaje)
        return Results.BadRequest($"El mensaje no puede superar los {ChatService.MaxCaracteresMensaje} caracteres.");

    try
    {
        var rol = (req.RolUsuario ?? "").Trim().ToLowerInvariant();
        var respuesta = await chat.ResponderAsync(rol, req.Mensajes, ct);
        return Results.Ok(new ChatResponse(respuesta));
    }
    catch (Exception ex)
    {
        logger.LogError(ex, "Error en el chat");
        return Results.Problem("El asistente no está disponible en este momento. Inténtalo de nuevo más tarde.", statusCode: 502);
    }
});

app.Run();
public record SetFotoRequest(string FotoUrl);
public record SetVideoRequest(string BlobName);
public record LoginRequest(string Role, string Email, string Password);

// =========================
//   PERMISOS (AUTORIZACIÓN)
// =========================

public static class Permisos
{
    public static int? IdUsuario(ClaimsPrincipal user) =>
        int.TryParse(user.FindFirstValue(ClaimTypes.NameIdentifier), out var id) ? id : null;

    public static string Rol(ClaimsPrincipal user) =>
        (user.FindFirstValue(ClaimTypes.Role) ?? "").ToLowerInvariant();

    public static bool EsUsuario(ClaimsPrincipal user, string rol, int id) =>
        Rol(user) == rol && IdUsuario(user) == id;

    // "alumnos" -> "alumno", "empresas" -> "empresa", "autonomos" -> "autonomo"
    public static string RolDeTipo(string tipo) =>
        (tipo ?? "").Trim().ToLowerInvariant() switch
        {
            "alumnos" => "alumno",
            "empresas" => "empresa",
            "autonomos" => "autonomo",
            var t => t
        };

    // ¿El usuario del token es la empresa o el autónomo que publicó la práctica?
    public static bool EsOfertanteDe(ClaimsPrincipal user, Practica practica)
    {
        var rol = Rol(user);
        var id = IdUsuario(user);
        return (rol == "empresa" && practica.EmpresaId == id)
            || (rol == "autonomo" && practica.AutonomoId == id);
    }

    // Filtro: el {id} de la ruta tiene que ser el del usuario del token.
    // El rol se indica, o se saca del {tipo} de la ruta (alumnos, empresas, autonomos).
    public static RouteHandlerBuilder SoloElPropio(this RouteHandlerBuilder endpoint, string? rol = null) =>
        endpoint.AddEndpointFilter(async (contexto, siguiente) =>
        {
            var http = contexto.HttpContext;
            var ruta = http.Request.RouteValues;

            var rolRequerido = rol ?? RolDeTipo(ruta["tipo"]?.ToString() ?? "");

            if (!int.TryParse(ruta["id"]?.ToString(), out var id) || !EsUsuario(http.User, rolRequerido, id))
                return Results.Forbid();

            return await siguiente(contexto);
        });
}