using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using RegistroCivilLite.Backend.Data;
using RegistroCivilLite.Backend.Models;

namespace RegistroCivilLite.Backend.Controllers;

[ApiController]
[Route("api/[controller]")]
public class TramitesController : ControllerBase
{
    private readonly RegistroDbContext _db;

    public TramitesController(RegistroDbContext db)
    {
        _db = db;
    }

    public record SolicitarCedulaDto(
        long PersonaId,
        string? AgenciaNombre,
        string? Observaciones
    );

    public record ProcesarTramiteDto(
        long UsuarioOperadorId,
        string Accion, // "Finalizar", "Rechazar", "Aprobar", "En revisión"
        string? Observaciones
    );

    /// <summary>
    /// Permite al ciudadano solicitar una nueva emisión de cédula de identidad.
    /// Crea el trámite con estado 'Pendiente' y costo oficial ($16.00).
    /// </summary>
    [HttpPost("solicitar-cedula")]
    public async Task<IActionResult> SolicitarCedula([FromBody] SolicitarCedulaDto dto)
    {
        var persona = await _db.Personas.FindAsync(dto.PersonaId);
        if (persona == null)
            return NotFound(new { success = false, message = "La persona solicitante no existe." });

        // Verificar si ya tiene un trámite pendiente o en revisión
        var tramitePendiente = await _db.Tramites
            .FirstOrDefaultAsync(t => t.PersonaId == dto.PersonaId && (t.Estado == "Pendiente" || t.Estado == "En revisión"));

        if (tramitePendiente != null)
        {
            return BadRequest(new
            {
                success = false,
                message = $"Ya posee un trámite de cédula en curso (#{tramitePendiente.NumeroTramite}) con estado '{tramitePendiente.Estado}'."
            });
        }

        var random = new Random().Next(1000, 9999);
        var numeroTramite = $"TRM-{DateTime.UtcNow:yyyyMMdd}-{random}";

        var nuevoTramite = new Tramite
        {
            NumeroTramite = numeroTramite,
            PersonaId = dto.PersonaId,
            TipoTramite = "Emisión de Cédula",
            Estado = "Pendiente",
            Costo = 16.00m,
            PagoMonto = 16.00m,
            PagoMetodo = "Ventanilla / En línea",
            PagoReferencia = $"PAG-{random}-{DateTime.UtcNow:HHmmss}",
            AgenciaNombre = string.IsNullOrWhiteSpace(dto.AgenciaNombre) ? "Agencia Matriz Central" : dto.AgenciaNombre.Trim(),
            FechaSolicitud = DateTime.UtcNow,
            Observaciones = string.IsNullOrWhiteSpace(dto.Observaciones) ? "Solicitud ciudadana ingresada en plataforma virtual" : dto.Observaciones.Trim()
        };

        _db.Tramites.Add(nuevoTramite);
        await _db.SaveChangesAsync();

        return StatusCode(201, new
        {
            success = true,
            message = "Solicitud de cédula registrada exitosamente. Pendiente de emisión por un funcionario.",
            data = nuevoTramite
        });
    }

    /// <summary>
    /// Lista los trámites registrados. Si se proporciona personaId, filtra por ciudadano.
    /// </summary>
    [HttpGet]
    public async Task<IActionResult> Listar([FromQuery] long? personaId, [FromQuery] string? estado)
    {
        var query = _db.Tramites
            .Include(t => t.Persona)
            .Include(t => t.UsuarioAsignado)
            .AsQueryable();

        if (personaId.HasValue && personaId.Value > 0)
        {
            query = query.Where(t => t.PersonaId == personaId.Value);
        }

        if (!string.IsNullOrWhiteSpace(estado))
        {
            query = query.Where(t => t.Estado == estado.Trim());
        }

        var tramites = await query
            .OrderByDescending(t => t.FechaSolicitud)
            .Select(t => new
            {
                t.TramiteId,
                t.NumeroTramite,
                t.PersonaId,
                Ciudadano = new
                {
                    t.Persona!.Identificacion,
                    t.Persona.NombreCompleto,
                    t.Persona.Correo,
                    t.Persona.Telefono
                },
                t.TipoTramite,
                t.Estado,
                t.Costo,
                t.PagoMonto,
                t.PagoMetodo,
                t.PagoReferencia,
                t.CodigoCertificado,
                t.AgenciaNombre,
                t.UsuarioAsignadoId,
                Operador = t.UsuarioAsignado != null ? t.UsuarioAsignado.NombreCompleto : null,
                t.FechaSolicitud,
                t.FechaResolucion,
                t.Observaciones
            })
            .ToListAsync();

        return Ok(new { success = true, total = tramites.Count, data = tramites });
    }

    /// <summary>
    /// Procesa y resuelve un trámite (Aprobar, Finalizar o Rechazar).
    /// Al finalizar, genera automáticamente el código de certificado oficial de la cédula.
    /// </summary>
    [HttpPut("{id:long}/procesar")]
    public async Task<IActionResult> Procesar(long id, [FromBody] ProcesarTramiteDto dto)
    {
        var tramite = await _db.Tramites.Include(t => t.Persona).FirstOrDefaultAsync(t => t.TramiteId == id);
        if (tramite == null)
            return NotFound(new { success = false, message = "Trámite no encontrado." });

        var operador = await _db.Personas.FindAsync(dto.UsuarioOperadorId);
        if (operador == null)
            return BadRequest(new { success = false, message = "El funcionario asignado no existe." });

        var accion = dto.Accion.Trim();
        tramite.UsuarioAsignadoId = dto.UsuarioOperadorId;
        tramite.FechaResolucion = DateTime.UtcNow;

        if (accion.Equals("Finalizar", StringComparison.OrdinalIgnoreCase) ||
            accion.Equals("Aprobar", StringComparison.OrdinalIgnoreCase))
        {
            tramite.Estado = "Finalizado";
            var cedula = tramite.Persona?.Identificacion ?? "0000000000";
            tramite.CodigoCertificado = $"CED-{cedula}-{DateTime.UtcNow:yyyyMMddHHmmss}";
            tramite.Observaciones = string.IsNullOrWhiteSpace(dto.Observaciones)
                ? $"Cédula aprobada y emitida por {operador.NombreCompleto}."
                : dto.Observaciones.Trim();
        }
        else if (accion.Equals("Rechazar", StringComparison.OrdinalIgnoreCase))
        {
            tramite.Estado = "Rechazado";
            tramite.Observaciones = string.IsNullOrWhiteSpace(dto.Observaciones)
                ? $"Trámite rechazado por {operador.NombreCompleto}."
                : dto.Observaciones.Trim();
        }
        else
        {
            tramite.Estado = "En revisión";
            tramite.Observaciones = dto.Observaciones?.Trim() ?? "En proceso de verificación de identidad dactilar y biométrica.";
        }

        await _db.SaveChangesAsync();

        return Ok(new
        {
            success = true,
            message = $"Trámite #{tramite.NumeroTramite} actualizado a estado '{tramite.Estado}'.",
            data = tramite
        });
    }
}
