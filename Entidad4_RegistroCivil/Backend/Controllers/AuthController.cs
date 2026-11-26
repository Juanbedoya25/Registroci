using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using RegistroCivilLite.Backend.Data;
using RegistroCivilLite.Backend.Models;
using RegistroCivilLite.Backend.Services;

namespace RegistroCivilLite.Backend.Controllers;

[ApiController]
[Route("api/[controller]")]
public class AuthController : ControllerBase
{
    private readonly RegistroDbContext _db;
    private readonly IConfiguration _config;
    private readonly PasswordHasher<object> _hasher = new();

    public AuthController(RegistroDbContext db, IConfiguration config)
    {
        _db = db;
        _config = config;
    }

    public class LoginRequest
    {
        public string? Username { get; set; }
        public string? UsernameOrCedula { get; set; }
        public string Password { get; set; } = string.Empty;

        public string Identificador => !string.IsNullOrWhiteSpace(Username)
            ? Username.Trim()
            : (UsernameOrCedula?.Trim() ?? string.Empty);
    }
    public record RegistroRequest(
        string Identificacion,
        string Nombres,
        string Apellidos,
        string? Sexo,
        DateOnly? FechaNacimiento,
        string? Correo,
        string? Telefono,
        string? DireccionTexto,
        string? NombreUsuario,
        string Password
    );

    /// <summary>
    /// Inicio de sesión para Ciudadano, Administrador, Funcionario o Supervisor.
    /// Acepta nombre de usuario o número de cédula.
    /// Valida contraseñas en texto plano (como '12345' desde SSMS) o hashes PBKDF2.
    /// </summary>
    [HttpPost("login")]
    [HttpPost("/api/v1/auth/login")]
    public async Task<IActionResult> Login([FromBody] LoginRequest req)
    {
        if (string.IsNullOrWhiteSpace(req.Identificador) || string.IsNullOrWhiteSpace(req.Password))
            return BadRequest(new { success = false, message = "El usuario o cédula (username / usernameOrCedula) y la contraseña son obligatorios." });

        var persona = await _db.Personas
            .FirstOrDefaultAsync(p => p.Activo && (p.NombreUsuario == req.Identificador || p.Identificacion == req.Identificador));

        if (persona == null)
            return Unauthorized(new { success = false, message = "Credenciales incorrectas o usuario inactivo." });

        if (!VerifyPassword(req.Password, persona.ContrasenaHash))
            return Unauthorized(new { success = false, message = "Credenciales incorrectas o usuario inactivo." });

        var token = GenerateJwtToken(persona);

        return Ok(new
        {
            success = true,
            message = "Inicio de sesión exitoso.",
            token,
            usuario = new
            {
                personaId = persona.PersonaId,
                identificacion = persona.Identificacion,
                nombres = persona.Nombres,
                apellidos = persona.Apellidos,
                nombreCompleto = persona.NombreCompleto,
                nombreUsuario = persona.NombreUsuario,
                rol = persona.Rol ?? "Ciudadano",
                correo = persona.Correo,
                telefono = persona.Telefono,
                direccionTexto = persona.DireccionTexto,
                sexo = persona.Sexo,
                fechaNacimiento = persona.FechaNacimiento?.ToString("yyyy-MM-dd")
            }
        });
    }

