using MangoWorld.Data;
using MangoWorld.DTOs;
using MangoWorld.Models;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;

namespace MangoWorld.Controllers
{
    public class AdminController : Controller
    {
        private readonly MangoWorldContext _db;
        private readonly ILogger<AdminController> _logger;

        public AdminController(MangoWorldContext db, ILogger<AdminController> logger)
        {
            _db = db;
            _logger = logger;
        }

        // =====================================================
        // LOGIN / LOGOUT
        // =====================================================

        [HttpGet]
        public IActionResult Login(string? returnUrl = null)
        {
            if (User.Identity?.IsAuthenticated == true)
                return RedirectToAction(nameof(Dashboard));
            ViewBag.ReturnUrl = returnUrl;
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Login(string correo, string password, string? returnUrl = null)
        {
            var usuario = await _db.Usuarios
                .Include(u => u.Rol)
                .FirstOrDefaultAsync(u => u.Correo == correo && u.Activo);

            if (usuario == null || !VerificarPassword(password, usuario.PasswordHash, usuario.Salt))
            {
                ViewBag.Error = "Correo o contraseña incorrectos.";
                ViewBag.ReturnUrl = returnUrl;
                return View();
            }

            if (usuario.Rol?.Nombre != "Administrador")
            {
                ViewBag.Error = "No tienes permisos de administrador.";
                ViewBag.ReturnUrl = returnUrl;
                return View();
            }

            var claims = new List<Claim>
            {
                new(ClaimTypes.NameIdentifier, usuario.UsuarioID.ToString()),
                new(ClaimTypes.Name,  usuario.NombreCompleto),
                new(ClaimTypes.Email, usuario.Correo),
                new(ClaimTypes.Role,  usuario.Rol.Nombre)
            };

            await HttpContext.SignInAsync(
                CookieAuthenticationDefaults.AuthenticationScheme,
                new ClaimsPrincipal(new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme)),
                new AuthenticationProperties { IsPersistent = true });

            usuario.UltimoAcceso = DateTime.Now;
            await _db.SaveChangesAsync();
            _logger.LogInformation("Admin login: {Correo}", correo);

            if (!string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl))
                return Redirect(returnUrl);
            return RedirectToAction(nameof(Dashboard));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Logout()
        {
            await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
            return RedirectToAction(nameof(Login));
        }

        // =====================================================
        // DASHBOARD
        // =====================================================

        [Authorize]
        public async Task<IActionResult> Dashboard()
        {
            ViewBag.TotalPedidos = await _db.Pedidos.CountAsync();
            ViewBag.PedidosPendientes = await _db.Pedidos.CountAsync(p => p.EstadoID == 1);
            ViewBag.TotalProductos = await _db.Variedades.CountAsync(v => v.Activo);
            ViewBag.ComentariosPendientes = await _db.Comentarios.CountAsync(c => !c.Aprobado);
            return View();
        }

        // =====================================================
        // GESTIÓN DE PRODUCTOS
        // =====================================================

        [Authorize]
        public async Task<IActionResult> Variedades()
        {
            var productos = await _db.Variedades
                .Include(v => v.Precios)
                .Include(v => v.Stock)
                .OrderByDescending(v => v.FechaAlta)
                .ToListAsync();
            return View("Variedades/Index", productos);
        }

        [Authorize]
        public IActionResult VariedadCrear()
        {
            return View("Variedades/Crear", new Variedad());
        }

