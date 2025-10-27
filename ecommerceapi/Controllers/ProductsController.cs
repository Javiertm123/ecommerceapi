using System.Security.Claims; // Required for reading token claims
using EcommerceApp.Data; // Asegúrate que el namespace sea correcto
using EcommerceApp.Dtos; // Asegúrate que el namespace sea correcto
using EcommerceApp.Models; // Asegúrate que el namespace sea correcto
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Http; // Required for StatusCodes
using System.Collections.Generic; // Required for IEnumerable
using System.Linq; // Required for Linq methods like Any
using System.Threading.Tasks; // Required for Task
using System; // Required for Exception

namespace EcommerceApp.Controllers // Asegúrate que el namespace sea correcto
{
    [Route("api/[controller]")]
    [ApiController]
    public class ProductsController : ControllerBase
    {
        private readonly ApplicationDbContext _context;

        // Inyecta el DbContext
        public ProductsController(ApplicationDbContext context)
        {
            _context = context;
        }

        // GET: api/Products
        // Acceso público para ver todos los productos disponibles (con stock > 0)
        [HttpGet]
        [AllowAnonymous] // No requiere autenticación
        [ProducesResponseType(typeof(IEnumerable<Product>), StatusCodes.Status200OK)]
        public async Task<ActionResult<IEnumerable<Product>>> GetProducts()
        {
            // Devuelve solo productos con stock positivo, incluyendo información de la compañía
            return await _context.Products
                                 .Include(p => p.Company) // Incluye la info de la compañía
                                 .Where(p => p.Stock > 0)
                                 .ToListAsync();
        }

        // GET: api/Products/{id}
        // Acceso público para ver los detalles de un producto específico
        [HttpGet("{id}")]
        [AllowAnonymous] // No requiere autenticación
        [ProducesResponseType(typeof(Product), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status404NotFound)] // Si el producto no existe
         public async Task<ActionResult<Product>> GetProduct(int id)
        {
            // Busca el producto por ID, incluyendo la compañía
            var product = await _context.Products
                                        .Include(p => p.Company) // Incluye info de la compañía
                                        .FirstOrDefaultAsync(p => p.Id == id);

            // Si no se encuentra, devuelve 404
            if (product == null)
            {
                return NotFound($"Producto con ID {id} no encontrado.");
            }

            return product; // Devuelve el producto encontrado
        }

        // POST: api/Products
        // Solo usuarios con rol "Empresa" pueden crear productos
        [HttpPost]
        [Authorize(Roles = "Empresa")] // Requiere autenticación y rol "Empresa"
        [ProducesResponseType(typeof(Product), StatusCodes.Status201Created)] // Éxito en creación
        [ProducesResponseType(StatusCodes.Status400BadRequest)] // Datos de entrada inválidos
        [ProducesResponseType(StatusCodes.Status401Unauthorized)] // Token inválido o no proporcionado
        [ProducesResponseType(StatusCodes.Status403Forbidden)] // Rol incorrecto
        public async Task<ActionResult<Product>> PostProduct(CreateProductDto productDto)
        {
            // Obtiene el CompanyId del claim "CompanyId" dentro del token JWT
            var companyIdClaim = User.FindFirst("CompanyId");
            if (companyIdClaim == null || !int.TryParse(companyIdClaim.Value, out var companyId))
            {
                // Esto no debería pasar si [Authorize(Roles = "Empresa")] funciona, pero es una validación extra
                return Unauthorized("Token inválido o no contiene CompanyId válido.");
            }

            // Crea una nueva entidad Product a partir del DTO recibido
            var product = new Product
            {
                Name = productDto.Name,
                Description = productDto.Description,
                Price = productDto.Price,
                Stock = productDto.Stock,
                CompanyId = companyId // Asigna el producto a la compañía del usuario autenticado
            };

            // Agrega el producto al contexto y guarda en la BD
            _context.Products.Add(product);
            await _context.SaveChangesAsync();

            // Devuelve una respuesta 201 Created, con la URL para obtener el nuevo producto y el objeto producto creado
            return CreatedAtAction(nameof(GetProduct), new { id = product.Id }, product);
        }

