using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.Extensions.DependencyInjection;
using ToolRent.Api.Models;
using Xunit;

namespace ToolRent.Api.Tests;

/// <summary>Fixture compartida: una sola instancia de la API para toda la suite.</summary>
public class ApiFixture : IClassFixture<ToolRentFactory>
{
    public readonly ToolRentFactory Factory;
    public readonly HttpClient Client;

    public ApiFixture(ToolRentFactory factory)
    {
        Factory = factory;
        Client = factory.CreateClient();
    }
}

/// <summary>
/// Pruebas de integración de autenticación (login JWT, roles, protección de endpoints).
/// </summary>
public class AuthTests : ApiFixture
{
    public AuthTests(ToolRentFactory factory) : base(factory) { }

    [Fact]
    public async Task Login_ok_devuelve_token_y_rol()
    {
        var res = await Client.PostAsJsonAsync("/api/v1/Auth/login",
            new { Email = "admin@toolrent.cl", Password = "Admin2026*" });

        Assert.Equal(HttpStatusCode.OK, res.StatusCode);
        var body = await res.Content.ReadFromJsonAsync<JsonElement>();
        Assert.False(string.IsNullOrEmpty(body.GetProperty("token").GetString()));
        Assert.Equal("Administrador", body.GetProperty("rol").GetString());
    }

    [Fact]
    public async Task Login_con_password_invalida_responde_401()
    {
        var res = await Client.PostAsJsonAsync("/api/v1/Auth/login",
            new { Email = "admin@toolrent.cl", Password = "malaclave" });
        Assert.Equal(HttpStatusCode.Unauthorized, res.StatusCode);
    }

    [Fact]
    public async Task Login_con_email_inexistente_responde_401()
    {
        var res = await Client.PostAsJsonAsync("/api/v1/Auth/login",
            new { Email = "nadie@toolrent.cl", Password = "x" });
        Assert.Equal(HttpStatusCode.Unauthorized, res.StatusCode);
    }

    [Fact]
    public async Task Registro_email_duplicado_responde_409()
    {
        var res = await Client.PostAsJsonAsync("/api/v1/Auth/registro",
            new { Nombre = "Admin Duplicado", Email = "admin@toolrent.cl", Password = "Clave1234*" });
        Assert.Equal(HttpStatusCode.Conflict, res.StatusCode);
    }

    [Fact]
    public async Task Endpoint_protegido_sin_token_responde_401()
    {
        var res = await Client.GetAsync("/api/v1/Herramientas");
        Assert.Equal(HttpStatusCode.Unauthorized, res.StatusCode);
    }
}

/// <summary>
/// Pruebas de integración del CRUD del recurso principal (Herramienta),
/// incluyendo validación, códigos de estado y autorización por roles.
/// </summary>
public class HerramientasTests : ApiFixture
{
    public HerramientasTests(ToolRentFactory factory) : base(factory) { }

    private async Task<string> TokenAdminAsync()
    {
        var res = await Client.PostAsJsonAsync("/api/v1/Auth/login",
            new { Email = "admin@toolrent.cl", Password = "Admin2026*" });
        var body = await res.Content.ReadFromJsonAsync<JsonElement>();
        return body.GetProperty("token").GetString()!;
    }

    private HttpRequestMessage Autorizado(HttpMethod metodo, string ruta, HttpContent? content = null)
    {
        var req = new HttpRequestMessage(metodo, ruta);
        if (content != null) req.Content = content;
        req.Headers.Authorization = new("Bearer", TokenAdminAsync().GetAwaiter().GetResult());
        return req;
    }

    [Fact]
    public async Task Get_con_token_admin_responde_200()
    {
        var res = await Client.SendAsync(Autorizado(HttpMethod.Get, "/api/v1/Herramientas"));
        Assert.Equal(HttpStatusCode.OK, res.StatusCode);
    }