        [Authorize]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> VariedadCrear(Variedad variedad, decimal precio, IFormFile? imagen)
        {
            if (ModelState.IsValid)
            {
                // Procesar imagen si el usuario subió un archivo
                if (imagen != null && imagen.Length > 0)
                {
                    var rutaImg = await GuardarImagenAsync(imagen);
                    if (rutaImg != null)
                    {
                        variedad.ImagenURL = rutaImg;
                    }
                    else
                    {
                        ModelState.AddModelError("", "Formato de imagen no permitido. Use JPG, PNG, GIF o WEBP.");
                        return View("Variedades/Crear", variedad);
                    }
                }

                variedad.Badge = null;
                variedad.BadgeColor = null;
                _db.Variedades.Add(variedad);
                await _db.SaveChangesAsync();

                _db.PreciosVariedad.Add(new PrecioVariedad
                {
                    VariedadID = variedad.VariedadID,
                    PrecioXBolsa = precio,
                    Desde = DateTime.Today
                });
                _db.Stock.Add(new Stock
                {
                    VariedadID = variedad.VariedadID,
                    CantidadDisponible = 0
                });
                await _db.SaveChangesAsync();
                TempData["Exito"] = $"Producto '{variedad.Nombre}' creado.";
                return RedirectToAction(nameof(Variedades));
            }
            return View("Variedades/Crear", variedad);
        }

        [Authorize]
        public async Task<IActionResult> VariedadEditar(int id)
        {
            var v = await _db.Variedades.FindAsync(id);
            if (v == null) return NotFound();
            return View("Variedades/Editar", v);
        }

        [Authorize]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> VariedadEditar(int id, Variedad variedad, IFormFile? imagen)
        {
            if (id != variedad.VariedadID) return NotFound();
            if (ModelState.IsValid)
            {
                // Si subió una nueva imagen, reemplazar la URL
                if (imagen != null && imagen.Length > 0)
                {
                    var rutaImg = await GuardarImagenAsync(imagen);
                    if (rutaImg != null)
                    {
                        variedad.ImagenURL = rutaImg;
                    }
                    else
                    {
                        ModelState.AddModelError("", "Formato de imagen no permitido. Use JPG, PNG, GIF o WEBP.");
                        return View("Variedades/Editar", variedad);
                    }
                }
                // Si NO subió imagen, ImagenURL viene como hidden con el valor anterior

                variedad.Badge = null;
                variedad.BadgeColor = null;
                _db.Update(variedad);
                await _db.SaveChangesAsync();
                TempData["Exito"] = "Producto actualizado.";
                return RedirectToAction(nameof(Variedades));
            }
            return View("Variedades/Editar", variedad);
        }

        [Authorize]
        [HttpPost]
        public async Task<IActionResult> VariedadActualizarPrecio(int variedadID, decimal nuevoPrecio)
        {
            var vigente = await _db.PreciosVariedad
                .FirstOrDefaultAsync(p => p.VariedadID == variedadID && p.Hasta == null);

            if (vigente != null)
            {
                // Si el precio actual fue creado HOY, simplemente lo actualizamos.
                // (El constraint CK_Precio_Fechas exige que Hasta > Desde, no permite
                //  cerrar un precio el mismo día en que se creó.)
                if (vigente.Desde.Date == DateTime.Today)
                {
                    vigente.PrecioXBolsa = nuevoPrecio;
                    await _db.SaveChangesAsync();
                    TempData["Exito"] = "Precio actualizado.";
                    return RedirectToAction(nameof(Variedades));
                }

                // El precio actual es de un día anterior: lo cerramos hoy
                // y creamos uno nuevo a partir de hoy.
                vigente.Hasta = DateTime.Today;
            }

            _db.PreciosVariedad.Add(new PrecioVariedad
            {
                VariedadID = variedadID,
                PrecioXBolsa = nuevoPrecio,
                Desde = DateTime.Today
            });
            await _db.SaveChangesAsync();
            TempData["Exito"] = "Precio actualizado.";
            return RedirectToAction(nameof(Variedades));
        }

        [Authorize]
        [HttpPost]
        public async Task<IActionResult> VariedadActualizarStock(int variedadID, decimal nuevaCantidad)
        {
            var stock = await _db.Stock.FirstOrDefaultAsync(s => s.VariedadID == variedadID);
            if (stock != null)
            {
                stock.CantidadDisponible = nuevaCantidad;
                stock.UltimaActualizacion = DateTime.Now;
                await _db.SaveChangesAsync();
            }
            TempData["Exito"] = $"Stock actualizado: {nuevaCantidad} bolsas.";
            return RedirectToAction(nameof(Variedades));
        }

