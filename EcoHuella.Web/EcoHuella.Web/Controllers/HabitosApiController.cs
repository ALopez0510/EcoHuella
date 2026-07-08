using EcoHuella.Web.Data;
using EcoHuella.Web.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Text;
using System.Text.Json;

namespace EcoHuella.Web.Controllers.Api
{
    [Route("api/[controller]")]
    [ApiController]
    public class HabitosApiController : ControllerBase
    {
        private readonly EcoHuellaDbContext _context;
        private readonly string _carbonApiKey = "NSpqUhg3dgGxq7jhPsGQA";

        public HabitosApiController(EcoHuellaDbContext context)
        {
            _context = context;
        }

        [HttpGet]
        public async Task<ActionResult<IEnumerable<Habito>>> GetHabitos()
        {
            return await _context.Habitos.ToListAsync();
        }

        [HttpPost]
        public async Task<ActionResult<Habito>> PostHabito([FromBody] Habito habito)
        {
            // Calculate CO2 using Carbon Interface API
            habito.CO2Calculado = await CalcularHuellaAPI(habito);

            _context.Habitos.Add(habito);
            await _context.SaveChangesAsync();

            return CreatedAtAction(nameof(GetHabitos), new { id = habito.Id }, habito);
        }

        private async Task<double> CalcularHuellaAPI(Habito habito)
        {
            try
            {
                using var client = new HttpClient();
                client.DefaultRequestHeaders.Add("Authorization", $"Bearer {_carbonApiKey}");
                
                object payload = null;

                if (habito.Categoria == "Transporte")
                {
                    payload = new
                    {
                        type = "vehicle",
                        distance_unit = "km",
                        distance_value = habito.ValorNumerico,
                        vehicle_model_id = "7268a9b7-17e8-4c8d-acca-57059252afe9"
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
            
            return habito.ValorNumerico * 0.2;
        }

        [HttpPut("{id}")]
        public async Task<IActionResult> PutHabito(int id, [FromBody] Habito habito)
        {
            if (id != habito.Id)
            {
                return BadRequest();
            }

            // Recalculate CO2 if it changed
            habito.CO2Calculado = await CalcularHuellaAPI(habito);

            _context.Entry(habito).State = EntityState.Modified;

            try
            {
                await _context.SaveChangesAsync();
            }
            catch (DbUpdateConcurrencyException)
            {
                if (!HabitoExists(id))
                {
                    return NotFound();
                }
                else
                {
                    throw;
                }
            }

            return NoContent();
        }

        [HttpDelete("{id}")]
        public async Task<IActionResult> DeleteHabito(int id)
        {
            var habito = await _context.Habitos.FindAsync(id);
            if (habito == null)
            {
                return NotFound();
            }

            _context.Habitos.Remove(habito);
            await _context.SaveChangesAsync();

            return NoContent();
        }

        private bool HabitoExists(int id)
        {
            return _context.Habitos.Any(e => e.Id == id);
        }
    }
}
