using System.ComponentModel.DataAnnotations;

namespace EcoHuella.Web.Models
{
    public class Habito
    {
        [Key]
        public int Id { get; set; }

        [Required]
        public string Categoria { get; set; } 

        [Required]
        public string Detalle { get; set; } 

        [Required]
        public double ValorNumerico { get; set; } 

        public double CO2Calculado { get; set; } 
        public DateTime FechaRegistro { get; set; } = DateTime.Now;
    }
}