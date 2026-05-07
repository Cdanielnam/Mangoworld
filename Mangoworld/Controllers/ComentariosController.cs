using Microsoft.AspNetCore.Mvc;
using MangoWorld.Data;
using MangoWorld.DTOs;
using MangoWorld.Models;

namespace MangoWorld.Controllers
{
    // =====================================================
    // ZONA PÚBLICA — Solo recibe el POST del formulario
    // La moderación está en AdminController
    // =====================================================
    public class ComentariosController : Controller
    {
        private readonly MangoWorldContext _db;
        public ComentariosController(MangoWorldContext db) => _db = db;

        // POST: /Comentarios/Crear
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Crear(CrearComentarioDto dto)
        {
            if (!ModelState.IsValid)
            {
                TempData["Error"] = "Por favor revisa los campos del comentario.";
                return RedirectToAction("Detalle", "Variedades", new { id = dto.VariedadID });
            }

            _db.Comentarios.Add(new Comentario
            {
                VariedadID    = dto.VariedadID,
                NombreCliente = dto.NombreCliente,
                Correo        = dto.Correo,
                Texto         = dto.Texto,
                Calificacion  = dto.Calificacion,
                Aprobado      = false,
                FechaCreacion = DateTime.Now
            });

            await _db.SaveChangesAsync();

            TempData["Exito"] = "¡Comentario enviado! Será visible una vez aprobado.";
            return RedirectToAction("Detalle", "Variedades", new { id = dto.VariedadID });
        }
    }
}
