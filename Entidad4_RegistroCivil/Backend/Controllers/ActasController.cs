using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using RegistroCivilLite.Backend.Data;
using RegistroCivilLite.Backend.Models;

namespace RegistroCivilLite.Backend.Controllers;

[ApiController]
[Route("api/[controller]")]
public class ActasController : ControllerBase
{
    private readonly RegistroDbContext _db;

    public ActasController(RegistroDbContext db)
    {
        _db = db;
    }

    public record ParticipanteInputDto(
        long PersonaId,
        string RolParticipacion // "Inscrito", "Madre", "Padre", "Contrayente", "Fallecido", "Testigo"
    );

    public record CrearActaDto(
        string TipoRegistro, // "Nacimiento", "Matrimonio", "Defuncion", "Disolucion"
        DateOnly FechaEvento,
        TimeOnly? HoraEvento,
        string? LugarEvento,
        string? AgenciaNombre,
        long UsuarioRegistraId,
        string? Observaciones,
        List<ParticipanteInputDto> Participantes
    );

    /// <summary>
    /// Lista todos los actos civiles registrados, incluyendo sus participantes asociados.
    /// </summary>
    [HttpGet]
    public async Task<IActionResult> Listar([FromQuery] string? tipo, [FromQuery] string? busqueda)
    {
        var query = _db.RegistrosCiviles
            .Include(r => r.UsuarioRegistra)
            .Include(r => r.Participantes)
                .ThenInclude(p => p.Persona)
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(tipo))
        {
            query = query.Where(r => r.TipoRegistro == tipo.Trim());
        }

        if (!string.IsNullOrWhiteSpace(busqueda))
        {
            var b = busqueda.Trim().ToLower();
            query = query.Where(r =>
                r.NumeroInscripcion.ToLower().Contains(b) ||
                (r.LugarEvento != null && r.LugarEvento.ToLower().Contains(b)) ||
                r.Participantes.Any(p => p.Persona != null && (p.Persona.Identificacion.Contains(b) || p.Persona.Nombres.ToLower().Contains(b) || p.Persona.Apellidos.ToLower().Contains(b)))
            );
        }

        var actas = await query
            .OrderByDescending(r => r.FechaInscripcion)
            .Select(r => new
            {
                r.RegistroId,
                r.TipoRegistro,
                r.NumeroInscripcion,
                r.FechaEvento,
                r.HoraEvento,
                r.LugarEvento,
                r.AgenciaNombre,
                r.FechaInscripcion,
                OperadorRegistra = r.UsuarioRegistra != null ? r.UsuarioRegistra.NombreCompleto : null,
                r.Observaciones,
                Participantes = r.Participantes.Select(p => new
                {
                    p.PersonaId,
                    Identificacion = p.Persona != null ? p.Persona.Identificacion : "",
                    NombreCompleto = p.Persona != null ? p.Persona.NombreCompleto : "",
                    p.RolParticipacion
                })
            })
            .ToListAsync();

        return Ok(new { success = true, total = actas.Count, data = actas });
    }

    /// <summary>
    /// Obtiene los detalles de un acta civil por su ID.
    /// </summary>
    [HttpGet("{id:long}")]
    public async Task<IActionResult> ObtenerPorId(long id)
    {
        var acta = await _db.RegistrosCiviles
            .Include(r => r.UsuarioRegistra)
            .Include(r => r.Participantes)
                .ThenInclude(p => p.Persona)
            .FirstOrDefaultAsync(r => r.RegistroId == id);

        if (acta == null)
            return NotFound(new { success = false, message = "Acta civil no encontrada." });

        return Ok(new
        {
            success = true,
            data = new
            {
                acta.RegistroId,
                acta.TipoRegistro,
                acta.NumeroInscripcion,
                acta.FechaEvento,
                acta.HoraEvento,
                acta.LugarEvento,
                acta.AgenciaNombre,
                acta.FechaInscripcion,
                OperadorRegistra = acta.UsuarioRegistra?.NombreCompleto,
                acta.Observaciones,
                Participantes = acta.Participantes.Select(p => new
                {
                    p.PersonaId,
                    Identificacion = p.Persona?.Identificacion,
                    NombreCompleto = p.Persona?.NombreCompleto,
                    p.RolParticipacion
                })
            }
        });
    }

    /// <summary>
    /// Registra un nuevo acto civil con sus respectivos participantes.
    /// </summary>
    [HttpPost]
    public async Task<IActionResult> Crear([FromBody] CrearActaDto dto)
    {
        if (string.IsNullOrWhiteSpace(dto.TipoRegistro) || dto.Participantes == null || dto.Participantes.Count == 0)
        {
            return BadRequest(new { success = false, message = "El tipo de registro y al menos un participante son requeridos." });
        }

        var operador = await _db.Personas.FindAsync(dto.UsuarioRegistraId);
        if (operador == null)
            return BadRequest(new { success = false, message = "El operador que registra no existe en la base de datos." });

        var prefijo = dto.TipoRegistro.ToUpper() switch
        {
            "NACIMIENTO" => "NAC",
            "MATRIMONIO" => "MAT",
            "DEFUNCION" => "DEF",
            "DISOLUCION" => "DIS",
            _ => "ACT"
        };

        var random = new Random().Next(1000, 9999);
        var numeroInscripcion = $"{prefijo}-{DateTime.UtcNow.Year}-{random}";

        var nuevoRegistro = new RegistroCivil
        {
            TipoRegistro = dto.TipoRegistro.Trim(),
            NumeroInscripcion = numeroInscripcion,
            FechaEvento = dto.FechaEvento,
            HoraEvento = dto.HoraEvento,
            LugarEvento = dto.LugarEvento?.Trim(),
            AgenciaNombre = dto.AgenciaNombre?.Trim() ?? "Agencia Matriz Central",
            UsuarioRegistraId = dto.UsuarioRegistraId,
            FechaInscripcion = DateOnly.FromDateTime(DateTime.UtcNow),
            Observaciones = dto.Observaciones?.Trim()
        };

        _db.RegistrosCiviles.Add(nuevoRegistro);
        await _db.SaveChangesAsync();

        // Agregar participantes
        foreach (var p in dto.Participantes)
        {
            var existePersona = await _db.Personas.AnyAsync(per => per.PersonaId == p.PersonaId);
            if (existePersona)
            {
                _db.RegistroPersonas.Add(new RegistroPersona
                {
                    RegistroId = nuevoRegistro.RegistroId,
                    PersonaId = p.PersonaId,
                    RolParticipacion = p.RolParticipacion.Trim()
                });
            }
        }

        await _db.SaveChangesAsync();

        return CreatedAtAction(nameof(ObtenerPorId), new { id = nuevoRegistro.RegistroId }, new
        {
            success = true,
            message = $"Acta de {dto.TipoRegistro} registrada exitosamente bajo inscripción #{numeroInscripcion}.",
            data = nuevoRegistro
        });
    }
}