    /// <summary>
    /// Registro ciudadano público desde cero (sin requerir correo ni código de verificación).
    /// Valida cédula Módulo 10, unicidad de identificación y usuario, y genera acceso inmediato.
    /// </summary>
    [HttpPost("registro")]
    [HttpPost("/api/v1/auth/registro")]
    public async Task<IActionResult> Registro([FromBody] RegistroRequest req)
    {
        if (string.IsNullOrWhiteSpace(req.Identificacion) ||
            string.IsNullOrWhiteSpace(req.Nombres) ||
            string.IsNullOrWhiteSpace(req.Apellidos) ||
            string.IsNullOrWhiteSpace(req.Password))
        {
            return BadRequest(new { success = false, message = "Cédula, nombres, apellidos y contraseña son obligatorios." });
        }

        var cedula = req.Identificacion.Trim();

        // 1. Validar cédula ecuatoriana Módulo 10
        if (!CedulaValidator.IsValid(cedula))
            return BadRequest(new { success = false, message = "El número de cédula ingresado no es válido según el algoritmo oficial ecuatoriano (Módulo 10)." });

        // 2. Verificar que no exista la cédula
        var existeCedula = await _db.Personas.AnyAsync(p => p.Identificacion == cedula);
        if (existeCedula)
            return Conflict(new { success = false, message = $"Ya existe un registro con la cédula {cedula}." });

        // 3. Normalizar nombre de usuario (si no se envía, se usa la cédula)
        var username = string.IsNullOrWhiteSpace(req.NombreUsuario) ? cedula : req.NombreUsuario.Trim();
        var existeUsuario = await _db.Personas.AnyAsync(p => p.NombreUsuario == username);
        if (existeUsuario)
            return Conflict(new { success = false, message = $"El nombre de usuario '{username}' ya se encuentra ocupado." });

        // 4. Crear entidad Persona con rol Ciudadano
        var nuevaPersona = new Persona
        {
            Identificacion = cedula,
            Nombres = req.Nombres.Trim(),
            Apellidos = req.Apellidos.Trim(),
            Sexo = string.IsNullOrWhiteSpace(req.Sexo) ? "O" : req.Sexo.Trim().ToUpper()[..1],
            FechaNacimiento = req.FechaNacimiento,
            Correo = string.IsNullOrWhiteSpace(req.Correo) ? null : req.Correo.Trim().ToLowerInvariant(),
            Telefono = string.IsNullOrWhiteSpace(req.Telefono) ? null : req.Telefono.Trim(),
            DireccionTexto = string.IsNullOrWhiteSpace(req.DireccionTexto) ? null : req.DireccionTexto.Trim(),
            NombreUsuario = username,
            ContrasenaHash = _hasher.HashPassword(new object(), req.Password),
            Rol = "Ciudadano",
            Activo = true,
            FechaRegistro = DateTime.UtcNow
        };

        _db.Personas.Add(nuevaPersona);
        await _db.SaveChangesAsync();

        var token = GenerateJwtToken(nuevaPersona);

        return StatusCode(201, new
        {
            success = true,
            message = "Registro completado exitosamente. Ahora puede acceder a los servicios del Registro Civil.",
            token,
            usuario = new
            {
                personaId = nuevaPersona.PersonaId,
                identificacion = nuevaPersona.Identificacion,
                nombres = nuevaPersona.Nombres,
                apellidos = nuevaPersona.Apellidos,
                nombreCompleto = nuevaPersona.NombreCompleto,
                nombreUsuario = nuevaPersona.NombreUsuario,
                rol = nuevaPersona.Rol,
                correo = nuevaPersona.Correo
            }
        });
    }

    /// <summary>
    /// Devuelve el perfil del usuario actual según su token JWT o ID.
    /// </summary>
    [HttpGet("perfil/{id:long}")]
    public async Task<IActionResult> ObtenerPerfil(long id)
    {
        var persona = await _db.Personas.FindAsync(id);
        if (persona == null) return NotFound(new { success = false, message = "Usuario no encontrado." });

        return Ok(new
        {
            success = true,
            usuario = new
            {
                personaId = persona.PersonaId,
                identificacion = persona.Identificacion,
                nombres = persona.Nombres,
                apellidos = persona.Apellidos,
                nombreCompleto = persona.NombreCompleto,
                nombreUsuario = persona.NombreUsuario,
                rol = persona.Rol,
                correo = persona.Correo,
                telefono = persona.Telefono,
                direccionTexto = persona.DireccionTexto,
                sexo = persona.Sexo,
                fechaNacimiento = persona.FechaNacimiento?.ToString("yyyy-MM-dd"),
                activo = persona.Activo
            }
        });
    }

    private static bool VerifyPassword(string inputPassword, string? storedPasswordOrHash)
    {
        if (string.IsNullOrEmpty(storedPasswordOrHash)) return false;

        // Soporte para claves en texto plano ('12345' ingresado por query manual en SSMS)
        if (inputPassword == storedPasswordOrHash) return true;

        // Soporte para hashes de ASP.NET Identity (PBKDF2)
        try
        {
            var hasher = new PasswordHasher<object>();
            var res = hasher.VerifyHashedPassword(new object(), storedPasswordOrHash, inputPassword);
            if (res != PasswordVerificationResult.Failed) return true;
        }
        catch
        {
            // Ignorar formato no base64
        }

        return false;
    }

    private string GenerateJwtToken(Persona persona)
    {
        var keyStr = _config["Jwt:Key"] ?? "RegistroCivilLite_UltraSecretJwtSigningKey_2026_Secure!";
        var issuer = _config["Jwt:Issuer"] ?? "RegistroCivilLite";
        var audience = _config["Jwt:Audience"] ?? "RegistroCivilLiteApp";

        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(keyStr));
        var creds = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

        var claims = new[]
        {
            new Claim(ClaimTypes.NameIdentifier, persona.PersonaId.ToString()),
            new Claim(ClaimTypes.Name, persona.NombreUsuario ?? persona.Identificacion),
            new Claim(ClaimTypes.Role, persona.Rol ?? "Ciudadano"),
            new Claim("identificacion", persona.Identificacion),
            new Claim("nombres", persona.Nombres),
            new Claim("apellidos", persona.Apellidos)
        };

        var token = new JwtSecurityToken(
            issuer: issuer,
            audience: audience,
            claims: claims,
            expires: DateTime.UtcNow.AddDays(7),
            signingCredentials: creds
        );

        return new JwtSecurityTokenHandler().WriteToken(token);
    }
}
