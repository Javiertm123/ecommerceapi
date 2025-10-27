using EcommerceApp.Data; // Asegúrate que el namespace sea correcto
using EcommerceApp.Dtos; // Asegúrate que el namespace sea correcto
using EcommerceApp.Models; // Asegúrate que el namespace sea correcto
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Cryptography;
using System.Text;
using System.Linq; // Required for Linq methods like AnyAsync
using System.Threading.Tasks; // Required for Task
using System.Collections.Generic; // Required for IEnumerable
using Microsoft.AspNetCore.Http; // Required for StatusCodes
using System; // Required for Exception, StringComparer
using System.ComponentModel.DataAnnotations; // Required for ValidationAttribute

namespace EcommerceApp.Controllers // Asegúrate que el namespace sea correcto
{
    // Controlador dedicado a acciones que SOLO el rol "Administrador" puede realizar
    [Route("api/[controller]")]
    [ApiController]
    [Authorize(Roles = "Administrador")] // Aplica a TODAS las acciones de este controlador
    public class AdminController : ControllerBase
    {
        private readonly ApplicationDbContext _context;

        // Inyecta el DbContext
        public AdminController(ApplicationDbContext context)
        {
            _context = context;
        }

        // POST: api/Admin/company
        // Crea una nueva compañía vendedora
        [HttpPost("company")]
        [ProducesResponseType(typeof(Company), StatusCodes.Status201Created)] // Cambiado a 201 Created
        [ProducesResponseType(StatusCodes.Status400BadRequest)] // Nombre duplicado o datos inválidos
        [ProducesResponseType(StatusCodes.Status401Unauthorized)] // No autenticado
        [ProducesResponseType(StatusCodes.Status403Forbidden)] // No es Administrador
        public async Task<ActionResult<Company>> CreateCompany(CreateCompanyDto companyDto)
        {
             // Verifica si ya existe una compañía con el mismo nombre (ignorando mayúsculas/minúsculas)
            if (await _context.Companies.AnyAsync(c => c.Name.ToLower() == companyDto.Name.ToLower()))
            {
                return BadRequest($"Ya existe una empresa con el nombre '{companyDto.Name}'.");
            }

            // Crea la entidad Company desde el DTO
            var company = new Company
            {
                Name = companyDto.Name,
                Description = companyDto.Description
            };

            // Agrega y guarda en la BD
            _context.Companies.Add(company);
            await _context.SaveChangesAsync();
            // Devuelve 201 Created con la ubicación y el objeto creado
            return CreatedAtAction(nameof(GetCompany), new { id = company.Id }, company);
        }

