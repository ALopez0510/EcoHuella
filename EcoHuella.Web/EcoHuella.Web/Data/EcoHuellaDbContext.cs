using EcoHuella.Web.Models;
using Microsoft.EntityFrameworkCore;

namespace EcoHuella.Web.Data
{
    public class EcoHuellaDbContext : DbContext
    {
        public EcoHuellaDbContext(DbContextOptions<EcoHuellaDbContext> options) : base(options)
        {
        }

        public DbSet<Habito> Habitos { get; set; }
    }
}