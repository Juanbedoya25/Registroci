using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Text.Json.Serialization;

namespace RegistroCivilLite.Backend.Models;

[Table("persona")]
public class Persona
{
    [Key]
    [Column("persona_id")]
    public long PersonaId { get; set; }

    [Required]
    [MaxLength(20)]
    [Column("identificacion")]
    public string Identificacion { get; set; } = string.Empty;

    [Required]
    [MaxLength(100)]
    [Column("nombres")]
    public string Nombres { get; set; } = string.Empty;

    [Required]
    [MaxLength(100)]
    [Column("apellidos")]
    public string Apellidos { get; set; } = string.Empty;

    [Required]
    [MaxLength(1)]
    [Column("sexo")]
    public string Sexo { get; set; } = "O";

    [Column("fecha_nacimiento")]
    public DateOnly? FechaNacimiento { get; set; }

    [MaxLength(120)]
    [Column("correo")]
    public string? Correo { get; set; }

    [MaxLength(20)]
    [Column("telefono")]
    public string? Telefono { get; set; }

    [MaxLength(200)]
    [Column("direccion_texto")]
    public string? DireccionTexto { get; set; }

    [MaxLength(50)]
    [Column("nombre_usuario")]
    public string? NombreUsuario { get; set; }

    [MaxLength(255)]
    [Column("contrasena_hash")]
    public string? ContrasenaHash { get; set; }

    [MaxLength(30)]
    [Column("rol")]
    public string? Rol { get; set; } = "Ciudadano";

    [Column("activo")]
    public bool Activo { get; set; } = true;

    [Column("fecha_registro")]
    public DateTime FechaRegistro { get; set; } = DateTime.UtcNow;

    [NotMapped]
    public string NombreCompleto => $"{Nombres} {Apellidos}".Trim();
}