        // GET: api/Admin/company/{id} - Endpoint auxiliar para CreatedAtAction
        [HttpGet("company/{id}")]
        [ProducesResponseType(typeof(Company), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<ActionResult<Company>> GetCompany(int id)
        {
            var company = await _context.Companies.FindAsync(id);
            if (company == null) return NotFound();
            return Ok(company);
        }


        // POST: api/Admin/empresa-user
        // Crea un nuevo usuario con rol "Empresa" y lo asigna a una compañía existente
        [HttpPost("empresa-user")]
        [ProducesResponseType(typeof(object), StatusCodes.Status201Created)] // Cambiado a 201 Created
        [ProducesResponseType(StatusCodes.Status400BadRequest)] // Email existe, compañía no existe, datos inválidos
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(StatusCodes.Status403Forbidden)]
        public async Task<ActionResult> CreateEmpresaUser(CreateEmpresaUserDto userDto)
        {
            // Verifica si el email ya existe
            if (await _context.Users.AnyAsync(u => u.Email.ToLower() == userDto.Email.ToLower()))
            {
                return BadRequest("El email ya existe.");
            }

            // Verifica si la compañía especificada existe
            var companyExists = await _context.Companies.AnyAsync(c => c.Id == userDto.CompanyId);
            if (!companyExists)
            {
                return BadRequest($"La empresa con ID {userDto.CompanyId} no existe.");
            }

            // Genera hash y salt de la contraseña
            CreatePasswordHash(userDto.Password, out byte[] passwordHash, out byte[] passwordSalt);

            // Crea la entidad User desde el DTO
            var user = new User
            {
                Email = userDto.Email,
                Name = userDto.Name,
                PasswordHash = passwordHash,
                PasswordSalt = passwordSalt,
                PhotoUrl = userDto.PhotoUrl,
                Role = "Empresa", // Asigna explícitamente el rol "Empresa"
                CompanyId = userDto.CompanyId // Vincula al usuario con la compañía
            };

            // Agrega y guarda en la BD
            _context.Users.Add(user);
            await _context.SaveChangesAsync();

            // Devuelve 201 Created con info básica del usuario creado (sin datos sensibles)
            // Idealmente devolvería una URL para obtener el usuario, pero Ok está bien para simplificar
             return CreatedAtAction(nameof(GetUser), new { id = user.Id }, new { user.Id, user.Email, user.Name, user.Role, user.CompanyId });
        }

        // GET: api/Admin/user/{id} - Endpoint auxiliar para CreatedAtAction
        [HttpGet("user/{id}")]
        [ProducesResponseType(typeof(User), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<ActionResult<User>> GetUser(int id)
        {
            var user = await _context.Users.Include(u => u.Company).FirstOrDefaultAsync(u => u.Id == id);
            if (user == null) return NotFound();
            return Ok(user);
        }

        // GET: api/Admin/users
        // Obtiene la lista de TODOS los usuarios del sistema
        [HttpGet("users")]
        [ProducesResponseType(typeof(IEnumerable<User>), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(StatusCodes.Status403Forbidden)]
        public async Task<ActionResult<IEnumerable<User>>> GetAllUsers()
        {
            // Devuelve todos los usuarios, incluyendo la información de su compañía si la tienen
            return await _context.Users
                                 .Include(u => u.Company) // Carga la entidad Company relacionada
                                 .OrderBy(u => u.Id) // Ordena por ID (opcional)
                                 .ToListAsync();
        }

         // GET: api/Admin/companies
         // Obtiene la lista de TODAS las compañías
        [HttpGet("companies")]
        [ProducesResponseType(typeof(IEnumerable<Company>), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(StatusCodes.Status403Forbidden)]
        public async Task<ActionResult<IEnumerable<Company>>> GetAllCompanies()
        {
             // Devuelve todas las compañías
             // Puedes descomentar los .Include si necesitas cargar los empleados o productos asociados
             // ¡Cuidado con el rendimiento si hay muchos datos!
            return await _context.Companies
                                 // .Include(c => c.Employees) // Carga los empleados de cada compañía
                                 // .Include(c => c.Products)  // Carga los productos de cada compañía
                                 .OrderBy(c => c.Name) // Ordena por nombre (opcional)
                                 .ToListAsync();
        }

        // PUT: api/Admin/user/{id}/role
        // Cambia el rol de un usuario específico
        [HttpPut("user/{id}/role")]
        [ProducesResponseType(StatusCodes.Status200OK)] // Éxito con mensaje
        [ProducesResponseType(StatusCodes.Status400BadRequest)] // Rol inválido, lógica de negocio fallida
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(StatusCodes.Status403Forbidden)]
        [ProducesResponseType(StatusCodes.Status404NotFound)] // Usuario no encontrado
        public async Task<IActionResult> ChangeUserRole(int id, [FromBody] RoleUpdateDto roleDto)
        {
             // Extrae el nuevo rol del DTO
             string newRole = roleDto.NewRole;

            // Valida que el rol sea uno de los permitidos
            var validRoles = new[] { "Cliente", "Empresa", "Administrador" };
            if (!validRoles.Contains(newRole, StringComparer.OrdinalIgnoreCase)) // Ignora mayúsculas/minúsculas
            {
                 return BadRequest($"Rol '{newRole}' inválido. Roles permitidos: {string.Join(", ", validRoles)}.");
            }

            // Busca al usuario por ID
            var user = await _context.Users.FindAsync(id);
            if (user == null)
            {
                return NotFound($"Usuario con ID {id} no encontrado.");
            }

            // Lógica para manejar cambios de rol específicos

            // Si se asigna el rol "Empresa":
            if (newRole.Equals("Empresa", StringComparison.OrdinalIgnoreCase))
            {
                 // Requiere que se proporcione un CompanyId válido
                 if (!roleDto.CompanyId.HasValue)
                 {
                      return BadRequest("Para asignar el rol 'Empresa', se debe proporcionar un 'CompanyId' válido en el cuerpo de la solicitud.");
                 }
                 // Verifica que la compañía exista
                 var companyExists = await _context.Companies.AnyAsync(c => c.Id == roleDto.CompanyId.Value);
                 if (!companyExists)
                 {
                     return BadRequest($"La empresa con ID {roleDto.CompanyId.Value} no existe.");
                 }
                 user.CompanyId = roleDto.CompanyId.Value; // Asigna el usuario a la compañía
            }
            // Si se cambia DESDE el rol "Empresa" a otro rol:
            else if (user.Role.Equals("Empresa", StringComparison.OrdinalIgnoreCase) && !newRole.Equals("Empresa", StringComparison.OrdinalIgnoreCase))
            {
                user.CompanyId = null; // Desvincula al usuario de cualquier compañía
            }

            // Actualiza el rol del usuario (Normaliza el casing, ej: "cliente" -> "Cliente")
            user.Role = validRoles.First(r => r.Equals(newRole, StringComparison.OrdinalIgnoreCase));

            // Guarda los cambios en la BD
            await _context.SaveChangesAsync();

            return Ok($"Rol del usuario {id} ('{user.Email}') cambiado exitosamente a '{user.Role}'.");
        }

        // --- DTO Anidado para la Actualización de Rol ---
        public class RoleUpdateDto
        {
            [Required(ErrorMessage = "El nuevo rol es obligatorio.")]
            public string NewRole { get; set; } = string.Empty;

            // CompanyId es opcional en la solicitud, pero obligatorio si NewRole es "Empresa"
            [Range(1, int.MaxValue, ErrorMessage = "CompanyId debe ser un número positivo.")]
            public int? CompanyId { get; set; }
        }

        // --- Método Privado Helper para Hashear Contraseñas ---
        private void CreatePasswordHash(string password, out byte[] passwordHash, out byte[] passwordSalt)
        {
            using (var hmac = new HMACSHA512())
            {
                passwordSalt = hmac.Key;
                passwordHash = hmac.ComputeHash(Encoding.UTF8.GetBytes(password));
            }
        }
    }
}

