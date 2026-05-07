using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace MangoWorld.Models
{
    public class Departamento
    {
        [Key] public byte DepartamentoID { get; set; }
        [Required][StringLength(60)] public string Nombre { get; set; } = "";
        public ICollection<Pedido> Pedidos { get; set; } = new List<Pedido>();
    }

    public class Rol
    {
        [Key] public byte RolID { get; set; }
        [Required][StringLength(50)] public string Nombre { get; set; } = "";
        [StringLength(200)] public string? Descripcion { get; set; }
        public ICollection<Usuario> Usuarios { get; set; } = new List<Usuario>();
    }

    public class EstadoPedido
    {
        [Key] public byte EstadoID { get; set; }
        [Required][StringLength(50)] public string Nombre { get; set; } = "";
        public byte Orden { get; set; }
        [StringLength(7)] public string? ColorHex { get; set; }
        public ICollection<Pedido> Pedidos { get; set; } = new List<Pedido>();
        public ICollection<HistorialEstado> Historiales { get; set; } = new List<HistorialEstado>();
    }

    public class Usuario
    {
        [Key] public int UsuarioID { get; set; }
        public byte RolID { get; set; }
        [Required][StringLength(100)] public string NombreCompleto { get; set; } = "";
        [Required][StringLength(150)][EmailAddress] public string Correo { get; set; } = "";
        [StringLength(20)] public string? Telefono { get; set; }
        [Required][StringLength(256)] public string PasswordHash { get; set; } = "";
        [Required][StringLength(100)] public string Salt { get; set; } = "";
        public DateTime FechaRegistro { get; set; } = DateTime.Now;
        public DateTime? UltimoAcceso { get; set; }
        public bool Activo { get; set; } = true;
        public Rol? Rol { get; set; }
        public ICollection<Pedido> Pedidos { get; set; } = new List<Pedido>();
        public ICollection<Comentario> Comentarios { get; set; } = new List<Comentario>();
        public ICollection<HistorialEstado> HistorialesGenerados { get; set; } = new List<HistorialEstado>();
    }

    public class Variedad
    {
        [Key] public int VariedadID { get; set; }
        [Required][StringLength(100)][Display(Name = "Nombre del producto")] public string Nombre { get; set; } = "";
        [StringLength(100)] public string? Origen { get; set; }
        [StringLength(1000)] public string? Descripcion { get; set; }
        [StringLength(500)] public string? ImagenURL { get; set; }
        // Badge y BadgeColor se mantienen en BD pero no se usan en UI
        [StringLength(50)] public string? Badge { get; set; }
        [StringLength(7)] public string? BadgeColor { get; set; }
        public DateTime FechaAlta { get; set; } = DateTime.Now;
        public bool Activo { get; set; } = true;
        public ICollection<PrecioVariedad> Precios { get; set; } = new List<PrecioVariedad>();
        public Stock? Stock { get; set; }
        public ICollection<DetallePedido> Detalles { get; set; } = new List<DetallePedido>();
        public ICollection<Comentario> Comentarios { get; set; } = new List<Comentario>();

        [NotMapped]
        public decimal? PrecioVigente => Precios
            .Where(p => p.Hasta == null)
            .Select(p => p.PrecioXBolsa)
            .FirstOrDefault();

        [NotMapped] public decimal StockDisponible => Stock?.CantidadDisponible ?? 0;
        [NotMapped] public bool Disponible => StockDisponible > 0;
    }

    public class PrecioVariedad
    {
        [Key] public int PrecioID { get; set; }
        public int VariedadID { get; set; }
        [Required][Column(TypeName = "decimal(10,2)")][Display(Name = "Precio por bolsa")] public decimal PrecioXBolsa { get; set; }
        [DataType(DataType.Date)] public DateTime Desde { get; set; } = DateTime.Today;
        [DataType(DataType.Date)] public DateTime? Hasta { get; set; }
        public int? CreadoPor { get; set; }
        public Variedad? Variedad { get; set; }
        public Usuario? UsuarioCreador { get; set; }
    }

    public class Stock
    {
        [Key] public int StockID { get; set; }
        public int VariedadID { get; set; }
        [Required][Column(TypeName = "decimal(10,2)")][Display(Name = "Bolsas disponibles")] public decimal CantidadDisponible { get; set; } = 0;
        public DateTime UltimaActualizacion { get; set; } = DateTime.Now;
        public Variedad? Variedad { get; set; }
    }

    public class Pedido
    {
        [Key] public int PedidoID { get; set; }
        public int? UsuarioID { get; set; }
        [Required][StringLength(100)][Display(Name = "Nombre")] public string NombreCliente { get; set; } = "";
        [Required][StringLength(20)][Display(Name = "Teléfono / WhatsApp")] public string Telefono { get; set; } = "";
        [StringLength(150)][EmailAddress] public string? Correo { get; set; }
        [Required][StringLength(300)][Display(Name = "Dirección de entrega")] public string Direccion { get; set; } = "";
        public byte? DepartamentoID { get; set; }
        [StringLength(500)] public string? Notas { get; set; }
        // Coordenadas opcionales que el cliente marca en el mapa de Leaflet
        [Column(TypeName = "decimal(9,6)")] public decimal? Latitud { get; set; }
        [Column(TypeName = "decimal(9,6)")] public decimal? Longitud { get; set; }
        public DateTime FechaPedido { get; set; } = DateTime.Now;
        public byte EstadoID { get; set; } = 1;
        [Column(TypeName = "decimal(10,2)")] public decimal? Total { get; set; }
        public DateTime? FechaModifica { get; set; }
        public Usuario? Usuario { get; set; }
        public EstadoPedido? Estado { get; set; }
        public Departamento? Departamento { get; set; }
        public ICollection<DetallePedido> Detalles { get; set; } = new List<DetallePedido>();
        public ICollection<HistorialEstado> Historiales { get; set; } = new List<HistorialEstado>();
        public ICollection<Comentario> Comentarios { get; set; } = new List<Comentario>();
        [NotMapped] public decimal TotalCalculado => Detalles.Sum(d => d.Subtotal);
    }

    public class DetallePedido
    {
        [Key] public int DetalleID { get; set; }
        public int PedidoID { get; set; }
        public int VariedadID { get; set; }
        [Required][Column(TypeName = "decimal(10,2)")][Display(Name = "Cantidad (bolsas)")] public decimal CantidadLb { get; set; }
        [Required][Column(TypeName = "decimal(10,2)")] public decimal PrecioUnitario { get; set; }
        [NotMapped] public decimal Subtotal => CantidadLb * PrecioUnitario;
        public Pedido? Pedido { get; set; }
        public Variedad? Variedad { get; set; }
    }

    public class HistorialEstado
    {
        [Key] public int HistorialID { get; set; }
        public int PedidoID { get; set; }
        public byte EstadoID { get; set; }
        public DateTime FechaCambio { get; set; } = DateTime.Now;
        [StringLength(300)] public string? Observacion { get; set; }
        public int? CambiadoPor { get; set; }
        public Pedido? Pedido { get; set; }
        public EstadoPedido? Estado { get; set; }
        public Usuario? UsuarioQueCambio { get; set; }
    }

    public class Comentario
    {
        [Key] public int ComentarioID { get; set; }
        public int VariedadID { get; set; }
        public int? UsuarioID { get; set; }
        public int? PedidoID { get; set; }
        [Required][StringLength(100)][Display(Name = "Tu nombre")] public string NombreCliente { get; set; } = "";
        [StringLength(150)][EmailAddress] public string? Correo { get; set; }
        [Required][StringLength(1000)][Display(Name = "Comentario")] public string Texto { get; set; } = "";
        [Range(1, 5)] public byte Calificacion { get; set; } = 5;
        public bool Aprobado { get; set; } = false;
        public int? AprobadoPor { get; set; }
        public DateTime? FechaAprobado { get; set; }
        public DateTime FechaCreacion { get; set; } = DateTime.Now;
        public Variedad? Variedad { get; set; }
        public Usuario? Usuario { get; set; }
        public Pedido? Pedido { get; set; }
        public Usuario? UsuarioAprobador { get; set; }
    }

    public class CatalogoViewModel
    {
        public List<Variedad> Variedades { get; set; } = new();
    }

    public class PedidoViewModel
    {
        public Pedido Pedido { get; set; } = new();
        public List<Variedad> VariedadesDisponibles { get; set; } = new();
        public List<DetallePedido> Detalles { get; set; } = new();
        public decimal Total => Detalles.Sum(d => d.Subtotal);
    }

    public class RegistroActividadViewModel
    {
        public string Tipo { get; set; } = "";
        public int ReferenciaID { get; set; }
        public string NombreCliente { get; set; } = "";
        public string Variedad { get; set; } = "";
        public string Detalle { get; set; } = "";
        public string Estado { get; set; } = "";
        public string? ColorHex { get; set; }
        public DateTime Fecha { get; set; }
    }
}