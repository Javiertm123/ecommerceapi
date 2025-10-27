using System.ComponentModel.DataAnnotations;

namespace EcommerceApp.Dtos // Asegúrate que el namespace sea correcto
{
    // DTO para crear una Empresa (solo Admin)
    public class CreateCompanyDto
    {
        [Required(ErrorMessage = "El nombre de la empresa es obligatorio.")]
        [StringLength(100, MinimumLength = 2, ErrorMessage = "El nombre debe tener entre 2 y 100 caracteres.")]
        public string Name { get; set; } = string.Empty;

        [StringLength(500, ErrorMessage = "La descripción no puede exceder los 500 caracteres.")]
        public string? Description { get; set; }
    }
}