using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using EcommerceApp.Data; // Asegúrate que el namespace sea correcto
using EcommerceApp.Dtos; // Asegúrate que el namespace sea correcto
using EcommerceApp.Models; // Asegúrate que el namespace sea correcto
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Microsoft.Extensions.Configuration; // Required for IConfiguration
using Microsoft.AspNetCore.Http; // Required for StatusCodes
using System.Collections.Generic; // Required for List
using System; // Required for Exception, DateTime

namespace EcommerceApp.Controllers // Asegúrate que el namespace sea correcto
{
    [Route("api/[controller]")]
    [ApiController]
    public class AuthController : ControllerBase
    {
        private readonly ApplicationDbContext _context;
        private readonly IConfiguration _configuration;

        // Inyecta el DbContext y la Configuración (para leer la clave JWT)
        public AuthController(ApplicationDbContext context, IConfiguration configuration)
        {
            _context = context;
            _configuration = configuration;
        }

        // POST api/Auth/register
        // El registro SIEMPRE crea un usuario con rol "Cliente"
        [HttpPost("register")]
        [ProducesResponseType(typeof(object), StatusCodes.Status200OK)] // Devuelve un objeto anónimo
        [ProducesResponseType(StatusCodes.Status400BadRequest)] // Email ya existe o datos inválidos
        public async Task<ActionResult> Register(AuthDto request)
        {
            // Verifica si el email ya está registrado
            if (await _context.Users.AnyAsync(u => u.Email.ToLower() == request.Email.ToLower()))
            {
                return BadRequest("El email ya existe.");
            }

            // Genera el hash y salt de la contraseña
            CreatePasswordHash(request.Password, out byte[] passwordHash, out byte[] passwordSalt);

            // Crea la nueva entidad User
            var user = new User
            {
                Email = request.Email,
                PasswordHash = passwordHash,
                PasswordSalt = passwordSalt,
                Role = "Cliente" // Asigna el rol por defecto
            };

            // Agrega el usuario al contexto y guarda en la base de datos
            _context.Users.Add(user);
            await _context.SaveChangesAsync();

            // Devuelve información básica del usuario creado (sin datos sensibles)
            return Ok(new { user.Id, user.Email, user.Role });
        }

        // POST api/Auth/login
        // Permite iniciar sesión a cualquier tipo de usuario (Cliente, Empresa, Administrador)
        [HttpPost("login")]
        [ProducesResponseType(typeof(string), StatusCodes.Status200OK)] // Devuelve el token JWT como string
        [ProducesResponseType(StatusCodes.Status400BadRequest)] // Credenciales incorrectas
        public async Task<ActionResult<string>> Login(AuthDto request)
        {
            // Busca al usuario por email (ignorando mayúsculas/minúsculas)
            var user = await _context.Users.FirstOrDefaultAsync(u => u.Email.ToLower() == request.Email.ToLower());

            // Verifica si el usuario existe y si la contraseña es correcta
            if (user == null || !VerifyPasswordHash(request.Password, user.PasswordHash, user.PasswordSalt))
            {
                return BadRequest("Email o contraseña incorrectos.");
            }

            // Si las credenciales son válidas, crea el token JWT
            string token = CreateToken(user);
            return Ok(token); // Devuelve el token
        }

        // --- Métodos Privados de Ayuda ---

        // Genera el hash y salt de una contraseña usando HMACSHA512
        private void CreatePasswordHash(string password, out byte[] passwordHash, out byte[] passwordSalt)
        {
            using (var hmac = new HMACSHA512())
            {
                passwordSalt = hmac.Key; // Guarda el salt generado automáticamente
                passwordHash = hmac.ComputeHash(Encoding.UTF8.GetBytes(password)); // Calcula el hash
            }
        }

        // Verifica si una contraseña coincide con el hash y salt almacenados
        private bool VerifyPasswordHash(string password, byte[] storedHash, byte[] storedSalt)
        {
            using (var hmac = new HMACSHA512(storedSalt)) // Usa el salt almacenado
            {
                var computedHash = hmac.ComputeHash(Encoding.UTF8.GetBytes(password)); // Calcula el hash de la contraseña ingresada
                return computedHash.SequenceEqual(storedHash); // Compara byte a byte si los hashes coinciden
            }
        }

        // Crea el token JWT para un usuario autenticado
        private string CreateToken(User user)
        {
            // Define los "claims" (información que va dentro del token)
            var claims = new List<Claim>
            {
                new Claim(ClaimTypes.NameIdentifier, user.Id.ToString()), // ID del usuario
                new Claim(ClaimTypes.Email, user.Email),                 // Email del usuario
                new Claim(ClaimTypes.Role, user.Role)                    // Rol del usuario (MUY IMPORTANTE para autorización)
            };

            // Si el usuario es de tipo "Empresa" y tiene un CompanyId asociado, lo añadimos al token
            if (user.Role == "Empresa" && user.CompanyId.HasValue)
            {
                claims.Add(new Claim("CompanyId", user.CompanyId.Value.ToString())); // Claim personalizado para CompanyId
            }

            // Obtiene la clave secreta JWT desde appsettings.json
            var jwtKey = _configuration.GetSection("Jwt:Key").Value;
            if (string.IsNullOrEmpty(jwtKey))
                throw new InvalidOperationException("Jwt:Key no está configurada en appsettings.json. Asegúrate que sea suficientemente larga para HMACSHA512 (64 bytes / 512 bits).");

            // Crea la clave de seguridad simétrica
            var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtKey));

            // Crea las credenciales de firma usando la clave y el algoritmo HMACSHA512
            var creds = new SigningCredentials(key, SecurityAlgorithms.HmacSha512Signature);

            // Describe el token: claims, fecha de expiración, credenciales de firma
            var tokenDescriptor = new SecurityTokenDescriptor
            {
                Subject = new ClaimsIdentity(claims),      // La identidad y claims del usuario
                Expires = DateTime.UtcNow.AddDays(1),      // El token expira en 1 día (ajustar según necesidad)
                SigningCredentials = creds                 // Cómo se firma el token
            };

            // Crea el manejador de tokens y genera el token
            var tokenHandler = new JwtSecurityTokenHandler();
            var token = tokenHandler.CreateToken(tokenDescriptor);

            // Serializa el token a formato string (el que se envía al cliente)
            return tokenHandler.WriteToken(token);
        }
    }
}

