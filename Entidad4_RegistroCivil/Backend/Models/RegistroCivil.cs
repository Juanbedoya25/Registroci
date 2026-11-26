using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace RegistroCivilLite.Backend.Models;

[Table("registro_civil")]
public class RegistroCivil
{
    [Key]
    [Column("registro_id")]
    public long RegistroId { get; set; }

    [Required]
    [MaxLength(30)]
    [Column("tipo_registro")]
    public string TipoRegistro { get; set; } = "Nacimiento";

    [Required]
    [MaxLength(30)]
    [Column("numero_inscripcion")]
    public string NumeroInscripcion { get; set; } = string.Empty;

    [Required]
    [Column("fecha_evento")]
    public DateOnly FechaEvento { get; set; }

    [Column("hora_evento")]
    public TimeOnly? HoraEvento { get; set; }

    [MaxLength(200)]
    [Column("lugar_evento")]
    public string? LugarEvento { get; set; }

    [MaxLength(120)]
    [Column("agencia_nombre")]
    public string? AgenciaNombre { get; set; }

    [Required]
    [Column("usuario_registra_id")]
    public long UsuarioRegistraId { get; set; }

    [Column("fecha_inscripcion")]
    public DateOnly FechaInscripcion { get; set; } = DateOnly.FromDateTime(DateTime.UtcNow);

    [MaxLength(500)]
    [Column("observaciones")]
    public string? Observaciones { get; set; }

    [ForeignKey("UsuarioRegistraId")]
    public virtual Persona? UsuarioRegistra { get; set; }

    public virtual ICollection<RegistroPersona> Participantes { get; set; } = new List<RegistroPersona>();
}
