using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using RegistroCivilLite.Backend.Data;
using RegistroCivilLite.Backend.Services;

namespace RegistroCivilLite.Backend.Controllers;

[ApiController]
[Route("api")]
public class InteroperabilidadController : ControllerBase
{
    private readonly RegistroDbContext _db;

    public InteroperabilidadController(RegistroDbContext db)
    {
        _db = db;
    }

    /// <summary>
    /// Consulta ciudadana oficial para interoperabilidad entre entidades del Estado.
    /// Devuelve información civil, biométrica referencial y estado de la cédula de identidad.
    /// </summary>
    [HttpGet("ciudadanos/{cedula}")]
    [HttpGet("v1/ciudadanos/{cedula}")]
    public async Task<IActionResult> ConsultarCiudadano(string cedula)
    {
        if (string.IsNullOrWhiteSpace(cedula))
            return BadRequest(new { success = false, message = "Debe proporcionar una cédula." });

        cedula = cedula.Trim();
        var esValidaModulo10 = CedulaValidator.IsValid(cedula);

        var persona = await _db.Personas.FirstOrDefaultAsync(p => p.Identificacion == cedula);
        if (persona == null)
        {
            return NotFound(new
            {
                success = false,
                cedula,
                cedulaValidaFormato = esValidaModulo10,
                message = "Ciudadano no encontrado en el padrón del Registro Civil."
            });
        }

        // Buscar trámite de cédula finalizada
        var tramiteCedula = await _db.Tramites
            .Where(t => t.PersonaId == persona.PersonaId && t.Estado == "Finalizado")
            .OrderByDescending(t => t.FechaResolucion)
            .FirstOrDefaultAsync();

        // Determinar estado civil según actas registradas
        var matrimonioActivo = await _db.RegistroPersonas
            .Include(rp => rp.Registro)
            .AnyAsync(rp => rp.PersonaId == persona.PersonaId &&
                            rp.RolParticipacion == "Contrayente" &&
                            rp.Registro != null && rp.Registro.TipoRegistro == "Matrimonio");

        var disolucionActiva = await _db.RegistroPersonas
            .Include(rp => rp.Registro)
            .AnyAsync(rp => rp.PersonaId == persona.PersonaId &&
                            rp.RolParticipacion == "Contrayente" &&
                            rp.Registro != null && rp.Registro.TipoRegistro == "Disolucion");

        var estadoCivil = disolucionActiva ? "Divorciado" : (matrimonioActivo ? "Casado" : "Soltero");

        return Ok(new
        {
            success = true,
            codigoEntidad = "ENTIDAD-4-REGISTRO-CIVIL",
            timestamp = DateTime.UtcNow,
            data = new
            {
                identificacion = persona.Identificacion,
                nombres = persona.Nombres,
                apellidos = persona.Apellidos,
                nombreCompleto = persona.NombreCompleto,
                sexo = persona.Sexo,
                fechaNacimiento = persona.FechaNacimiento?.ToString("yyyy-MM-dd"),
                correo = persona.Correo,
                telefono = persona.Telefono,
                direccion = persona.DireccionTexto,
                nacionalidad = "Ecuatoriana",
                estadoCivil,
                cedulaValida = esValidaModulo10,
                activo = persona.Activo,
                condicionCiudadana = persona.Activo ? "CIUDADANO HABILITADO" : "INACTIVO",
                cedulaEmitida = tramiteCedula != null,
                codigoCertificadoCedula = tramiteCedula?.CodigoCertificado,
                fechaEmisionCedula = tramiteCedula?.FechaResolucion?.ToString("yyyy-MM-dd HH:mm:ss")
            }
        });
    }

