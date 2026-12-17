using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace NovaStay.Data;

public class DesignTimeFactory : IDesignTimeDbContextFactory<HotelDbContext>
{
    public HotelDbContext CreateDbContext(string[] args)
    {
        var cfg = new ConfigurationBuilder().SetBasePath(Directory.GetCurrentDirectory()).AddJsonFile("appsettings.json")
            .AddUserSecrets<DesignTimeFactory>(optional : true).AddEnvironmentVariables().Build();
        return new HotelDbContext(new DbContextOptionsBuilder<HotelDbContext>().UseSqlServer(cfg.GetConnectionString("DefaultConnection")).Options);
    }
}
