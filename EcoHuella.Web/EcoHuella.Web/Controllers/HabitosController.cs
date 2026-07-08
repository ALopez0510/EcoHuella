using EcoHuella.Web.Data;
using EcoHuella.Web.Models;
using Microsoft.AspNetCore.Mvc;
using System.Linq;
using System.Net.Http;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;

namespace EcoHuella.Web.Controllers
{
    public class HabitosController : Controller
    {
        private readonly EcoHuellaDbContext _context;
        private readonly string _carbonApiKey = "NSpqUhg3dgGxq7jhPsGQA";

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
        public async Task<IActionResult> Registrar(Habito habito)
        {
            if (ModelState.IsValid)
            {
                // Cálculo usando la API de Carbon Interface
                habito.CO2Calculado = await CalcularHuellaAPI(habito);

                _context.Habitos.Add(habito);
                await _context.SaveChangesAsync();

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
        public async Task<IActionResult> Editar(Habito habito)
        {
            if (ModelState.IsValid)
            {
                // Recálculo (Módulo 2)
                habito.CO2Calculado = await CalcularHuellaAPI(habito); 
                
                _context.Habitos.Update(habito);
                await _context.SaveChangesAsync();
                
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

        // Método privado para conectarse a Carbon Interface API
        private async Task<double> CalcularHuellaAPI(Habito habito)
        {
            if (_carbonApiKey == "TU_CARBON_INTERFACE_API_KEY") 
            {
                // Si no has puesto tu API key, hace un calculo básico para que el flujo no se rompa
                return habito.ValorNumerico * 0.2;
            }

            try
            {
                using var client = new HttpClient();
                client.DefaultRequestHeaders.Add("Authorization", $"Bearer {_carbonApiKey}");
                
                object payload = null;

                // Dependiendo de la categoría, enviamos distintos parámetros a la API
                if (habito.Categoria == "Transporte")
                {
                    payload = new
                    {
                        type = "vehicle",
                        distance_unit = "km",
                        distance_value = habito.ValorNumerico,
                        vehicle_model_id = "7268a9b7-17e8-4c8d-acca-57059252afe9" // ID de modelo de vehículo genérico
                    };
                }
                else if (habito.Categoria == "Energía")
                {
                    payload = new
                    {
                        type = "electricity",
                        electricity_unit = "kwh",
                        electricity_value = habito.ValorNumerico,
                        country = "us",
                        state = "fl"
                    };
                }
                else
                {
                    // Alimentación o Residuos (Carbon Interface requiere lógicas más complejas para esto, usamos factor base)
                    return habito.ValorNumerico * 0.5; 
                }

                var jsonContent = new StringContent(JsonSerializer.Serialize(payload), Encoding.UTF8, "application/json");
                var response = await client.PostAsync("https://www.carboninterface.com/api/v1/estimates", jsonContent);

                if (response.IsSuccessStatusCode)
                {
                    var responseString = await response.Content.ReadAsStringAsync();
                    using var doc = JsonDocument.Parse(responseString);
                    var carbonKg = doc.RootElement.GetProperty("data").GetProperty("attributes").GetProperty("carbon_kg").GetDouble();
                    return carbonKg;
                }
            }
            catch
            {
                // Ignorar error de red y hacer un fallback
            }
            
            // Fallback si la API falla
            return habito.ValorNumerico * 0.2;
        }
    }
}