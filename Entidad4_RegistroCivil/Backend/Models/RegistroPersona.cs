using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace RegistroCivilLite.Backend.Models;

[Table("registro_persona")]
public class RegistroPersona
{
    [Column("registro_id")]
    public long RegistroId { get; set; }

    [Column("persona_id")]
    public long PersonaId { get; set; }

    [Required]
    [MaxLength(30)]
    [Column("rol_participacion")]
    public string RolParticipacion { get; set; } = "Inscrito";

    [ForeignKey("RegistroId")]
    public virtual RegistroCivil? Registro { get; set; }

    [ForeignKey("PersonaId")]
    public virtual Persona? Persona { get; set; }
}
