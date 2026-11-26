using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace RegistroCivilLite.Backend.Models;

[Table("tramite")]
public class Tramite
{
    [Key]
    [Column("tramite_id")]
    public long TramiteId { get; set; }

    [Required]
    [MaxLength(30)]
    [Column("numero_tramite")]
    public string NumeroTramite { get; set; } = string.Empty;

    [Required]
    [Column("persona_id")]
    public long PersonaId { get; set; }

    [Required]
    [MaxLength(100)]
    [Column("tipo_tramite")]
    public string TipoTramite { get; set; } = "Emisión de Cédula";

    [Required]
    [MaxLength(30)]
    [Column("estado")]
    public string Estado { get; set; } = "Pendiente";

    [Column("costo", TypeName = "decimal(10,2)")]
    public decimal Costo { get; set; } = 0.00m;

    [Column("pago_monto", TypeName = "decimal(10,2)")]
    public decimal? PagoMonto { get; set; }

    [MaxLength(30)]
    [Column("pago_metodo")]
    public string? PagoMetodo { get; set; }

    [MaxLength(100)]
    [Column("pago_referencia")]
    public string? PagoReferencia { get; set; }

    [MaxLength(40)]
    [Column("codigo_certificado")]
    public string? CodigoCertificado { get; set; }

    [Column("registro_id")]
    public long? RegistroId { get; set; }

    [MaxLength(120)]
    [Column("agencia_nombre")]
    public string? AgenciaNombre { get; set; }

    [Column("usuario_asignado_id")]
    public long? UsuarioAsignadoId { get; set; }

    [Column("fecha_solicitud")]
    public DateTime FechaSolicitud { get; set; } = DateTime.UtcNow;

    [Column("fecha_resolucion")]
    public DateTime? FechaResolucion { get; set; }

    [MaxLength(500)]
    [Column("observaciones")]
    public string? Observaciones { get; set; }

    [ForeignKey("PersonaId")]
    public virtual Persona? Persona { get; set; }

    [ForeignKey("RegistroId")]
    public virtual RegistroCivil? Registro { get; set; }

    [ForeignKey("UsuarioAsignadoId")]
    public virtual Persona? UsuarioAsignado { get; set; }
}
