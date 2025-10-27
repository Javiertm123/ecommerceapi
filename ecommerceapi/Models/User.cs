using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;
using System.Collections.Generic; // Required for ICollection

namespace EcommerceApp.Models // Asegúrate que el namespace sea correcto
{
    public class User
    {
        public int Id { get; set; }

        [StringLength(100)]
        public string? Name { get; set; } // Nombre opcional

        [Required(ErrorMessage = "El email es obligatorio.")]
        [EmailAddress(ErrorMessage = "Formato de email inválido.")]
        [StringLength(255)]
        public string Email { get; set; } = string.Empty;

        [JsonIgnore] // Nunca exponer hash/salt en respuestas API
        public byte[] PasswordHash { get; set; } = []; // Inicializar para evitar nulos
        [JsonIgnore]
        public byte[] PasswordSalt { get; set; } = []; // Inicializar para evitar nulos

        [Required]
        [StringLength(20)] // Roles: Cliente, Empresa, Administrador
        public string Role { get; set; } = "Cliente"; // Rol por defecto

        [Url(ErrorMessage = "Formato de URL inválido.")]
        [StringLength(500)]
        public string? PhotoUrl { get; set; }

        // Relationship: 1 User (Cliente) has Many Orders
        public virtual ICollection<Order> Orders { get; set; } = new List<Order>();

        // Relationship: 1 User (Empresa) belongs to 1 Company (Optional)
        public int? CompanyId { get; set; } // Foreign Key (nullable)
        public virtual Company? Company { get; set; } // Navigation property
    }
}