using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MangoWorld.Data;
using MangoWorld.Models;

namespace MangoWorld.Controllers
{
    public class HomeController : Controller
    {
        private readonly MangoWorldContext _db;
        public HomeController(MangoWorldContext db) => _db = db;

        public async Task<IActionResult> Index()
        {
            var variedades = await _db.Variedades
                .Include(v => v.Precios)
                .Include(v => v.Stock)
                .Where(v => v.Activo)
                .OrderByDescending(v => v.FechaAlta)
                .Take(8)
                .ToListAsync();

            ViewBag.Variedades = variedades;
            return View();
        }

        public IActionResult Error() => View();
    }
}