using System.ComponentModel.DataAnnotations;

namespace EcommerceApp.Dtos // Asegúrate que el namespace sea correcto
{
    // DTO para crear un usuario de Empresa (solo Admin)
    public class CreateEmpresaUserDto
    {
        [Required(ErrorMessage = "El email es obligatorio.")]
        [EmailAddress(ErrorMessage = "El email no tiene un formato válido.")]
        public string Email { get; set; } = string.Empty;

        [Required(ErrorMessage = "La contraseña es obligatoria.")]
        [MinLength(6, ErrorMessage = "La contraseña debe tener al menos 6 caracteres.")]
        public string Password { get; set; } = string.Empty;

        [StringLength(100, ErrorMessage = "El nombre no puede exceder los 100 caracteres.")]
        public string? Name { get; set; } // Nombre opcional

        [Url(ErrorMessage = "La URL de la foto no es válida.")]
        public string? PhotoUrl { get; set; }

        [Required(ErrorMessage = "El ID de la empresa es obligatorio.")]
        [Range(1, int.MaxValue, ErrorMessage = "ID de empresa inválido.")]
        public int CompanyId { get; set; } // A qué empresa pertenece
    }
}