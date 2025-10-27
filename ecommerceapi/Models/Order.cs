using System; // Required for DateTime
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Collections.Generic; // Required for ICollection

namespace EcommerceApp.Models // Asegúrate que el namespace sea correcto
{
    public class Order
    {
        public int Id { get; set; }

        [Required]
        public DateTime OrderDate { get; set; } = DateTime.UtcNow; // Fecha de creación por defecto

        [Required]
        [Column(TypeName = "decimal(18,2)")]
        [Range(0, (double)decimal.MaxValue, ErrorMessage = "El precio total no puede ser negativo.")]
        public decimal TotalPrice { get; set; }

        // Relationship: 1 Order belongs to 1 User (Cliente)
        [Required]
        public int UserId { get; set; } // Foreign Key
        public virtual User? User { get; set; } // Navigation property

        // Relationship: 1 Order has Many Items
        public virtual ICollection<OrderItem> OrderItems { get; set; } = new List<OrderItem>();
    }
}