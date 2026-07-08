using EcoHuella.Web.Data;
using Microsoft.AspNetCore.Mvc;
using System.Linq;
using System.Net.Http;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;

namespace EcoHuella.Web.Controllers
{
    public class DashboardController : Controller
    {
        private readonly EcoHuellaDbContext _context;

        private readonly string _geminiApiKey = "AIzaSyB6KM8aC5ZOIW5NH2x1TVxdCjOXmN-rgjc";

        public DashboardController(EcoHuellaDbContext context)
        {
            _context = context;
        }

        public async Task<IActionResult> Index()
        {
            // 1. Obtenemos los datos reales de la base de datos
            var habitos = _context.Habitos.ToList();
            var totalCO2 = habitos.Sum(h => h.CO2Calculado);

            ViewBag.TotalCO2 = totalCO2;
            ViewBag.TotalHabitos = habitos.Count;

            // 2. Armamos el prompt con el contexto del proyecto
            string prompt = $"El usuario tiene una huella de carbono total de {totalCO2} kg CO2. " +
                            $"Genera exactamente 3 recomendaciones cortas, específicas y alcanzables para reducir su huella en Quito, Ecuador. " +
                            $"Devuelve solo las recomendaciones, cada una en una nueva línea, sin asteriscos ni números al inicio.";

            // 3. Llamamos a la API de Gemini
            ViewBag.RecomendacionesIA = await ObtenerRecomendacionesGemini(prompt);

            return View();
        }

        // Método privado que hace la conexión HTTP con la API de Gemini
        private async Task<string[]> ObtenerRecomendacionesGemini(string prompt)
        {
            try
            {
                using var client = new HttpClient();

                var requestBody = new
                {
                    contents = new[] { new { parts = new[] { new { text = prompt } } } }
                };

                var jsonContent = new StringContent(JsonSerializer.Serialize(requestBody), Encoding.UTF8, "application/json");

                var response = await client.PostAsync($"https://generativelanguage.googleapis.com/v1beta/models/gemini-2.5-flash:generateContent?key={_geminiApiKey}", jsonContent);
                var responseString = await response.Content.ReadAsStringAsync();

                if (response.IsSuccessStatusCode)
                {
                    using var doc = JsonDocument.Parse(responseString);
                    var textResponse = doc.RootElement
                        .GetProperty("candidates")[0]
                        .GetProperty("content")
                        .GetProperty("parts")[0]
                        .GetProperty("text").GetString();

                    return textResponse.Split('\n', System.StringSplitOptions.RemoveEmptyEntries);
                }
                else
                {
                    // Si Google rechaza la llave, esto imprimirá el motivo exacto en tu pantalla
                    return new string[] { $"Google rechazó la petición ({response.StatusCode}):", responseString };
                }
            }
            catch (System.Exception ex)
            {
                // Si C# se cae antes de llegar a Google
                return new string[] { "El código C# falló:", ex.Message };
            }
        }

        [HttpPost]
        public IActionResult ProcesarRecomendacion(string recomendacion, string accion)
        {
            // Módulo 3: El usuario marca una recomendación como completada o descartada
            if (accion == "completar")
            {
                TempData["MensajeIA"] = "¡Excelente! Has marcado la recomendación como completada.";
            }
            else
            {
                TempData["MensajeIA"] = "Recomendación descartada. Se ajustarán las futuras sugerencias.";
            }
            
            return RedirectToAction("Index");
        }
    }
}