    [Fact]
    public async Task Post_crea_herramienta_y_responde_201()
    {
        var input = new { CodigoPatrimonial = "TR-TEST-001", Nombre = "Taladro test", Marca = "Bosch",
                          TarifaDiaria = 5000m, IdCategoria = 1 };
        var res = await Client.SendAsync(Autorizado(HttpMethod.Post, "/api/v1/Herramientas",
            JsonContent.Create(input)));

        Assert.Equal(HttpStatusCode.Created, res.StatusCode);
        var body = await res.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("Disponible", body.GetProperty("estado").GetString());
    }

    [Fact]
    public async Task Post_codigo_duplicado_responde_409()
    {
        var input = new { CodigoPatrimonial = "TR-TEST-DUP", Nombre = "Unica", Marca = "DeWalt",
                          TarifaDiaria = 3000m, IdCategoria = 2 };
        var primera = await Client.SendAsync(Autorizado(HttpMethod.Post, "/api/v1/Herramientas",
            JsonContent.Create(input)));
        Assert.Equal(HttpStatusCode.Created, primera.StatusCode);

        var segunda = await Client.SendAsync(Autorizado(HttpMethod.Post, "/api/v1/Herramientas",
            JsonContent.Create(input)));
        Assert.Equal(HttpStatusCode.Conflict, segunda.StatusCode);
    }

    [Fact]
    public async Task Post_con_tarifa_invalida_responde_400()
    {
        var input = new { CodigoPatrimonial = "TR-TEST-BAD", Nombre = "Mala tarifa", Marca = "Makita",
                          TarifaDiaria = -5m, IdCategoria = 1 };
        var res = await Client.SendAsync(Autorizado(HttpMethod.Post, "/api/v1/Herramientas",
            JsonContent.Create(input)));
        Assert.Equal(HttpStatusCode.BadRequest, res.StatusCode);
    }

    [Fact]
    public async Task Put_actualiza_y_delete_elimina()
    {
        var input = new { CodigoPatrimonial = "TR-TEST-EDIT", Nombre = "Inicial", Marca = "Milwaukee",
                          TarifaDiaria = 4000m, IdCategoria = 2 };
        var post = await Client.SendAsync(Autorizado(HttpMethod.Post, "/api/v1/Herramientas",
            JsonContent.Create(input)));
        var creado = await post.Content.ReadFromJsonAsync<JsonElement>();
        var id = creado.GetProperty("idHerramienta").GetInt32();

        var put = await Client.SendAsync(Autorizado(HttpMethod.Put, $"/api/v1/Herramientas/{id}",
            JsonContent.Create(input with { Nombre = "Actualizada" })));
        Assert.Equal(HttpStatusCode.NoContent, put.StatusCode);

        var del = await Client.SendAsync(Autorizado(HttpMethod.Delete, $"/api/v1/Herramientas/{id}"));
        Assert.Equal(HttpStatusCode.NoContent, del.StatusCode);

        var get = await Client.SendAsync(Autorizado(HttpMethod.Get, $"/api/v1/Herramientas/{id}"));
        Assert.Equal(HttpStatusCode.NotFound, get.StatusCode);
    }

    [Fact]
    public async Task Delete_con_codigo_inexistente_responde_404()
    {
        var del = await Client.SendAsync(Autorizado(HttpMethod.Delete, "/api/v1/Herramientas/99999"));
        Assert.Equal(HttpStatusCode.NotFound, del.StatusCode);
    }
}

/// <summary>
/// Pruebas de integración de autorización por roles:
/// el rol Cliente NO puede administrar recursos.
/// </summary>
public class RolesTests : ApiFixture
{
    public RolesTests(ToolRentFactory factory) : base(factory) { }

    private async Task<string> TokenClienteAsync()
    {
        var login = await Client.PostAsJsonAsync("/api/v1/Auth/login",
            new { Email = "admin@toolrent.cl", Password = "Admin2026*" });
        var adminBody = await login.Content.ReadFromJsonAsync<JsonElement>();

        var registro = await Client.PostAsJsonAsync("/api/v1/Auth/registro",
            new { Nombre = "Juan Cliente", Email = "cliente@toolrent.cl", Password = "Clave2026*" });
        // puede ya existir de otra prueba; no importa

        var res = await Client.PostAsJsonAsync("/api/v1/Auth/login",
            new { Email = "cliente@toolrent.cl", Password = "Clave2026*" });
        var body = await res.Content.ReadFromJsonAsync<JsonElement>();
        return body.GetProperty("token").GetString()!;
    }