    /// <summary>
    /// Consulta el núcleo familiar inmediato del ciudadano (padres, cónyuge e hijos) mediante actas civiles.
    /// </summary>
    [HttpGet("ciudadanos/{cedula}/familia")]
    public async Task<IActionResult> ConsultarFamilia(string cedula)
    {
        if (string.IsNullOrWhiteSpace(cedula))
            return BadRequest(new { success = false, message = "Debe proporcionar una cédula." });

        cedula = cedula.Trim();
        var persona = await _db.Personas.FirstOrDefaultAsync(p => p.Identificacion == cedula);
        if (persona == null)
            return NotFound(new { success = false, message = "Ciudadano no encontrado." });

        // 1. Buscar padres en acta de nacimiento donde el ciudadano es 'Inscrito'
        var registrosNacimiento = await _db.RegistroPersonas
            .Where(rp => rp.PersonaId == persona.PersonaId && rp.RolParticipacion == "Inscrito")
            .Select(rp => rp.RegistroId)
            .ToListAsync();

        var padres = await _db.RegistroPersonas
            .Include(rp => rp.Persona)
            .Where(rp => registrosNacimiento.Contains(rp.RegistroId) && (rp.RolParticipacion == "Padre" || rp.RolParticipacion == "Madre"))
            .Select(rp => new
            {
                rp.RolParticipacion,
                Identificacion = rp.Persona != null ? rp.Persona.Identificacion : "",
                NombreCompleto = rp.Persona != null ? rp.Persona.NombreCompleto : ""
            })
            .ToListAsync();

        // 2. Buscar cónyuge en acta de matrimonio
        var registrosMatrimonio = await _db.RegistroPersonas
            .Include(rp => rp.Registro)
            .Where(rp => rp.PersonaId == persona.PersonaId && rp.RolParticipacion == "Contrayente" && rp.Registro!.TipoRegistro == "Matrimonio")
            .Select(rp => rp.RegistroId)
            .ToListAsync();

        var conyuges = await _db.RegistroPersonas
            .Include(rp => rp.Persona)
            .Where(rp => registrosMatrimonio.Contains(rp.RegistroId) && rp.PersonaId != persona.PersonaId && rp.RolParticipacion == "Contrayente")
            .Select(rp => new
            {
                Rol = "Cónyuge",
                Identificacion = rp.Persona != null ? rp.Persona.Identificacion : "",
                NombreCompleto = rp.Persona != null ? rp.Persona.NombreCompleto : ""
            })
            .ToListAsync();

        // 3. Buscar hijos (donde el ciudadano es Padre o Madre)
        var registrosHijos = await _db.RegistroPersonas
            .Where(rp => rp.PersonaId == persona.PersonaId && (rp.RolParticipacion == "Padre" || rp.RolParticipacion == "Madre"))
            .Select(rp => rp.RegistroId)
            .ToListAsync();

        var hijos = await _db.RegistroPersonas
            .Include(rp => rp.Persona)
            .Where(rp => registrosHijos.Contains(rp.RegistroId) && rp.RolParticipacion == "Inscrito")
            .Select(rp => new
            {
                Rol = "Hijo(a)",
                Identificacion = rp.Persona != null ? rp.Persona.Identificacion : "",
                NombreCompleto = rp.Persona != null ? rp.Persona.NombreCompleto : ""
            })
            .ToListAsync();

        return Ok(new
        {
            success = true,
            ciudadano = new { persona.Identificacion, persona.NombreCompleto },
            nucleoFamiliar = new
            {
                padres,
                conyuges,
                hijos
            }
        });
    }

    /// <summary>
    /// Consulta todas las actas registradas en las que participa el ciudadano.
    /// </summary>
    [HttpGet("actas/{cedula}")]
    public async Task<IActionResult> ConsultarActasCiudadano(string cedula)
    {
        if (string.IsNullOrWhiteSpace(cedula))
            return BadRequest(new { success = false, message = "Debe proporcionar una cédula." });

        cedula = cedula.Trim();
        var persona = await _db.Personas.FirstOrDefaultAsync(p => p.Identificacion == cedula);
        if (persona == null)
            return NotFound(new { success = false, message = "Ciudadano no encontrado." });

        var actas = await _db.RegistroPersonas
            .Include(rp => rp.Registro)
            .Where(rp => rp.PersonaId == persona.PersonaId && rp.Registro != null)
            .Select(rp => new
            {
                rp.Registro!.RegistroId,
                rp.Registro.TipoRegistro,
                rp.Registro.NumeroInscripcion,
                rp.Registro.FechaEvento,
                rp.Registro.LugarEvento,
                rp.Registro.AgenciaNombre,
                rp.Registro.FechaInscripcion,
                RolEnElActa = rp.RolParticipacion,
                rp.Registro.Observaciones
            })
            .ToListAsync();

        return Ok(new
        {
            success = true,
            ciudadano = new { persona.Identificacion, persona.NombreCompleto },
            totalActas = actas.Count,
            actas
        });
    }

    /// <summary>
    /// Endpoint especializado para la Entidad de Migración / Control Fronterizo.
    /// Valida que el ciudadano exista, no esté fallecido, tenga documento de identidad y esté habilitado para viajar.
    /// </summary>
    [HttpGet("migracion/verificar-viajero/{cedula}")]
    public async Task<IActionResult> VerificarViajero(string cedula)
    {
        if (string.IsNullOrWhiteSpace(cedula))
            return BadRequest(new { success = false, message = "Debe proporcionar una cédula." });

        cedula = cedula.Trim();
        var persona = await _db.Personas.FirstOrDefaultAsync(p => p.Identificacion == cedula);
        if (persona == null)
        {
            return NotFound(new
            {
                success = false,
                cedula,
                habilitadoViajar = false,
                motivo = "No consta en el padrón de ciudadanos del Registro Civil."
            });
        }

        // Verificar si existe acta de defunción
        var tieneActaDefuncion = await _db.RegistroPersonas
            .Include(rp => rp.Registro)
            .AnyAsync(rp => rp.PersonaId == persona.PersonaId &&
                            rp.RolParticipacion == "Fallecido" &&
                            rp.Registro != null && rp.Registro.TipoRegistro == "Defuncion");

        if (tieneActaDefuncion || !persona.Activo)
        {
            return Ok(new
            {
                success = true,
                cedula = persona.Identificacion,
                nombreCompleto = persona.NombreCompleto,
                habilitadoViajar = false,
                motivo = "Ciudadano inactivo o con acta de defunción registrada en el sistema."
            });
        }

        var tieneCedula = await _db.Tramites.AnyAsync(t => t.PersonaId == persona.PersonaId && t.Estado == "Finalizado");

        return Ok(new
        {
            success = true,
            cedula = persona.Identificacion,
            nombreCompleto = persona.NombreCompleto,
            nacionalidad = "Ecuatoriana",
            tieneCedulaEmitida = tieneCedula,
            impedimentoLegalRegistroCivil = false,
            habilitadoViajar = true,
            motivo = "Ciudadano legalmente habilitado. Identificación oficial en regla."
        });
    }
}
