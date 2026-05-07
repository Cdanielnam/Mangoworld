using System.ComponentModel.DataAnnotations;

namespace MangoWorld.DTOs
{
    // =====================================================
    // AUTH DTOs (igual que Universidad LoginDto)
    // =====================================================
    public class LoginRequestDto
    {
        [Required(ErrorMessage = "El correo es obligatorio")]
        [EmailAddress]
        public string Correo { get; set; } = "";

        [Required(ErrorMessage = "La contraseña es obligatoria")]
        public string Password { get; set; } = "";
    }

    public class LoginResponseDto
    {
        public int UsuarioID { get; set; }
        public string NombreCompleto { get; set; } = "";
        public string Correo { get; set; } = "";
        public string Rol { get; set; } = "";
        public string Token { get; set; } = "";
        public DateTime Expiration { get; set; }
    }

    public class RegistroUsuarioDto
    {
        [Required(ErrorMessage = "El nombre es obligatorio")]
        [StringLength(100)]
        public string NombreCompleto { get; set; } = "";

        [Required(ErrorMessage = "El correo es obligatorio")]
        [EmailAddress]
        public string Correo { get; set; } = "";

        [StringLength(20)]
        public string? Telefono { get; set; }

        [Required(ErrorMessage = "La contraseña es obligatoria")]
        [StringLength(100, MinimumLength = 6, ErrorMessage = "La contraseña debe tener al menos 6 caracteres")]
        public string Password { get; set; } = "";

        [Compare("Password", ErrorMessage = "Las contraseñas no coinciden")]
        public string ConfirmarPassword { get; set; } = "";
    }

    // =====================================================
    // PEDIDO DTOs
    // =====================================================
    public class CrearPedidoDto
    {
        [Required(ErrorMessage = "El nombre es obligatorio")]
        [StringLength(100)]
        public string NombreCliente { get; set; } = "";

        [Required(ErrorMessage = "El teléfono es obligatorio")]
        [StringLength(20)]
        public string Telefono { get; set; } = "";

        [EmailAddress]
        public string? Correo { get; set; }

        [Required(ErrorMessage = "La dirección es obligatoria")]
        [StringLength(300)]
        public string Direccion { get; set; } = "";

        public byte? DepartamentoID { get; set; }

        [StringLength(500)]
        public string? Notas { get; set; }

        // Coordenadas opcionales del mapa (puede ser null si el cliente no las marca)
        public decimal? Latitud { get; set; }
        public decimal? Longitud { get; set; }

        public int? UsuarioID { get; set; }

        [Required(ErrorMessage = "Debe agregar al menos una variedad")]
        public List<DetallePedidoDto> Detalles { get; set; } = new();
    }

    public class DetallePedidoDto
    {
        [Required]
        public int VariedadID { get; set; }

        [Required]
        [Range(0.1, 9999, ErrorMessage = "La cantidad debe ser mayor a 0")]
        public decimal CantidadLb { get; set; }
    }

    public class CambiarEstadoDto
    {
        [Required]
        public int PedidoID { get; set; }

        [Required]
        public byte NuevoEstadoID { get; set; }

        [StringLength(300)]
        public string? Observacion { get; set; }

        public int? CambiadoPor { get; set; }
    }

    // =====================================================
    // COMENTARIO DTOs
    // =====================================================
    public class CrearComentarioDto
    {
        [Required]
        public int VariedadID { get; set; }

        [Required(ErrorMessage = "El nombre es obligatorio")]
        [StringLength(100)]
        public string NombreCliente { get; set; } = "";

        [EmailAddress]
        public string? Correo { get; set; }

        [Required(ErrorMessage = "El comentario es obligatorio")]
        [StringLength(1000)]
        public string Texto { get; set; } = "";

        [Range(1, 5, ErrorMessage = "La calificación debe ser entre 1 y 5")]
        public byte Calificacion { get; set; } = 5;

        public int? UsuarioID { get; set; }
        public int? PedidoID { get; set; }
    }

    // =====================================================
    // VARIEDAD DTOs
    // =====================================================
    public class VariedadDto
    {
        public int VariedadID { get; set; }
        public string Nombre { get; set; } = "";
        public string? Origen { get; set; }
        public string? Descripcion { get; set; }
        public string? ImagenURL { get; set; }
        public string? Badge { get; set; }
        public string? BadgeColor { get; set; }
        public decimal? PrecioVigente { get; set; }
        public decimal StockDisponible { get; set; }
        public bool Disponible { get; set; }
        public double Calificacion { get; set; }
    }
}