using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Collections.Generic; // Required for ICollection

namespace EcommerceApp.Models // Asegúrate que el namespace sea correcto
{
    public class Product
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "El nombre del producto es obligatorio.")]
        [StringLength(150)]
        public string Name { get; set; } = string.Empty;

        [StringLength(1000)]
        public string? Description { get; set; }

        [Required]
        [Column(TypeName = "decimal(18,2)")] // Tipo de dato adecuado para moneda
        [Range(0.01, (double)decimal.MaxValue, ErrorMessage = "El precio debe ser positivo.")]
        public decimal Price { get; set; }

        [Required]
        [Range(0, int.MaxValue, ErrorMessage = "El stock no puede ser negativo.")]
        public int Stock { get; set; }

        // Relationship: 1 Product belongs to 1 Company
        [Required]
        public int CompanyId { get; set; } // Foreign Key
        public virtual Company? Company { get; set; } // Navigation property

        // Relationship for OrderItems (Many Products can be in Many Orders through OrderItem)
        public virtual ICollection<OrderItem> OrderItems { get; set; } = new List<OrderItem>();
    }
}