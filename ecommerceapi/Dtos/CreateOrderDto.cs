using System.ComponentModel.DataAnnotations;
using System.Collections.Generic; // Required for List

namespace EcommerceApp.Dtos // Asegúrate que el namespace sea correcto
{
    // DTO para crear una orden (solo Cliente)
    public class CreateOrderDto
    {
        [Required(ErrorMessage = "La lista de ítems no puede estar vacía.")]
        [MinLength(1, ErrorMessage = "Debe haber al menos un ítem en la orden.")]
        public List<OrderItemDto> OrderItems { get; set; } = []; // Inicializar lista
    }

    public class OrderItemDto
    {
        [Required(ErrorMessage = "El ID del producto es obligatorio.")]
        [Range(1, int.MaxValue, ErrorMessage = "ID de producto inválido.")]
        public int ProductId { get; set; }

        [Required(ErrorMessage = "La cantidad es obligatoria.")]
        [Range(1, 100, ErrorMessage = "La cantidad debe ser entre 1 y 100.")] // Limitar cantidad por ítem
        public int Quantity { get; set; }
    }
}