    private HttpRequestMessage ConToken(HttpMethod metodo, string token, string ruta, HttpContent? content = null)
    {
        var req = new HttpRequestMessage(metodo, ruta);
        if (content != null) req.Content = content;
        req.Headers.Authorization = new("Bearer", token);
        return req;
    }

    [Fact]
    public async Task Cliente_puede_consultar_herramientas_pero_no_crearlas()
    {
        var token = await TokenClienteAsync();

        var get = await Client.SendAsync(ConToken(HttpMethod.Get, token, "/api/v1/Herramientas"));
        Assert.Equal(HttpStatusCode.OK, get.StatusCode);

        var post = await Client.SendAsync(ConToken(HttpMethod.Post, token, "/api/v1/Herramientas",
            JsonContent.Create(new { CodigoPatrimonial = "TR-NO-ROLE", Nombre = "X", Marca = "Y",
                                     TarifaDiaria = 1m, IdCategoria = 1 })));
        Assert.Equal(HttpStatusCode.Forbidden, post.StatusCode);
    }

    [Fact]
    public async Task Cliente_no_puede_administrar_clientes_ni_categorias()
    {
        var token = await TokenClienteAsync();

        var getClientes = await Client.SendAsync(ConToken(HttpMethod.Get, token, "/api/v1/Clientes"));
        Assert.Equal(HttpStatusCode.Forbidden, getClientes.StatusCode);

        var getCategorias = await Client.SendAsync(ConToken(HttpMethod.Get, token, "/api/v1/Categorias"));
        Assert.Equal(HttpStatusCode.Forbidden, getCategorias.StatusCode);
    }
}

/// <summary>
/// Pruebas de integración de las reglas de negocio del caso:
/// arriendos y mantenciones con sus transiciones de estado.
/// </summary>
public class ReglasNegocioTests : ApiFixture
{
    public ReglasNegocioTests(ToolRentFactory factory) : base(factory) { }

    private async Task<string> TokenAdminAsync()
    {
        var res = await Client.PostAsJsonAsync("/api/v1/Auth/login",
            new { Email = "admin@toolrent.cl", Password = "Admin2026*" });
        var body = await res.Content.ReadFromJsonAsync<JsonElement>();
        return body.GetProperty("token").GetString()!;
    }

    private HttpRequestMessage Admin(HttpMethod metodo, string ruta, HttpContent? content = null)
    {
        var req = new HttpRequestMessage(metodo, ruta);
        if (content != null) req.Content = content;
        req.Headers.Authorization = new("Bearer", TokenAdminAsync().GetAwaiter().GetResult());
        return req;
    }

    /// <summary>Siembra una herramienta y un cliente y devuelve (idHerramienta, idCliente).</summary>
    private async Task<(int herramienta, int cliente)> SembrarAsync(string codigo)
    {
        using var scope = Factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ToolRentDbContext>();

        var herramienta = new Herramienta
        {
            CodigoPatrimonial = codigo, Nombre = "Compresor", Marca = "Atlas Copco",
            TarifaDiaria = 10000m, Estado = "Disponible", IdCategoria = 3
        };
        var cliente = new Cliente { Nombre = "Constructora Sur", Email = $"{codigo}@sur.cl", Telefono = "912345678" };
        db.Herramientas.Add(herramienta);
        db.Clientes.Add(cliente);
        db.SaveChanges();
        return (herramienta.IdHerramienta, cliente.IdCliente);
    }

