using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace EcommerceApp.Models // Asegúrate que el namespace sea correcto
{
    // Tabla intermedia que conecta Productos y Órdenes (Muchos-a-Muchos)
    public class OrderItem
    {
        public int Id { get; set; }

        [Required]
        [Range(1, int.MaxValue, ErrorMessage = "La cantidad debe ser al menos 1.")]
        public int Quantity { get; set; }

        [Required]
        [Column(TypeName = "decimal(18,2)")]
        [Range(0.01, (double)decimal.MaxValue, ErrorMessage = "El precio de compra debe ser positivo.")]
        public decimal PriceAtPurchase { get; set; } // Guarda el precio al momento de la compra

        // Relationship: 1 Item belongs to 1 Order
        [Required]
        public int OrderId { get; set; } // Foreign Key
        public virtual Order? Order { get; set; } // Navigation property

        // Relationship: 1 Item refers to 1 Product
        [Required]
        public int ProductId { get; set; } // Foreign Key
        public virtual Product? Product { get; set; } // Navigation property
    }
}