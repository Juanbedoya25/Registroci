using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using RegistroCivilLite.Backend.Data;
using RegistroCivilLite.Backend.Models;
using RegistroCivilLite.Backend.Services;

namespace RegistroCivilLite.Backend.Controllers;

[ApiController]
[Route("api/[controller]")]
public class PersonasController : ControllerBase
{
    private readonly RegistroDbContext _db;
    private readonly PasswordHasher<object> _hasher = new();

    public PersonasController(RegistroDbContext db)
    {
        _db = db;
    }

    public record PersonaInputDto(
        string Identificacion,
        string Nombres,
        string Apellidos,
        string? Sexo,
        DateOnly? FechaNacimiento,
        string? Correo,
        string? Telefono,
        string? DireccionTexto,
        string? NombreUsuario,
        string? Contrasena,
        string? Rol,
        bool? Activo
    );

    /// <summary>
    /// Lista personas y usuarios registrados, con filtro de búsqueda opcional.
    /// </summary>
    [HttpGet]
    public async Task<IActionResult> Listar([FromQuery] string? busqueda)
    {
        var query = _db.Personas.AsQueryable();

        if (!string.IsNullOrWhiteSpace(busqueda))
        {
            var b = busqueda.Trim().ToLower();
            query = query.Where(p =>
                p.Identificacion.Contains(b) ||
                p.Nombres.ToLower().Contains(b) ||
                p.Apellidos.ToLower().Contains(b) ||
                (p.NombreUsuario != null && p.NombreUsuario.ToLower().Contains(b)) ||
                (p.Correo != null && p.Correo.ToLower().Contains(b))
            );
        }

        var personas = await query
            .OrderByDescending(p => p.FechaRegistro)
            .Select(p => new
            {
                p.PersonaId,
                p.Identificacion,
                p.Nombres,
                p.Apellidos,
                p.NombreCompleto,
                p.Sexo,
                p.FechaNacimiento,
                p.Correo,
                p.Telefono,
                p.DireccionTexto,
                p.NombreUsuario,
                p.Rol,
                p.Activo,
                p.FechaRegistro
            })
            .ToListAsync();

        return Ok(new { success = true, total = personas.Count, data = personas });
    }

    /// <summary>
    /// Obtiene los detalles de una persona por su ID numérico.
    /// </summary>
    [HttpGet("{id:long}")]
    public async Task<IActionResult> ObtenerPorId(long id)
    {
        var p = await _db.Personas.FindAsync(id);
        if (p == null) return NotFound(new { success = false, message = "Persona no encontrada." });

        return Ok(new
        {
            success = true,
            data = new
            {
                p.PersonaId,
                p.Identificacion,
                p.Nombres,
                p.Apellidos,
                p.NombreCompleto,
                p.Sexo,
                p.FechaNacimiento,
                p.Correo,
                p.Telefono,
                p.DireccionTexto,
                p.NombreUsuario,
                p.Rol,
                p.Activo,
                p.FechaRegistro
            }
        });
    }

