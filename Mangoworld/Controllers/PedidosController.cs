using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MangoWorld.Data;
using MangoWorld.DTOs;
using MangoWorld.Models;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace MangoWorld.Controllers
{
    // =====================================================
    // ZONA PÚBLICA — Sin login requerido
    // Los clientes hacen pedidos sin necesidad de cuenta
    // =====================================================
    public class PedidosController : Controller
    {
        private readonly MangoWorldContext _db;
        public PedidosController(MangoWorldContext db) => _db = db;

        // GET: /Pedidos/Nuevo
        public async Task<IActionResult> Nuevo(int? variedadID)
        {
            var variedades = await _db.Variedades
                .Include(v => v.Precios)
                .Include(v => v.Stock)
                .Where(v => v.Activo)
                .OrderBy(v => v.Nombre)
                .ToListAsync();

            var departamentos = await _db.Departamentos
                .OrderBy(d => d.Nombre)
                .ToListAsync();

            ViewBag.Variedades = new SelectList(variedades, "VariedadID", "Nombre");

            ViewBag.Departamentos = new SelectList(departamentos, "DepartamentoID", "Nombre");

            // Diccionario { variedadID: stockDisponible } para validar en el JS
            ViewBag.StockPorVariedad = variedades.ToDictionary(
                v => v.VariedadID,
                v => (int)v.StockDisponible
            );

            ViewBag.VariedadPreseleccionada = variedadID;
            return View(new CrearPedidoDto());
        }

        // POST: /Pedidos/Nuevo
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Nuevo(CrearPedidoDto dto)
        {
            if (!ModelState.IsValid)
            {
                // Recargar listas para mostrar el formulario con errores
                await RecargarListasViewBag();
                return View(dto);
            }

            // ===== VALIDACIÓN DE STOCK (lado servidor) =====
            // Aunque el JS ya valida, reforzamos en el servidor por si alguien
            // manipula el formulario o desactiva el JS.
            foreach (var item in dto.Detalles)
            {
                var variedad = await _db.Variedades
                    .Include(v => v.Stock)
                    .FirstOrDefaultAsync(v => v.VariedadID == item.VariedadID);

                if (variedad == null)
                {
                    ModelState.AddModelError("", "Producto no encontrado.");
                    await RecargarListasViewBag();
                    return View(dto);
                }

                var disponible = variedad.Stock?.CantidadDisponible ?? 0;
                if (item.CantidadLb > disponible)
                {
                    ModelState.AddModelError("",
                        $"Stock insuficiente para '{variedad.Nombre}'. " +
                        $"Disponible: {disponible:N0} unidades, solicitado: {item.CantidadLb:N0} unidades.");
                    await RecargarListasViewBag();
                    return View(dto);
                }
            }

            var pedido = new Pedido
            {
                NombreCliente = dto.NombreCliente,
                Telefono = dto.Telefono,
                Correo = dto.Correo,
                Direccion = dto.Direccion,
                DepartamentoID = dto.DepartamentoID,
                Notas = dto.Notas,
                Latitud = dto.Latitud,
                Longitud = dto.Longitud,
                EstadoID = 1,
                FechaPedido = DateTime.Now
            };

            _db.Pedidos.Add(pedido);
            await _db.SaveChangesAsync();

            decimal total = 0;
            foreach (var item in dto.Detalles)
            {
                var precio = await _db.PreciosVariedad
                    .Where(p => p.VariedadID == item.VariedadID && p.Hasta == null)
                    .Select(p => p.PrecioXBolsa)
                    .FirstOrDefaultAsync();

                _db.DetallesPedido.Add(new DetallePedido
                {
                    PedidoID = pedido.PedidoID,
                    VariedadID = item.VariedadID,
                    CantidadLb = item.CantidadLb,
                    PrecioUnitario = precio
                });
                total += item.CantidadLb * precio;

                // ===== DESCONTAR STOCK =====
                // Ya validamos arriba que hay suficiente, así que restamos directamente.
                // EF Core detecta el cambio automáticamente al hacer SaveChanges al final.
                var stock = await _db.Stock.FirstOrDefaultAsync(s => s.VariedadID == item.VariedadID);
                if (stock != null)
                {
                    stock.CantidadDisponible -= item.CantidadLb;
                    stock.UltimaActualizacion = DateTime.Now;
                }
            }

            pedido.Total = total;

            _db.HistorialEstados.Add(new HistorialEstado
            {
                PedidoID = pedido.PedidoID,
                EstadoID = 1,
                Observacion = "Pedido creado desde plataforma web"
            });

            await _db.SaveChangesAsync();

            TempData["Exito"] = $"¡Pedido #{pedido.PedidoID} registrado! Nos contactaremos pronto.";
            return RedirectToAction(nameof(Confirmacion), new { id = pedido.PedidoID });
        }

        // Helper para evitar duplicar el código de recarga de listas en cada return de error
        private async Task RecargarListasViewBag()
        {
            var vars = await _db.Variedades
                .Include(v => v.Precios).Include(v => v.Stock)
                .Where(v => v.Activo).OrderBy(v => v.Nombre).ToListAsync();
            var deptos = await _db.Departamentos.OrderBy(d => d.Nombre).ToListAsync();
            ViewBag.Variedades = new SelectList(vars, "VariedadID", "Nombre");
            ViewBag.Departamentos = new SelectList(deptos, "DepartamentoID", "Nombre");
            ViewBag.StockPorVariedad = vars.ToDictionary(
                v => v.VariedadID,
                v => (int)v.StockDisponible
            );
        }

        // GET: /Pedidos/Confirmacion/5
        public async Task<IActionResult> Confirmacion(int id)
        {
            var pedido = await _db.Pedidos
                .Include(p => p.Detalles).ThenInclude(d => d.Variedad)
                .Include(p => p.Estado)
                .Include(p => p.Departamento)
                .Include(p => p.Historiales).ThenInclude(h => h.Estado)
                .FirstOrDefaultAsync(p => p.PedidoID == id);

            if (pedido == null) return NotFound();

            // Todos los estados ordenados, para dibujar la barrita de progreso
            ViewBag.TodosEstados = await _db.EstadosPedido
                .OrderBy(e => e.Orden)
                .ToListAsync();

            return View(pedido);
        }

        // GET: /Pedidos/Consultar  -- página simple para que el cliente
        // pueda volver a ver el estado de su pedido con el ID
        [HttpGet]
        public IActionResult Consultar()
        {
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Consultar(int? pedidoID, string? telefono)
        {
            if (pedidoID.HasValue)
            {
                var existe = await _db.Pedidos.AnyAsync(p => p.PedidoID == pedidoID.Value);
                if (existe) return RedirectToAction(nameof(Confirmacion), new { id = pedidoID.Value });
                ViewBag.Error = "No se encontró ningún pedido con ese ID.";
                return View();
            }

            if (!string.IsNullOrWhiteSpace(telefono))
            {
                var pedido = await _db.Pedidos
                    .Where(p => p.Telefono == telefono)
                    .OrderByDescending(p => p.FechaPedido)
                    .FirstOrDefaultAsync();
                if (pedido != null)
                    return RedirectToAction(nameof(Confirmacion), new { id = pedido.PedidoID });
                ViewBag.Error = "No se encontró ningún pedido con ese teléfono.";
                return View();
            }

            ViewBag.Error = "Ingresa un ID de pedido o un teléfono.";
            return View();
        }
    }
}