        // PUT: api/Products/{id}
        // Solo usuarios "Empresa" pueden actualizar, y SOLO los productos de SU compañía
        [HttpPut("{id}")]
        [Authorize(Roles = "Empresa")] // Requiere autenticación y rol "Empresa"
        [ProducesResponseType(StatusCodes.Status204NoContent)] // Éxito en actualización
        [ProducesResponseType(StatusCodes.Status400BadRequest)] // Datos inválidos
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(StatusCodes.Status403Forbidden)] // Intenta modificar producto de otra empresa
        [ProducesResponseType(StatusCodes.Status404NotFound)] // Producto no encontrado
        public async Task<IActionResult> UpdateProduct(int id, CreateProductDto productDto)
        {
            // Obtiene el CompanyId del token
            var companyIdClaim = User.FindFirst("CompanyId");
             if (companyIdClaim == null || !int.TryParse(companyIdClaim.Value, out var companyId))
            {
                 return Unauthorized("Token inválido o no contiene CompanyId válido.");
            }

            // Busca el producto existente por ID
            var product = await _context.Products.FindAsync(id);

            // Si no existe, devuelve 404
            if (product == null)
            {
                return NotFound($"Producto con ID {id} no encontrado.");
            }

            // **VERIFICACIÓN DE SEGURIDAD CLAVE:** Asegura que el producto pertenece a la compañía del usuario
            if (product.CompanyId != companyId)
            {
                // Si no pertenece, devuelve 403 Forbidden (Acceso denegado)
                return Forbid();
            }

            // Actualiza las propiedades del producto existente con los datos del DTO
            product.Name = productDto.Name;
            product.Description = productDto.Description;
            product.Price = productDto.Price;
            product.Stock = productDto.Stock;

            // Marca la entidad como modificada para que EF Core la actualice
            _context.Entry(product).State = EntityState.Modified;

            try
            {
                await _context.SaveChangesAsync(); // Intenta guardar los cambios
            }
            catch (DbUpdateConcurrencyException) // Maneja posibles conflictos si otro usuario modificó el producto al mismo tiempo
            {
                if (!ProductExists(id)) // Si el producto fue borrado mientras tanto
                {
                    return NotFound();
                }
                else
                {
                    throw; // Si es otro tipo de error de concurrencia, relánzalo
                }
            }

            return NoContent(); // Devuelve 204 No Content indicando éxito
        }

        // DELETE: api/Products/{id}
        // Solo usuarios "Empresa" pueden borrar, y SOLO los productos de SU compañía
        [HttpDelete("{id}")]
        [Authorize(Roles = "Empresa")] // Requiere autenticación y rol "Empresa"
        [ProducesResponseType(StatusCodes.Status204NoContent)] // Éxito en borrado
        [ProducesResponseType(StatusCodes.Status400BadRequest)] // Si el producto está en órdenes
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(StatusCodes.Status403Forbidden)] // Intenta borrar producto de otra empresa
        [ProducesResponseType(StatusCodes.Status404NotFound)] // Producto no encontrado
        public async Task<IActionResult> DeleteProduct(int id)
        {
             // Obtiene el CompanyId del token
             var companyIdClaim = User.FindFirst("CompanyId");
             if (companyIdClaim == null || !int.TryParse(companyIdClaim.Value, out var companyId))
            {
                 return Unauthorized("Token inválido o no contiene CompanyId válido.");
            }

            // Busca el producto por ID
            var product = await _context.Products.FindAsync(id);
            if (product == null)
            {
                return NotFound($"Producto con ID {id} no encontrado.");
            }

            // **VERIFICACIÓN DE SEGURIDAD CLAVE:** Asegura que el producto pertenece a la compañía del usuario
            if (product.CompanyId != companyId)
            {
                return Forbid(); // Acceso denegado
            }

            // Intenta borrar el producto. EF Core lanzará una excepción si la restricción
            // OnDelete(DeleteBehavior.Restrict) de OrderItem -> Product se viola.
            try
            {
                _context.Products.Remove(product); // Marca para borrar
                await _context.SaveChangesAsync(); // Intenta guardar
            }
            catch (DbUpdateException ex) when (ex.InnerException != null && ex.InnerException.Message.Contains("REFERENCE constraint"))
            {
                // Si falla por la restricción de clave foránea, devuelve 400 Bad Request
                // El mensaje exacto depende del proveedor de BD (SQL Server, PostgreSQL, etc.)
                // Adaptar el .Contains() si es necesario.
                 return BadRequest("No se puede eliminar el producto porque está referenciado en órdenes existentes.");
            }
            catch(Exception ex) // Captura otros posibles errores
            {
                 // Log exception ex
                 Console.WriteLine($"ERROR deleting product {id}: {ex.ToString()}"); // Log simple
                 return StatusCode(StatusCodes.Status500InternalServerError, "Ocurrió un error al intentar eliminar el producto.");
            }

            return NoContent(); // Devuelve 204 No Content indicando éxito
        }

        // Método helper privado para verificar si un producto existe
        private bool ProductExists(int id)
        {
            return _context.Products.Any(e => e.Id == id);
        }
    }
}

