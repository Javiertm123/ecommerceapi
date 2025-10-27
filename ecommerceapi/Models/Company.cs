using System.ComponentModel.DataAnnotations;
using System.Collections.Generic; // Required for ICollection

namespace EcommerceApp.Models
{
    // Represents a selling Company
    public class Company
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "El nombre de la empresa es obligatorio.")]
        [StringLength(100)]
        public string Name { get; set; } = string.Empty;

        [StringLength(500)]
        public string? Description { get; set; }

        // Relationship: 1 Company has Many Users (Empresa role)
        public virtual ICollection<User> Employees { get; set; } = new List<User>();

        // Relationship: 1 Company has Many Products
        public virtual ICollection<Product> Products { get; set; } = new List<Product>();
    }
}