using EcoHuella.Web.Data;
using EcoHuella.Web.Models;
using Microsoft.AspNetCore.Mvc;
using System.Linq;

namespace EcoHuella.Web.Controllers
{
    public class HabitosController : Controller
    {
        private readonly EcoHuellaDbContext _context;

        public HabitosController(EcoHuellaDbContext context)
        {
            _context = context;
        }

        // GET
        public IActionResult Index()
        {
            var listaHabitos = _context.Habitos.ToList();
            return View(listaHabitos);
        }

        // GET: Muestra el formulario vacío para registrar
        public IActionResult Registrar()
        {
            return View();
        }

        // POST: Guarda los datos ingresados en la BD
        [HttpPost]
        public IActionResult Registrar(Habito habito)
        {
            if (ModelState.IsValid)
            {
                // Cálculo simulado de la huella de carbono por ahora
                habito.CO2Calculado = habito.ValorNumerico * 0.2;

                _context.Habitos.Add(habito);
                _context.SaveChanges();

                return RedirectToAction("Index");
            }
            return View(habito);
        }
        // GET: Muestra el formulario para Editar
        public IActionResult Editar(int id)
        {
            var habito = _context.Habitos.Find(id);
            if (habito == null) return NotFound();
            return View(habito); // Reutilizaremos la misma vista visualmente
        }

        // POST: Guarda los cambios editados
        [HttpPost]
        public IActionResult Editar(Habito habito)
        {
            if (ModelState.IsValid)
            {
                habito.CO2Calculado = habito.ValorNumerico * 0.2; // Recálculo (Módulo 2)
                _context.Habitos.Update(habito);
                _context.SaveChanges();
                return RedirectToAction("Index");
            }
            return View(habito);
        }

        // GET: Elimina directamente el registro (Simplificado para el avance)
        public IActionResult Eliminar(int id)
        {
            var habito = _context.Habitos.Find(id);
            if (habito != null)
            {
                _context.Habitos.Remove(habito);
                _context.SaveChanges();
            }
            return RedirectToAction("Index");
        }
    }
}