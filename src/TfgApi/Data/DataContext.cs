using Microsoft.EntityFrameworkCore;
using TfgApi.Models;

namespace TfgApi.Data;

public class TfgDbContext : DbContext
{
    public TfgDbContext(DbContextOptions<TfgDbContext> options) : base(options)
    {
    }

    public DbSet<Alumno> Alumnos => Set<Alumno>();
    public DbSet<Autonomo> Autonomos => Set<Autonomo>();
    public DbSet<Empresa> Empresas => Set<Empresa>();
    public DbSet<Practica> Practicas => Set<Practica>();
    public DbSet<PracticaRealizada> PracticasRealizadas => Set<PracticaRealizada>();
    public DbSet<FotoEstablecimiento> FotosEstablecimiento => Set<FotoEstablecimiento>();
    public DbSet<Oficio> Oficios => Set<Oficio>();
    public DbSet<PreguntaFrecuente> PreguntasFrecuentes => Set<PreguntaFrecuente>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

    
        modelBuilder.Entity<Alumno>().ToTable("Alumnos");
        modelBuilder.Entity<Autonomo>().ToTable("Autonomos");
        modelBuilder.Entity<Empresa>().ToTable("Empresas");
        modelBuilder.Entity<Practica>().ToTable("Practicas");
        modelBuilder.Entity<PracticaRealizada>().ToTable("PracticasRealizadas");
        modelBuilder.Entity<Oficio>().ToTable("Oficios");
        modelBuilder.Entity<PreguntaFrecuente>().ToTable("PreguntasFrecuentes");

    
        modelBuilder.Entity<Practica>()
            .HasCheckConstraint("CK_Practicas_Origen",
                "([EmpresaId] IS NOT NULL AND [AutonomoId] IS NULL) OR ([EmpresaId] IS NULL AND [AutonomoId] IS NOT NULL)");

        // UNIQUE (AlumnoId, PracticaId) en PracticasRealizadas (en SQL ya lo tienes).
        modelBuilder.Entity<PracticaRealizada>()
            .HasIndex(x => new { x.AlumnoId, x.PracticaId })
            .IsUnique();

        modelBuilder.Entity<FotoEstablecimiento>().ToTable("FotosEstablecimiento");

        modelBuilder.Entity<FotoEstablecimiento>()
            .HasCheckConstraint("CK_FotosEstablecimiento_Origen",
                "([EmpresaId] IS NOT NULL AND [AutonomoId] IS NULL) OR ([EmpresaId] IS NULL AND [AutonomoId] IS NOT NULL)");
    }
}