        [Authorize]
        [HttpPost]
        public async Task<IActionResult> VariedadEliminar(int id)
        {
            var v = await _db.Variedades.FindAsync(id);
            if (v != null) { v.Activo = false; await _db.SaveChangesAsync(); }
            TempData["Exito"] = "Producto desactivado.";
            return RedirectToAction(nameof(Variedades));
        }

        // =====================================================
        // GESTIÓN DE PEDIDOS
        // =====================================================

        [Authorize]
        public async Task<IActionResult> Pedidos(byte? estadoID, string? busqueda)
        {
            var query = _db.Pedidos
                .Include(p => p.Estado)
                .Include(p => p.Departamento)
                .AsQueryable();

            if (estadoID.HasValue)
                query = query.Where(p => p.EstadoID == estadoID);
            if (!string.IsNullOrEmpty(busqueda))
                query = query.Where(p =>
                    p.NombreCliente.Contains(busqueda) ||
                    p.Telefono.Contains(busqueda) ||
                    (p.Correo != null && p.Correo.Contains(busqueda)));

            ViewBag.EstadosPedido = await _db.EstadosPedido.OrderBy(e => e.Orden).ToListAsync();
            ViewBag.EstadoFiltro = estadoID;
            ViewBag.Busqueda = busqueda;
            return View("Pedidos/Index", await query.OrderByDescending(p => p.FechaPedido).ToListAsync());
        }

        [Authorize]
        public async Task<IActionResult> PedidoDetalle(int id)
        {
            var pedido = await _db.Pedidos
                .Include(p => p.Detalles).ThenInclude(d => d.Variedad)
                .Include(p => p.Estado)
                .Include(p => p.Departamento)
                .Include(p => p.Historiales).ThenInclude(h => h.Estado)
                .FirstOrDefaultAsync(p => p.PedidoID == id);

            if (pedido == null) return NotFound();

            var estados = await _db.EstadosPedido.OrderBy(e => e.Orden).ToListAsync();
            ViewBag.EstadoItems = new SelectList(estados, "EstadoID", "Nombre", pedido.EstadoID);


            return View("Pedidos/Detalle", pedido);
        }

        [Authorize]
        [HttpPost]
        public async Task<IActionResult> PedidoCambiarEstado(CambiarEstadoDto dto)
        {
            var pedido = await _db.Pedidos.FindAsync(dto.PedidoID);
            if (pedido == null) return NotFound();

            pedido.EstadoID = dto.NuevoEstadoID;
            pedido.FechaModifica = DateTime.Now;

            _db.HistorialEstados.Add(new HistorialEstado
            {
                PedidoID = dto.PedidoID,
                EstadoID = dto.NuevoEstadoID,
                Observacion = dto.Observacion
            });
            await _db.SaveChangesAsync();
            TempData["Exito"] = "Estado actualizado.";
            return RedirectToAction(nameof(PedidoDetalle), new { id = dto.PedidoID });
        }

        [Authorize]
        public async Task<IActionResult> Registro()
        {
            var pedidos = await _db.Pedidos
                .Include(p => p.Detalles).ThenInclude(d => d.Variedad)
                .Include(p => p.Estado)
                .OrderByDescending(p => p.FechaPedido)
                .Take(50).ToListAsync();

            var comentarios = await _db.Comentarios
                .Include(c => c.Variedad)
                .OrderByDescending(c => c.FechaCreacion)
                .Take(50).ToListAsync();

            var registro = new List<RegistroActividadViewModel>();

            foreach (var p in pedidos)
            {
                var det = p.Detalles.FirstOrDefault();
                registro.Add(new RegistroActividadViewModel
                {
                    Tipo = "Pedido",
                    ReferenciaID = p.PedidoID,
                    NombreCliente = p.NombreCliente,
                    Variedad = det?.Variedad?.Nombre ?? "—",
                    Detalle = p.Detalles.Any() ? $"{p.Detalles.Sum(d => d.CantidadLb):N0} bolsas · ${p.Total:N2}" : "—",
                    Estado = p.Estado?.Nombre ?? "—",
                    ColorHex = p.Estado?.ColorHex,
                    Fecha = p.FechaPedido
                });
            }

            foreach (var c in comentarios)
            {
                registro.Add(new RegistroActividadViewModel
                {
                    Tipo = "Comentario",
                    ReferenciaID = c.ComentarioID,
                    NombreCliente = c.NombreCliente,
                    Variedad = c.Variedad?.Nombre ?? "—",
                    Detalle = c.Texto.Length > 80 ? c.Texto[..80] + "…" : c.Texto,
                    Estado = c.Aprobado ? "Publicado" : "Pendiente revisión",
                    ColorHex = c.Aprobado ? "#2e7d32" : "#f9a825",
                    Fecha = c.FechaCreacion
                });
            }

            return View("Pedidos/Registro", registro.OrderByDescending(r => r.Fecha).ToList());
        }