    [Fact]
    public async Task Arriendo_marca_herramienta_como_EnPrestamo_y_segundo_arriendo_falla()
    {
        var (idH, idC) = await SembrarAsync("TR-NB-ARR1");
        var input = new { IdHerramienta = idH, IdCliente = idC,
                          FechaInicio = DateTime.UtcNow, FechaFin = DateTime.UtcNow.AddDays(3) };

        var post = await Client.SendAsync(Admin(HttpMethod.Post, "/api/v1/Arriendos", JsonContent.Create(input)));
        Assert.Equal(HttpStatusCode.Created, post.StatusCode);

        var body = await post.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("Vigente", body.GetProperty("estado").GetString());
        Assert.Equal(30000m, body.GetProperty("montoTotal").GetDecimal()); // 3 días × 10000

        // la herramienta quedó En Prestamo
        using var scope = Factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ToolRentDbContext>();
        Assert.Equal("En Prestamo", db.Herramientas.First(h => h.IdHerramienta == idH).Estado);

        // segundo arriendo sobre la misma herramienta → 409
        var cliente2 = new Cliente { Nombre = "Otro", Email = "otro@x.cl" };
        db.Clientes.Add(cliente2); db.SaveChanges();
        var segundo = new { IdHerramienta = idH, IdCliente = cliente2.IdCliente,
                            FechaInicio = DateTime.UtcNow, FechaFin = DateTime.UtcNow.AddDays(2) };
        var res2 = await Client.SendAsync(Admin(HttpMethod.Post, "/api/v1/Arriendos", JsonContent.Create(segundo)));
        Assert.Equal(HttpStatusCode.Conflict, res2.StatusCode);
    }

    [Fact]
    public async Task Finalizar_arriendo_devuelve_herramienta_a_Disponible()
    {
        var (idH, idC) = await SembrarAsync("TR-NB-FIN");
        var input = new { IdHerramienta = idH, IdCliente = idC,
                          FechaInicio = DateTime.UtcNow, FechaFin = DateTime.UtcNow.AddDays(2) };
        var post = await Client.SendAsync(Admin(HttpMethod.Post, "/api/v1/Arriendos", JsonContent.Create(input)));
        var arriendo = await post.Content.ReadFromJsonAsync<JsonElement>();
        var idArriendo = arriendo.GetProperty("idArriendo").GetInt32();

        var fin = await Client.SendAsync(Admin(HttpMethod.Put, $"/api/v1/Arriendos/{idArriendo}/finalizar"));
        Assert.Equal(HttpStatusCode.NoContent, fin.StatusCode);

        using var scope = Factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ToolRentDbContext>();
        Assert.Equal("Disponible", db.Herramientas.First(h => h.IdHerramienta == idH).Estado);
        Assert.Equal("Finalizado", db.Arriendos.First(a => a.IdArriendo == idArriendo).Estado);
    }

    [Fact]
    public async Task Mantencion_pasa_a_EnMantencion_y_al_finalizar_a_Disponible()
    {
        var (idH, _) = await SembrarAsync("TR-NB-MAN");
        var input = new { IdHerramienta = idH, FechaInicio = DateTime.UtcNow,
                          Descripcion = "Cambio de carbones", Costo = 25000m };

        var post = await Client.SendAsync(Admin(HttpMethod.Post, "/api/v1/Mantenciones", JsonContent.Create(input)));
        Assert.Equal(HttpStatusCode.Created, post.StatusCode);

        using (var scope = Factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<ToolRentDbContext>();
            Assert.Equal("En Mantencion", db.Herramientas.First(h => h.IdHerramienta == idH).Estado);
        }

        // mientras está en mantención, no se puede arrendar
        var arriendo = new { IdHerramienta = idH, IdCliente = 1,
                             FechaInicio = DateTime.UtcNow, FechaFin = DateTime.UtcNow.AddDays(1) };
        var resArr = await Client.SendAsync(Admin(HttpMethod.Post, "/api/v1/Arriendos", JsonContent.Create(arriendo)));
        Assert.Equal(HttpStatusCode.Conflict, resArr.StatusCode);

        var mantencion = await post.Content.ReadFromJsonAsync<JsonElement>();
        var idM = mantencion.GetProperty("idMantencion").GetInt32();
        var fin = await Client.SendAsync(Admin(HttpMethod.Put, $"/api/v1/Mantenciones/{idM}/finalizar"));
        Assert.Equal(HttpStatusCode.NoContent, fin.StatusCode);

        using (var scope = Factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<ToolRentDbContext>();
            Assert.Equal("Disponible", db.Herramientas.First(h => h.IdHerramienta == idH).Estado);
        }
    }
}
