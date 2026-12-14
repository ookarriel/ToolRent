using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using ToolRent.Api.Models;

namespace ToolRent.Api.Tests;

/// <summary>
/// Fábrica que levanta la API completa (routing → controladores → repositorios
/// → EF) en memoria para las pruebas de integración: sustituye el proveedor
/// SQL Server por InMemory y fija configuración de prueba.
/// </summary>
public class ToolRentFactory : WebApplicationFactory<Program>
{
    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Development");

        // Configuración sin secretos ni BD real
        builder.UseSetting("ConnectionStrings:ToolRentDb", "Server=test");
        builder.UseSetting("Jwt:Key", "ClaveDePruebasIntegracion32Caracteres!!");

        builder.ConfigureTestServices(services =>
        {
            // quita la configuración SQL Server y registra InMemory
            services.RemoveAll(typeof(DbContextOptions<ToolRentDbContext>));
            services.RemoveAll(typeof(DbContextOptions));
            services.AddDbContext<ToolRentDbContext>(options =>
                options.UseInMemoryDatabase("toolrent-tests"));
        });
    }
}
