using Microsoft.EntityFrameworkCore;
using LoginBackendAPI.Models;

namespace LoginBackendAPI
{
    public class DataContext : DbContext
    {
        public DataContext(DbContextOptions<DataContext> options) : base(options) { }

        public DbSet<User> Users { get; set; }
    }
}