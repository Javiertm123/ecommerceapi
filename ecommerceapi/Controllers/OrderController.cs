using System.Security.Claims; // Required for reading token claims
using EcommerceApp.Data; // Asegúrate que el namespace sea correcto
using EcommerceApp.Dtos; // Asegúrate que el namespace sea correcto
using EcommerceApp.Models; // Asegúrate que el namespace sea correcto
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Http; // Required for StatusCodes
using System; // Required for Exception, DateTime
using System.Linq; // Required for Linq methods like AnyAsync, Sum
using System.Collections.Generic; // Required for IEnumerable, List
using System.Threading.Tasks; // Required for Task

namespace EcommerceApp.Controllers // Asegúrate que el namespace sea correcto
{
    [Route("api/[controller]")]
    [ApiController]
    [Authorize] // Todas las acciones en este controlador requieren autenticación
    public class OrdersController : ControllerBase
    {
        private readonly ApplicationDbContext _context;

        // Inyecta el DbContext
        public OrdersController(ApplicationDbContext context)
        {
            _context = context;
        }

        // POST: api/Orders
        // Solo usuarios con rol "Cliente" pueden crear órdenes
        [HttpPost]
        [Authorize(Roles = "Cliente")] // Requiere autenticación y rol "Cliente"
        [ProducesResponseType(typeof(Order), StatusCodes.Status200OK)] // Devuelve la orden creada en caso de éxito
        [ProducesResponseType(StatusCodes.Status400BadRequest)] // Datos inválidos, producto no encontrado o sin stock
        [ProducesResponseType(StatusCodes.Status401Unauthorized)] // Token inválido o no proporcionado
        [ProducesResponseType(StatusCodes.Status403Forbidden)] // Rol incorrecto
        [ProducesResponseType(StatusCodes.Status500InternalServerError)] // Error inesperado en el servidor
        public async Task<ActionResult<Order>> CreateOrder(CreateOrderDto orderDto)
        {
            // Obtiene el ID del usuario desde el claim "NameIdentifier" del token
            var userIdString = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (!int.TryParse(userIdString, out var userId))
            {
                return Unauthorized("Token inválido."); // No debería ocurrir si [Authorize] funciona
            }

            // Inicia una nueva orden para el usuario actual
            var newOrder = new Order { UserId = userId, TotalPrice = 0, OrderDate = DateTime.UtcNow };
            decimal calculatedTotal = 0;

            // --- INICIO DE TRANSACCIÓN ---
            // Usa una transacción para asegurar que la creación de la orden y la actualización
            // del stock ocurran juntas (atómicas) o ninguna ocurra.
            using var transaction = await _context.Database.BeginTransactionAsync();
            try
            {
                // Lista para guardar los items de la orden que se crearán
                var itemsToAddToOrder = new List<OrderItem>();
                // Lista para guardar los productos cuyo stock se modificará
                var productsToUpdate = new List<Product>();

                // Procesa cada item solicitado en el DTO
                foreach (var itemDto in orderDto.OrderItems)
                {
                    // Busca el producto en la base de datos
                    // Usar FindAsync es eficiente si el contexto no lo tiene trackeado
                    var product = await _context.Products.FindAsync(itemDto.ProductId);

                    // Valida si el producto existe y si hay suficiente stock
                    if (product == null)
                    {
                        await transaction.RollbackAsync(); // Cancela la transacción
                        return BadRequest($"Producto con ID {itemDto.ProductId} no encontrado.");
                    }
                    if (product.Stock < itemDto.Quantity)
                    {
                         await transaction.RollbackAsync(); // Cancela la transacción
                         return BadRequest($"Stock insuficiente para el producto '{product.Name}' (ID: {itemDto.ProductId}). Stock actual: {product.Stock}, Solicitado: {itemDto.Quantity}.");
                    }

                    // Reduce el stock del producto (en memoria por ahora)
                    product.Stock -= itemDto.Quantity;
                    productsToUpdate.Add(product); // Marca el producto para actualizar

                    // Crea el nuevo OrderItem
                    var orderItem = new OrderItem
                    {
                        ProductId = itemDto.ProductId,
                        Quantity = itemDto.Quantity,
                        PriceAtPurchase = product.Price, // Guarda el precio actual del producto
                        // OrderId se asignará automáticamente por EF Core al añadirlo a newOrder.OrderItems
                    };

                    // Añade el item a la lista temporal
                    itemsToAddToOrder.Add(orderItem);

                    // Acumula el precio total de la orden
                    calculatedTotal += (product.Price * itemDto.Quantity);
                }

                // Asigna el precio total calculado a la orden
                newOrder.TotalPrice = calculatedTotal;
                // Asigna los items creados a la colección de la orden
                newOrder.OrderItems = itemsToAddToOrder;

                // Agrega la nueva orden (con sus items) al contexto
                _context.Orders.Add(newOrder);

                // Marca los productos modificados como 'Modified' si es necesario (EF Core puede detectarlo)
                // foreach(var p in productsToUpdate) { _context.Entry(p).State = EntityState.Modified; }

                // Guarda TODOS los cambios (nueva orden, nuevos items, stock actualizado) en la base de datos
                await _context.SaveChangesAsync();

                // Si todo fue exitoso, confirma la transacción
                await transaction.CommitAsync();
                // --- FIN DE TRANSACCIÓN ---

                // Devuelve la orden creada (con sus items e info de producto)
                // Recargar es opcional pero asegura que todos los datos estén presentes
                var createdOrder = await _context.Orders
                                    .Include(o => o.OrderItems)
                                        .ThenInclude(oi => oi.Product)
                                    .FirstOrDefaultAsync(o => o.Id == newOrder.Id);

                return Ok(createdOrder ?? newOrder); // Devuelve la orden cargada o la original si falla la recarga
            }
            catch (DbUpdateException dbEx) // Captura errores específicos de base de datos
            {
                 await transaction.RollbackAsync();
                 Console.WriteLine($"ERROR DB al crear orden: {dbEx.ToString()}");
                 return StatusCode(StatusCodes.Status500InternalServerError, "Error de base de datos al procesar la orden.");
            }
            catch (Exception ex) // Captura cualquier otro error inesperado
            {
                // Si ocurre CUALQUIER error durante el proceso, revierte la transacción
                await transaction.RollbackAsync();
                // Loguea el error (importante para depuración)
                Console.WriteLine($"ERROR Inesperado al crear orden: {ex.ToString()}"); // Log simple
                // Devuelve un error genérico al cliente
                return StatusCode(StatusCodes.Status500InternalServerError, "Ocurrió un error inesperado al procesar la orden. Intente de nuevo más tarde.");
            }
        }