        // =====================================================
        // MODERACIÓN COMENTARIOS
        // =====================================================

        [Authorize]
        public async Task<IActionResult> Comentarios(bool? aprobado)
        {
            var query = _db.Comentarios.Include(c => c.Variedad).AsQueryable();
            if (aprobado.HasValue) query = query.Where(c => c.Aprobado == aprobado.Value);
            ViewBag.FiltroPendiente = aprobado;
            return View("Comentarios/Index", await query.OrderByDescending(c => c.FechaCreacion).ToListAsync());
        }

        [Authorize]
        [HttpPost]
        public async Task<IActionResult> ComentarioAprobar(int comentarioID, bool aprobar)
        {
            var c = await _db.Comentarios.FindAsync(comentarioID);
            if (c != null)
            {
                c.Aprobado = aprobar; c.FechaAprobado = DateTime.Now;
                await _db.SaveChangesAsync();
                TempData["Exito"] = aprobar ? "Comentario publicado." : "Comentario rechazado.";
            }
            return RedirectToAction(nameof(Comentarios));
        }

        [Authorize]
        [HttpPost]
        public async Task<IActionResult> ComentarioEliminar(int comentarioID)
        {
            var c = await _db.Comentarios.FindAsync(comentarioID);
            if (c != null) { _db.Comentarios.Remove(c); await _db.SaveChangesAsync(); }
            TempData["Exito"] = "Comentario eliminado.";
            return RedirectToAction(nameof(Comentarios));
        }

        // =====================================================
        // HELPERS
        // =====================================================

        private static bool VerificarPassword(string password, string hash, string salt)
        {
            // Acepta texto plano (temporal) o SHA256+salt
            if (password == hash) return true;
            var computed = Convert.ToBase64String(SHA256.HashData(Encoding.UTF8.GetBytes(password + salt)));
            return computed == hash;
        }

        // Guarda una imagen subida en wwwroot/img y retorna la URL relativa
        // (ej: "/img/guineo_a3f5b8c2.jpeg"). Retorna null si el formato no es válido.
        private static async Task<string?> GuardarImagenAsync(IFormFile imagen)
        {
            var allowedExtensions = new[] { ".jpg", ".jpeg", ".png", ".gif", ".webp" };
            var extension = Path.GetExtension(imagen.FileName).ToLowerInvariant();

            if (!allowedExtensions.Contains(extension))
                return null;

            // Generar nombre único para que no se sobrescriban imágenes con el mismo nombre
            var nombreLimpio = Path.GetFileNameWithoutExtension(imagen.FileName)
                .Replace(" ", "_")
                .ToLowerInvariant();
            // Solo letras, números y guiones bajos
            nombreLimpio = new string(nombreLimpio.Where(c => char.IsLetterOrDigit(c) || c == '_').ToArray());
            if (string.IsNullOrEmpty(nombreLimpio)) nombreLimpio = "img";

            var fileName = $"{nombreLimpio}_{Guid.NewGuid().ToString("N")[..8]}{extension}";

            var imgFolder = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", "img");
            Directory.CreateDirectory(imgFolder); // Asegurar que la carpeta existe

            var imgPath = Path.Combine(imgFolder, fileName);

            using (var stream = new FileStream(imgPath, FileMode.Create))
            {
                await imagen.CopyToAsync(stream);
            }

            return $"/img/{fileName}";
        }
    }
}
