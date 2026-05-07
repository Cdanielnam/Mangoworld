using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MangoWorld.Data;
using MangoWorld.Models;

namespace MangoWorld.Controllers
{
    // =====================================================
    // ZONA PÚBLICA — Sin login requerido
    // =====================================================
    public class VariedadesController : Controller
    {
        private readonly MangoWorldContext _db;
        public VariedadesController(MangoWorldContext db) => _db = db;

        // GET: /Variedades
        public async Task<IActionResult> Index()
        {
            var variedades = await _db.Variedades
                .Include(v => v.Precios)
                .Include(v => v.Stock)
                .Where(v => v.Activo)
                .OrderBy(v => v.Nombre)
                .ToListAsync();

            return View(new CatalogoViewModel { Variedades = variedades });
        }

        // GET: /Variedades/Detalle/5
        public async Task<IActionResult> Detalle(int id)
        {
            var variedad = await _db.Variedades
                .Include(v => v.Precios)
                .Include(v => v.Stock)
                .Include(v => v.Comentarios.Where(c => c.Aprobado))
                .FirstOrDefaultAsync(v => v.VariedadID == id && v.Activo);

            if (variedad == null) return NotFound();
            return View(variedad);
        }
    }
}