    /// <summary>
    /// Crea una nueva persona o usuario desde el panel administrativo.
    /// </summary>
    [HttpPost]
    public async Task<IActionResult> Crear([FromBody] PersonaInputDto dto)
    {
        if (string.IsNullOrWhiteSpace(dto.Identificacion) ||
            string.IsNullOrWhiteSpace(dto.Nombres) ||
            string.IsNullOrWhiteSpace(dto.Apellidos))
        {
            return BadRequest(new { success = false, message = "Cédula, nombres y apellidos son requeridos." });
        }

        var cedula = dto.Identificacion.Trim();
        if (!CedulaValidator.IsValid(cedula))
            return BadRequest(new { success = false, message = "El número de cédula no cumple con la validación ecuatoriana (Módulo 10)." });

        if (await _db.Personas.AnyAsync(p => p.Identificacion == cedula))
            return Conflict(new { success = false, message = $"Ya existe una persona con la cédula {cedula}." });

        var username = string.IsNullOrWhiteSpace(dto.NombreUsuario) ? null : dto.NombreUsuario.Trim();
        if (username != null && await _db.Personas.AnyAsync(p => p.NombreUsuario == username))
            return Conflict(new { success = false, message = $"El nombre de usuario '{username}' ya está en uso." });

        string? hash = null;
        if (!string.IsNullOrWhiteSpace(dto.Contrasena))
        {
            hash = _hasher.HashPassword(new object(), dto.Contrasena.Trim());
        }

        var persona = new Persona
        {
            Identificacion = cedula,
            Nombres = dto.Nombres.Trim(),
            Apellidos = dto.Apellidos.Trim(),
            Sexo = string.IsNullOrWhiteSpace(dto.Sexo) ? "O" : dto.Sexo.Trim().ToUpper()[..1],
            FechaNacimiento = dto.FechaNacimiento,
            Correo = string.IsNullOrWhiteSpace(dto.Correo) ? null : dto.Correo.Trim().ToLowerInvariant(),
            Telefono = string.IsNullOrWhiteSpace(dto.Telefono) ? null : dto.Telefono.Trim(),
            DireccionTexto = string.IsNullOrWhiteSpace(dto.DireccionTexto) ? null : dto.DireccionTexto.Trim(),
            NombreUsuario = username,
            ContrasenaHash = hash,
            Rol = string.IsNullOrWhiteSpace(dto.Rol) ? "Ciudadano" : dto.Rol.Trim(),
            Activo = dto.Activo ?? true,
            FechaRegistro = DateTime.UtcNow
        };

        _db.Personas.Add(persona);
        await _db.SaveChangesAsync();

        return CreatedAtAction(nameof(ObtenerPorId), new { id = persona.PersonaId }, new
        {
            success = true,
            message = "Persona creada exitosamente.",
            data = persona
        });
    }

    /// <summary>
    /// Actualiza los datos de una persona o usuario existente.
    /// </summary>
    [HttpPut("{id:long}")]
    public async Task<IActionResult> Actualizar(long id, [FromBody] PersonaInputDto dto)
    {
        var persona = await _db.Personas.FindAsync(id);
        if (persona == null) return NotFound(new { success = false, message = "Persona no encontrada." });

        if (!string.IsNullOrWhiteSpace(dto.Nombres)) persona.Nombres = dto.Nombres.Trim();
        if (!string.IsNullOrWhiteSpace(dto.Apellidos)) persona.Apellidos = dto.Apellidos.Trim();
        if (!string.IsNullOrWhiteSpace(dto.Sexo)) persona.Sexo = dto.Sexo.Trim().ToUpper()[..1];
        if (dto.FechaNacimiento.HasValue) persona.FechaNacimiento = dto.FechaNacimiento.Value;
        persona.Correo = string.IsNullOrWhiteSpace(dto.Correo) ? persona.Correo : dto.Correo.Trim().ToLowerInvariant();
        persona.Telefono = string.IsNullOrWhiteSpace(dto.Telefono) ? persona.Telefono : dto.Telefono.Trim();
        persona.DireccionTexto = string.IsNullOrWhiteSpace(dto.DireccionTexto) ? persona.DireccionTexto : dto.DireccionTexto.Trim();

        if (!string.IsNullOrWhiteSpace(dto.NombreUsuario))
        {
            var nuevoUsername = dto.NombreUsuario.Trim();
            if (nuevoUsername != persona.NombreUsuario && await _db.Personas.AnyAsync(p => p.NombreUsuario == nuevoUsername && p.PersonaId != id))
                return Conflict(new { success = false, message = $"El nombre de usuario '{nuevoUsername}' ya está en uso." });

            persona.NombreUsuario = nuevoUsername;
        }

        if (!string.IsNullOrWhiteSpace(dto.Contrasena))
        {
            persona.ContrasenaHash = _hasher.HashPassword(new object(), dto.Contrasena.Trim());
        }

        if (!string.IsNullOrWhiteSpace(dto.Rol)) persona.Rol = dto.Rol.Trim();
        if (dto.Activo.HasValue) persona.Activo = dto.Activo.Value;

        await _db.SaveChangesAsync();

        return Ok(new { success = true, message = "Datos actualizados exitosamente.", data = persona });
    }

    /// <summary>
    /// Desactiva a una persona del sistema (baja lógica).
    /// </summary>
    [HttpDelete("{id:long}")]
    public async Task<IActionResult> Eliminar(long id)
    {
        var persona = await _db.Personas.FindAsync(id);
        if (persona == null) return NotFound(new { success = false, message = "Persona no encontrada." });

        persona.Activo = false;
        await _db.SaveChangesAsync();

        return Ok(new { success = true, message = "Persona desactivada correctamente." });
    }
}