        // GET: api/Orders/my-orders
        // Solo usuarios "Cliente" pueden ver sus propias órdenes
        [HttpGet("my-orders")]
        [Authorize(Roles = "Cliente")] // Requiere autenticación y rol "Cliente"
        [ProducesResponseType(typeof(IEnumerable<Order>), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(StatusCodes.Status403Forbidden)] // Rol incorrecto
        public async Task<ActionResult<IEnumerable<Order>>> GetMyOrders()
        {
            // Obtiene el ID del usuario desde el token
            var userIdString = User.FindFirstValue(ClaimTypes.NameIdentifier);
             if (!int.TryParse(userIdString, out var userId))
            {
                return Unauthorized("Token inválido.");
            }

            // Busca las órdenes del usuario actual
            var orders = await _context.Orders
                .Where(o => o.UserId == userId) // Filtra por el ID del usuario
                .Include(o => o.OrderItems) // Incluye los detalles de los items...
                    .ThenInclude(oi => oi.Product) // ...y los detalles del producto de cada item
                        .ThenInclude(p => p!.Company) // ...y la compañía de cada producto (usar ! si confías que no será null)
                .OrderByDescending(o => o.OrderDate) // Ordena por fecha descendente (más recientes primero)
                .ToListAsync();

            return Ok(orders); // Devuelve la lista de órdenes encontradas
        }

        // GET: api/Orders
        // Solo usuarios "Administrador" pueden ver TODAS las órdenes
        [HttpGet]
        [Authorize(Roles = "Administrador")] // Requiere autenticación y rol "Administrador"
        [ProducesResponseType(typeof(IEnumerable<Order>), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(StatusCodes.Status403Forbidden)] // Rol incorrecto
        public async Task<ActionResult<IEnumerable<Order>>> GetAllOrders()
        {
            // Obtiene TODAS las órdenes de la base de datos
            var orders = await _context.Orders
                .Include(o => o.User) // Incluye la información del usuario que hizo la orden
                .Include(o => o.OrderItems) // Incluye los items...
                    .ThenInclude(oi => oi.Product) // ...y los productos...
                        .ThenInclude(p => p!.Company) // ...y la compañía de cada producto
                .OrderByDescending(o => o.OrderDate) // Ordena por fecha descendente
                .ToListAsync();

            return Ok(orders); // Devuelve la lista completa de órdenes
        }
    }
}

