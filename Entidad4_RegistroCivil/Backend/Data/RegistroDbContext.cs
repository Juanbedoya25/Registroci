using Microsoft.EntityFrameworkCore;
using RegistroCivilLite.Backend.Models;

namespace RegistroCivilLite.Backend.Data;

public class RegistroDbContext : DbContext
{
    public RegistroDbContext(DbContextOptions<RegistroDbContext> options) : base(options) { }

    public DbSet<Persona> Personas => Set<Persona>();
    public DbSet<RegistroCivil> RegistrosCiviles => Set<RegistroCivil>();
    public DbSet<RegistroPersona> RegistroPersonas => Set<RegistroPersona>();
    public DbSet<Tramite> Tramites => Set<Tramite>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        // Clave compuesta para la tabla intermedia de participaciones
        modelBuilder.Entity<RegistroPersona>()
            .HasKey(rp => new { rp.RegistroId, rp.PersonaId, rp.RolParticipacion });

        modelBuilder.Entity<RegistroPersona>()
            .HasOne(rp => rp.Registro)
            .WithMany(r => r.Participantes)
            .HasForeignKey(rp => rp.RegistroId)
            .OnDelete(DeleteBehavior.Cascade);

        modelBuilder.Entity<RegistroPersona>()
            .HasOne(rp => rp.Persona)
            .WithMany()
            .HasForeignKey(rp => rp.PersonaId)
            .OnDelete(DeleteBehavior.Restrict);

        // Restricciones de unicidad
        modelBuilder.Entity<Persona>()
            .HasIndex(p => p.Identificacion)
            .IsUnique();

        modelBuilder.Entity<Persona>()
            .HasIndex(p => p.NombreUsuario)
            .IsUnique()
            .HasFilter("[nombre_usuario] IS NOT NULL");

        modelBuilder.Entity<RegistroCivil>()
            .HasIndex(r => r.NumeroInscripcion)
            .IsUnique();

        modelBuilder.Entity<Tramite>()
            .HasIndex(t => t.NumeroTramite)
            .IsUnique();

        modelBuilder.Entity<Tramite>()
            .HasIndex(t => t.CodigoCertificado)
            .IsUnique()
            .HasFilter("[codigo_certificado] IS NOT NULL");
    }
}
