using System.ComponentModel.DataAnnotations;

namespace EcommerceApp.Dtos // Asegúrate que el namespace sea correcto
{
    // DTO para crear/editar un producto (solo Empresa)
    public class CreateProductDto
    {
        [Required(ErrorMessage = "El nombre del producto es obligatorio.")]
        [StringLength(150, MinimumLength = 3, ErrorMessage = "El nombre debe tener entre 3 y 150 caracteres.")]
        public string Name { get; set; } = string.Empty;

        [StringLength(1000, ErrorMessage = "La descripción no puede exceder los 1000 caracteres.")]
        public string? Description { get; set; }

        [Required(ErrorMessage = "El precio es obligatorio.")]
        [Range(0.01, 1000000.00, ErrorMessage = "El precio debe ser mayor que cero y razonable.")] // Límite superior
        public decimal Price { get; set; }

        [Required(ErrorMessage = "El stock es obligatorio.")]
        [Range(0, 100000, ErrorMessage = "El stock no puede ser negativo y debe ser razonable.")] // Límite superior
        public int Stock { get; set; }
    }
}