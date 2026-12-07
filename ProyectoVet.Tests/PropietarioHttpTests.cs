using System.Net;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Hosting.Server;
using Microsoft.AspNetCore.Hosting.Server.Features;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using ProyectoVet.Controllers;
using ProyectoVet.Data;
using ProyectoVet.Models;
using ProyectoVet.Security;
using Xunit;

namespace ProyectoVet.Tests;

[Trait("Category", "Integration")]
public class PropietarioHttpTests : IAsyncLifetime
{
    private WebApplication _app = null!;
    private string _url = "";
    private const string Password = "Propietario123!";
    private DateTime Day => NextDay();

    private static DateTime NextDay()
    {
        var date = DateTime.Today.AddDays(2);
        return date.DayOfWeek == DayOfWeek.Sunday ? date.AddDays(1) : date;
    }

    public async Task InitializeAsync()
    {
        var root = new DirectoryInfo(Directory.GetCurrentDirectory());
        while (root != null && !Directory.Exists(Path.Combine(root.FullName, "ProyectoVet", "wwwroot"))) root = root.Parent;
        var builder = WebApplication.CreateBuilder(new WebApplicationOptions
        {
            ApplicationName = typeof(HomeController).Assembly.FullName,
            EnvironmentName = "Development",
            ContentRootPath = Path.Combine(root!.FullName, "ProyectoVet")
        });
        builder.Logging.ClearProviders();
        builder.WebHost.ConfigureKestrel(k => k.Listen(IPAddress.Loopback, 0));
        var database = Guid.NewGuid().ToString();
        builder.Services.AddDbContext<VeterinariaContext>(o => o.UseInMemoryDatabase(database));
        builder.Services.AddRoleSecurity().AddApplicationPart(typeof(HomeController).Assembly);
        builder.Services.AddDistributedMemoryCache();
        builder.Services.AddSession();
        _app = builder.Build();
        _app.UseStaticFiles();
        _app.UseRouting();
        _app.UseSession();
        _app.UseAuthentication();
        _app.UseAuthorization();
        _app.MapControllerRoute("default", "{controller=Auth}/{action=Login}/{id?}");
        using (var scope = _app.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<VeterinariaContext>();
            db.Roles.AddRange(new Role { IdRol = 1, NombreRol = "Veterinario" }, new Role { IdRol = 2, NombreRol = "Administrador" });
            db.Empleados.AddRange(
                new Empleado { IdEmpleado = 1, IdRol = 1, Nombre = "Veterinaria", Apellidos = "Activa", NumeroCedula = "V1", Telefono = "88888888", CorreoElectronico = "uno@test.local", Contrasena = "Personal123!", Activo = true },
                new Empleado { IdEmpleado = 2, IdRol = 2, Nombre = "Administradora", Apellidos = "Prueba", NumeroCedula = "A2", Telefono = "88888888", CorreoElectronico = "admin@test.local", Contrasena = "Personal123!", Activo = true },
                new Empleado { IdEmpleado = 3, IdRol = 1, Nombre = "VeterinarioOculto", Apellidos = "Inactivo", NumeroCedula = "V3", Telefono = "88888888", CorreoElectronico = "vet3@test.local", Contrasena = "Personal123!", Activo = false });
            for (var id = 1; id <= 2; id++)
            {
                var owner = new Dueno { IdDueno = id, Nombre = id == 1 ? "LauraPropietaria" : "OtroPropietario", Apellidos = "Prueba", NumeroCedula = $"D{id}", Telefono = "88888888", CorreoElectronico = id == 1 ? "uno@test.local" : "dos@test.local", Contrasena = Password, Activo = true };
                if (id == 1) owner.Contrasena = OwnerPasswords.Hash(owner, Password);
                db.Duenos.Add(owner);
                db.Mascotas.Add(new Mascota { IdMascota = id, NombreMascota = id == 1 ? "MascotaPropia" : "MascotaAjena", ClaseAnimal = "Perro", IdDueno = id, Activa = true });
                db.Citas.Add(new Cita { IdCita = id, IdMascota = id, IdEmpleado = 1, FechaHoraInicio = Day.AddHours(id == 1 ? 9 : 10), FechaHoraFin = Day.AddHours(id == 1 ? 9 : 10).AddMinutes(30), EstadoCita = "Pendiente", Motivo = id == 1 ? "MotivoPropio" : "MotivoAjeno" });
            }
            db.Especialidades.Add(new Especialidade { IdEspecialidad = 1, NombreEspecialidad = "Dermatología", Descripcion = "Atención de piel" });
            db.EmpleadosEspecialidades.Add(new EmpleadosEspecialidade { IdEmpleado = 1, IdEspecialidad = 1, EsPrincipal = true });
            db.Servicios.AddRange(
                new Servicio { IdServicio = 1, NombreServicio = "Control general", Descripcion = "Revisión general de la mascota", DuracionMinutos = 30, Activo = true },
                new Servicio { IdServicio = 2, NombreServicio = "Consulta de piel", Descripcion = "Evaluación de problemas de piel", DuracionMinutos = 60, Activo = true },
                new Servicio { IdServicio = 3, NombreServicio = "ServicioRetirado", Descripcion = "No disponible", DuracionMinutos = 45, Activo = false });
            await db.SaveChangesAsync();
        }
        await _app.StartAsync();
        _url = _app.Services.GetRequiredService<IServer>().Features.Get<IServerAddressesFeature>()!.Addresses.Single();
    }

    public async Task DisposeAsync() => await _app.DisposeAsync();
    private HttpClient Client() => new(new HttpClientHandler { AllowAutoRedirect = false }) { BaseAddress = new Uri(_url) };
    private static string Token(string html) => WebUtility.HtmlDecode(Regex.Match(html, "name=\"__RequestVerificationToken\"[^>]*value=\"([^\"]+)\"").Groups[1].Value);
    private async Task<HttpResponseMessage> PostAsync(HttpClient client, string url, Dictionary<string, string> fields, string tokenPage)
    {
        fields["__RequestVerificationToken"] = Token(await client.GetStringAsync(tokenPage));
        return await client.PostAsync(url, new FormUrlEncodedContent(fields));
    }
    private async Task LoginAsync(HttpClient client, int owner = 1)
    {
        var response = await PostAsync(client, "/Auth/LoginPropietario", new() { ["CorreoElectronico"] = owner == 1 ? "uno@test.local" : "dos@test.local", ["Contrasena"] = Password }, "/Auth/LoginPropietario");
        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        Assert.Equal("/Propietario/Index", response.Headers.Location!.OriginalString);
    }
    private Dictionary<string, string> Booking(int pet = 1, int vet = 1, int hour = 11) => new()
    {
        ["IdMascota"] = pet.ToString(), ["IdEmpleado"] = vet.ToString(), ["IdServicio"] = "1",
        ["FechaHoraInicio"] = Day.AddHours(hour).ToString("yyyy-MM-ddTHH:mm"),
        ["FechaHoraFin"] = Day.AddHours(hour).AddMinutes(30).ToString("yyyy-MM-ddTHH:mm"),
        ["Motivo"] = "NuevaReserva", ["Observaciones"] = "Observación del propietario"
    };
    private Dictionary<string, string> Registration() => new()
    {
        ["Nombre"] = "Nueva", ["Apellidos"] = "Propietaria", ["NumeroCedula"] = "D3", ["Telefono"] = "88888888",
        ["CorreoElectronico"] = "nueva@test.local", ["Contrasena"] = Password, ["ConfirmarContrasena"] = Password
    };
    private async Task WithDbAsync(Func<VeterinariaContext, Task> action)
    {
        using var scope = _app.Services.CreateScope();
        await action(scope.ServiceProvider.GetRequiredService<VeterinariaContext>());
    }

    [Fact]
    public async Task Registro_CreaCuentaConHash_YPermiteIniciarSesion()
    {
        using var client = Client();
        var fields = Registration();
        fields["Activo"] = "false";
        fields["IdDueno"] = "1";
        fields["IdRol"] = "2";
        var response = await PostAsync(client, "/Auth/Registro", fields, "/Auth/Registro");
        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        await WithDbAsync(async db =>
        {
            var owner = await db.Duenos.SingleAsync(d => d.CorreoElectronico == "nueva@test.local");
            Assert.NotEqual(1, owner.IdDueno);
            Assert.True(owner.Activo);
            Assert.NotEqual(Password, owner.Contrasena);
            Assert.True(owner.Contrasena.Length <= 100);
            Assert.True(OwnerPasswords.Verify(owner, Password));
        });
        var login = await PostAsync(client, "/Auth/LoginPropietario", new() { ["CorreoElectronico"] = "NUEVA@test.local", ["Contrasena"] = Password }, "/Auth/LoginPropietario");
        Assert.Equal(HttpStatusCode.Redirect, login.StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync("/Propietario/Index")).StatusCode);
    }

    [Theory]
    [InlineData("CorreoElectronico", "UNO@test.local")]
    [InlineData("NumeroCedula", "D1")]
    [InlineData("ConfirmarContrasena", "Distinta123!")]
    [InlineData("Contrasena", "corta")]
    [InlineData("Nombre", "   ")]
    public async Task Registro_Invalido_NoCreaNiReclamaCuenta(string field, string value)
    {
        using var client = Client();
        var fields = Registration(); fields[field] = value;
        Assert.Equal(HttpStatusCode.OK, (await PostAsync(client, "/Auth/Registro", fields, "/Auth/Registro")).StatusCode);
        await WithDbAsync(async db => Assert.Equal(2, await db.Duenos.CountAsync()));
    }

    [Theory]
    [InlineData("Incorrecta123!")]
    [InlineData("Personal123!")]
    public async Task Login_RechazaClaveIncorrectaOAunqueCoincidaConEmpleado(string password)
    {
        using var client = Client();
        Assert.Equal(HttpStatusCode.OK, (await PostAsync(client, "/Auth/LoginPropietario", new() { ["CorreoElectronico"] = "uno@test.local", ["Contrasena"] = password }, "/Auth/LoginPropietario")).StatusCode);
        Assert.Equal(HttpStatusCode.Redirect, (await client.GetAsync("/Propietario/Index")).StatusCode);
    }

    [Fact]
    public async Task Login_Legado_MigraHash_YRechazaCuentaDesactivada()
    {
        using var client = Client();
        await LoginAsync(client, 2);
        await WithDbAsync(async db =>
        {
            var owner = (await db.Duenos.FindAsync(2))!;
            Assert.NotEqual(Password, owner.Contrasena);
            Assert.True(OwnerPasswords.Verify(owner, Password));
            owner.Activo = false; await db.SaveChangesAsync();
        });
        Assert.Equal(HttpStatusCode.Redirect, (await client.GetAsync("/Propietario/Index")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await PostAsync(client, "/Auth/LoginPropietario", new() { ["CorreoElectronico"] = "dos@test.local", ["Contrasena"] = Password }, "/Auth/LoginPropietario")).StatusCode);
    }

    [Theory]
    [InlineData("/Propietario/Index")]
    [InlineData("/Propietario/Mascotas")]
    [InlineData("/Propietario/Citas")]
    [InlineData("/Propietario/DetalleCita/1")]
    [InlineData("/Propietario/Veterinarios")]
    [InlineData("/Propietario/Reservar")]
    [InlineData("/Propietario/EditarCita/1")]
    [InlineData("/Propietario/CancelarCita/1")]
    [InlineData("/Propietario/Disponibilidad")]
    [InlineData("/Home/Perfil")]
    public async Task Portal_MuestraSoloDatosPropios_YNoExponeNavegacionInterna(string route)
    {
        using var client = Client(); await LoginAsync(client);
        var response = await client.GetAsync(route);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var html = WebUtility.HtmlDecode(await response.Content.ReadAsStringAsync());
        Assert.DoesNotContain("MascotaAjena", html);
        Assert.DoesNotContain("MotivoAjeno", html);
        Assert.DoesNotContain("/Empleadoes", html);
        Assert.DoesNotContain("/Consultas", html);
        Assert.DoesNotContain("/Dueno", html);
        Assert.DoesNotContain("VeterinarioOculto", html);
        Assert.Contains("LauraPropietaria", html);
    }

    [Theory]
    [InlineData("/Mascotas/Index")]
    [InlineData("/Dueno/Index")]
    [InlineData("/Citas/Index")]
    [InlineData("/Citas/Edit/2")]
    [InlineData("/Consultas/Index")]
    [InlineData("/Empleadoes/Index")]
    public async Task Propietario_NoPuedeAccederAModulosInternos(string route)
    {
        using var client = Client(); await LoginAsync(client);
        var response = await client.GetAsync(route);
        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        Assert.Contains("AccessDenied", response.Headers.Location!.OriginalString);
    }

    [Theory]
    [InlineData("DetalleCita")]
    [InlineData("EditarCita")]
    [InlineData("CancelarCita")]
    public async Task CitaAjena_GetNoRevelaSuExistencia(string action)
    {
        using var client = Client(); await LoginAsync(client);
        Assert.Equal(HttpStatusCode.NotFound, (await client.GetAsync($"/Propietario/{action}/2")).StatusCode);
    }

    [Fact]
    public async Task CitaAjena_PostNoPermiteEditarNiCancelar()
    {
        using var client = Client(); await LoginAsync(client);
        Assert.Equal(HttpStatusCode.NotFound, (await PostAsync(client, "/Propietario/EditarCita/2", Booking(), "/Propietario/Reservar")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await PostAsync(client, "/Propietario/CancelarCita/2", new(), "/Propietario/Reservar")).StatusCode);
        await WithDbAsync(async db => Assert.Equal("Pendiente", (await db.Citas.FindAsync(2))!.EstadoCita));
    }

    [Fact]
    public async Task Reserva_Valida_GuardaSinAceptarEstadoNiAutorEnviadosPorCliente()
    {
        using var client = Client(); await LoginAsync(client);
        var fields = Booking();
        fields["EstadoCita"] = "Completada"; fields["CreadaPorEmpleadoId"] = "2"; fields["IdCita"] = "2";
        Assert.Equal(HttpStatusCode.Redirect, (await PostAsync(client, "/Propietario/Reservar", fields, "/Propietario/Reservar")).StatusCode);
        await WithDbAsync(async db =>
        {
            var appointment = await db.Citas.SingleAsync(c => c.Motivo == "NuevaReserva");
            Assert.Equal(1, appointment.IdMascota);
            Assert.Equal("Pendiente", appointment.EstadoCita);
            Assert.Null(appointment.CreadaPorEmpleadoId);
            Assert.Equal(3, await db.Citas.CountAsync());
        });
    }

    [Theory]
    [InlineData(2, 1, 11)] // mascota ajena
    [InlineData(1, 2, 11)] // administrador en lugar de veterinario
    [InlineData(1, 3, 11)] // veterinario inactivo
    [InlineData(1, 1, 10)] // veterinario ocupado por otro propietario
    [InlineData(1, 1, 9)]  // mascota ocupada
    [InlineData(1, 1, 7)]  // fuera de horario
    public async Task Reserva_RechazaDatosOConflictosInvalidos(int pet, int vet, int hour)
    {
        using var client = Client(); await LoginAsync(client);
        Assert.Equal(HttpStatusCode.OK, (await PostAsync(client, "/Propietario/Reservar", Booking(pet, vet, hour), "/Propietario/Reservar")).StatusCode);
        await WithDbAsync(async db => Assert.Equal(2, await db.Citas.CountAsync()));
    }

    [Theory]
    [InlineData("Pasada")]
    [InlineData("Domingo")]
    [InlineData("SinServicio")]
    [InlineData("SinMotivo")]
    public async Task Reserva_RechazaFechasDuracionesYMotivoInvalidos(string scenario)
    {
        using var client = Client(); await LoginAsync(client);
        var fields = Booking();
        if (scenario == "SinMotivo") fields["Motivo"] = "";
        if (scenario == "SinServicio") fields["IdServicio"] = "0";
        if (scenario is "Pasada" or "Domingo")
        {
            var day = scenario == "Pasada" ? Day.AddYears(-1) : Day.AddDays(((int)DayOfWeek.Sunday - (int)Day.DayOfWeek + 7) % 7);
            fields["FechaHoraInicio"] = day.AddHours(11).ToString("yyyy-MM-ddTHH:mm");
            fields["FechaHoraFin"] = day.AddHours(11).AddMinutes(30).ToString("yyyy-MM-ddTHH:mm");
        }
        Assert.Equal(HttpStatusCode.OK, (await PostAsync(client, "/Propietario/Reservar", fields, "/Propietario/Reservar")).StatusCode);
        await WithDbAsync(async db => Assert.Equal(2, await db.Citas.CountAsync()));
    }

    [Fact]
    public async Task Editar_ConservaEstadoYAutor_YRechazaConflictoConOtraCita()
    {
        using var client = Client(); await LoginAsync(client);
        Assert.Equal(HttpStatusCode.OK, (await PostAsync(client, "/Propietario/EditarCita/1", Booking(hour: 10), "/Propietario/EditarCita/1")).StatusCode);
        var fields = Booking(); fields["EstadoCita"] = "Completada";
        Assert.Equal(HttpStatusCode.Redirect, (await PostAsync(client, "/Propietario/EditarCita/1", fields, "/Propietario/EditarCita/1")).StatusCode);
        await WithDbAsync(async db =>
        {
            var appointment = (await db.Citas.FindAsync(1))!;
            Assert.Equal(Day.AddHours(11), appointment.FechaHoraInicio);
            Assert.Equal("Pendiente", appointment.EstadoCita);
            Assert.Null(appointment.CreadaPorEmpleadoId);
        });
    }

    [Fact]
    public async Task Disponibilidad_CancelacionLiberaHorario_YPermiteNuevaReserva()
    {
        using var client = Client(); await LoginAsync(client);
        var route = $"/Propietario/Disponibilidad?Fecha={Day:yyyy-MM-dd}&IdEmpleado=1&IdMascota=1&IdServicio=1";
        Assert.DoesNotContain(">09:00</a>", await client.GetStringAsync(route));
        var before = await client.GetStringAsync("/Propietario/CancelarCita/1");
        await WithDbAsync(async db => Assert.Equal("Pendiente", (await db.Citas.FindAsync(1))!.EstadoCita));
        Assert.Equal(HttpStatusCode.Redirect, (await PostAsync(client, "/Propietario/CancelarCita/1", new(), "/Propietario/CancelarCita/1")).StatusCode);
        Assert.Contains(">09:00</a>", await client.GetStringAsync(route));
        Assert.Equal(HttpStatusCode.Redirect, (await PostAsync(client, "/Propietario/Reservar", Booking(hour: 9), "/Propietario/Reservar")).StatusCode);
        await WithDbAsync(async db => Assert.Equal("Cancelada", (await db.Citas.FindAsync(1))!.EstadoCita));
    }

    [Theory]
    [InlineData("Completada", false)]
    [InlineData("Cancelada", false)]
    [InlineData("No asistio", false)]
    [InlineData("Pendiente", true)]
    public async Task CitaCerradaOPasada_NoPermiteModificarNiCancelar(string state, bool past)
    {
        await WithDbAsync(async db => { var c = (await db.Citas.FindAsync(1))!; c.EstadoCita = state; if (past) c.FechaHoraInicio = DateTime.Today.AddDays(-1); await db.SaveChangesAsync(); });
        using var client = Client(); await LoginAsync(client);
        foreach (var action in new[] { "EditarCita", "CancelarCita" })
        {
            Assert.Equal(HttpStatusCode.Redirect, (await PostAsync(client, $"/Propietario/{action}/1", Booking(), "/Propietario/Reservar")).StatusCode);
        }
        await WithDbAsync(async db => Assert.Equal(state, (await db.Citas.FindAsync(1))!.EstadoCita));
    }

    [Fact]
    public async Task Post_SinAntiforgery_NoModificaDatos_YLogoutRevocaAcceso()
    {
        using var client = Client(); await LoginAsync(client);
        foreach (var route in new[] { "/Propietario/Reservar", "/Propietario/EditarCita/1", "/Propietario/CancelarCita/1", "/Auth/Logout" })
            Assert.Equal(HttpStatusCode.BadRequest, (await client.PostAsync(route, new FormUrlEncodedContent(Booking()))).StatusCode);
        Assert.Equal(HttpStatusCode.Redirect, (await PostAsync(client, "/Auth/Logout", new(), "/Propietario/Reservar")).StatusCode);
        Assert.Equal(HttpStatusCode.Redirect, (await client.GetAsync("/Propietario/Index")).StatusCode);
    }

    [Fact]
    public async Task AnonimoYEmpleado_NoAccedenAlPortalPrivado()
    {
        using var client = Client();
        Assert.Equal(HttpStatusCode.Redirect, (await client.GetAsync("/Propietario/Mascotas")).StatusCode);
        var login = await PostAsync(client, "/Auth/Login", new() { ["correoElectronico"] = "uno@test.local", ["contrasena"] = "Personal123!" }, "/Auth/Login");
        Assert.Equal(HttpStatusCode.Redirect, login.StatusCode);
        var response = await client.GetAsync("/Propietario/Mascotas");
        Assert.Contains("AccessDenied", response.Headers.Location!.OriginalString);
    }

    [Fact]
    public async Task Recepcion_RestableceAccesoSinExponerHash_YConservaClaveSiSeDejaVacia()
    {
        using var client = Client();
        await PostAsync(client, "/Auth/Login", new() { ["correoElectronico"] = "admin@test.local", ["contrasena"] = "Personal123!" }, "/Auth/Login");
        var html = await client.GetStringAsync("/Dueno/Edit/1");
        Assert.DoesNotContain("AQAAAA", html);
        var fields = new Dictionary<string, string> { ["IdDueno"] = "1", ["Nombre"] = "LauraPropietaria", ["Apellidos"] = "Prueba", ["NumeroCedula"] = "D1", ["Telefono"] = "88888888", ["CorreoElectronico"] = "uno@test.local", ["Activo"] = "true", ["Contrasena"] = "" };
        Assert.Equal(HttpStatusCode.Redirect, (await PostAsync(client, "/Dueno/Edit/1", fields, "/Dueno/Edit/1")).StatusCode);
        await WithDbAsync(async db => Assert.True(OwnerPasswords.Verify((await db.Duenos.FindAsync(1))!, Password)));
        fields["Contrasena"] = "NuevaClave123!";
        Assert.Equal(HttpStatusCode.Redirect, (await PostAsync(client, "/Dueno/Edit/1", fields, "/Dueno/Edit/1")).StatusCode);
        await WithDbAsync(async db => { var owner = (await db.Duenos.FindAsync(1))!; Assert.True(OwnerPasswords.Verify(owner, "NuevaClave123!")); Assert.False(OwnerPasswords.Verify(owner, Password)); });
    }

    private async Task AdminLoginAsync(HttpClient client)
    {
        var result = await PostAsync(client, "/Auth/Login", new() { ["correoElectronico"] = "admin@test.local", ["contrasena"] = "Personal123!" }, "/Auth/Login");
        Assert.Equal(HttpStatusCode.Redirect, result.StatusCode);
    }

    [Theory]
    [InlineData("Completada", "Pendiente", false)]
    [InlineData("Cancelada", "Confirmada", false)]
    [InlineData("Confirmada", "Pendiente", false)]
    [InlineData("Pendiente", "Confirmada", true)]
    [InlineData("Confirmada", "Completada", true)]
    [InlineData("Confirmada", "No asistio", true)]
    public async Task Estados_PersonalValidaPostManipuladoYRenderizaOpciones(string previous, string next, bool allowed)
    {
        await WithDbAsync(async db => { (await db.Citas.FindAsync(1))!.EstadoCita = previous; await db.SaveChangesAsync(); });
        using var client = Client(); await AdminLoginAsync(client);
        var html = await client.GetStringAsync("/Citas/Edit/1");
        var select = Regex.Match(html, "<select[^>]*name=\"EstadoCita\"[^>]*>(.*?)</select>", RegexOptions.Singleline).Groups[1].Value;
        Assert.NotEmpty(select);
        Assert.Equal(allowed, select.Contains($"value=\"{next}\""));
        var fields = Booking(hour: 9);
        fields["IdCita"] = "1"; fields["EstadoCita"] = next;
        fields["__RequestVerificationToken"] = Token(html);

        var response = await client.PostAsync("/Citas/Edit/1", new FormUrlEncodedContent(fields));

        Assert.Equal(allowed ? HttpStatusCode.Redirect : HttpStatusCode.OK, response.StatusCode);
        if (!allowed) Assert.Contains("No se permite cambiar", await response.Content.ReadAsStringAsync());
        await WithDbAsync(async db => Assert.Equal(allowed ? next : previous, (await db.Citas.FindAsync(1))!.EstadoCita));
    }

    [Fact]
    public async Task Estados_FormularioAntiguoNoReabreCitaCanceladaPosteriormente()
    {
        using var client = Client(); await AdminLoginAsync(client);
        var html = await client.GetStringAsync("/Citas/Edit/1");
        await WithDbAsync(async db => { (await db.Citas.FindAsync(1))!.EstadoCita = "Cancelada"; await db.SaveChangesAsync(); });
        var fields = Booking(hour: 9);
        fields["IdCita"] = "1"; fields["EstadoCita"] = "Confirmada";
        fields["__RequestVerificationToken"] = Token(html);

        var response = await client.PostAsync("/Citas/Edit/1", new FormUrlEncodedContent(fields));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Contains("No se permite cambiar", await response.Content.ReadAsStringAsync());
        await WithDbAsync(async db => Assert.Equal("Cancelada", (await db.Citas.FindAsync(1))!.EstadoCita));
    }

    [Theory]
    [InlineData("Pendiente", true)]
    [InlineData("Confirmada", true)]
    [InlineData("Completada", false)]
    [InlineData("Cancelada", false)]
    [InlineData("No asistio", false)]
    public async Task Estados_CrearNoAceptaEstadosFinalesNiIdentificadorDelCliente(string state, bool allowed)
    {
        using var client = Client(); await AdminLoginAsync(client);
        var fields = Booking();
        fields["IdCita"] = "1"; fields["EstadoCita"] = state;

        var response = await PostAsync(client, "/Citas/Create", fields, "/Citas/Create");

        Assert.Equal(allowed ? HttpStatusCode.Redirect : HttpStatusCode.OK, response.StatusCode);
        if (!allowed) Assert.Contains("Una cita nueva debe quedar", await response.Content.ReadAsStringAsync());
        await WithDbAsync(async db =>
        {
            Assert.Equal(allowed ? 3 : 2, await db.Citas.CountAsync());
            Assert.Equal("Pendiente", (await db.Citas.FindAsync(1))!.EstadoCita);
            if (allowed) Assert.Equal(state, (await db.Citas.SingleAsync(c => c.IdCita > 2)).EstadoCita);
        });
    }

    private Dictionary<string, string> ServiceForm(int id = 0, int minutes = 45, bool active = true) => new()
    {
        ["IdServicio"] = id.ToString(), ["NombreServicio"] = "Servicio de prueba",
        ["Descripcion"] = "Descripción del servicio de prueba", ["DuracionMinutos"] = minutes.ToString(), ["Activo"] = active.ToString()
    };

    [Fact]
    public async Task Servicios_AdministradorCreaEditaYRetiraDelCatalogoSinBorrar()
    {
        using var admin = Client(); await AdminLoginAsync(admin);
        Assert.Equal(HttpStatusCode.Redirect, (await PostAsync(admin, "/Servicios/Create", ServiceForm(), "/Servicios/Create")).StatusCode);
        int id = 0;
        await WithDbAsync(async db => { var service = await db.Servicios.SingleAsync(s => s.NombreServicio == "Servicio de prueba"); id = service.IdServicio; Assert.Equal(45, service.DuracionMinutos); });
        using var owner = Client(); await LoginAsync(owner);
        var published = await owner.GetStringAsync("/Propietario/Servicios");
        Assert.Contains("Servicio de prueba", published);
        Assert.Contains("45 minutos", published);
        Assert.DoesNotContain("ServicioRetirado", published);
        Assert.Equal(HttpStatusCode.Redirect, (await PostAsync(admin, $"/Servicios/Edit/{id}", ServiceForm(id, 90, false), $"/Servicios/Edit/{id}")).StatusCode);
        Assert.DoesNotContain("Servicio de prueba", await owner.GetStringAsync("/Propietario/Servicios"));
        await WithDbAsync(async db => { var service = (await db.Servicios.FindAsync(id))!; Assert.False(service.Activo); Assert.Equal(90, service.DuracionMinutos); });
    }

    [Theory]
    [InlineData("NombreServicio", "   ")]
    [InlineData("NombreServicio", " CONTROL GENERAL ")]
    [InlineData("Descripcion", "")]
    [InlineData("DuracionMinutos", "4")]
    [InlineData("DuracionMinutos", "481")]
    public async Task Servicios_AdministradorNoPublicaDatosInvalidos(string key, string value)
    {
        using var client = Client(); await AdminLoginAsync(client);
        var fields = ServiceForm(); fields[key] = value;
        Assert.Equal(HttpStatusCode.OK, (await PostAsync(client, "/Servicios/Create", fields, "/Servicios/Create")).StatusCode);
        await WithDbAsync(async db => Assert.Equal(3, await db.Servicios.CountAsync()));
    }

    [Fact]
    public async Task Servicios_PropietarioNoPuedeAdministrarNiCambiarEstado()
    {
        using var client = Client(); await LoginAsync(client);
        foreach (var path in new[] { "/Servicios/Index", "/Servicios/Create", "/Servicios/Edit/1" })
        {
            var response = await client.GetAsync(path);
            Assert.Contains("AccessDenied", response.Headers.Location!.OriginalString);
        }
        var result = await PostAsync(client, "/Servicios/Edit/1", ServiceForm(1, 5, false), "/Propietario/Reservar");
        Assert.Contains("AccessDenied", result.Headers.Location!.OriginalString);
        await WithDbAsync(async db => Assert.True((await db.Servicios.FindAsync(1))!.Activo));
    }

    [Theory]
    [InlineData("3")]
    [InlineData("99999")]
    public async Task Servicios_NoPermiteReservarNiBuscarServiciosRetiradosOInexistentes(string service)
    {
        using var client = Client(); await LoginAsync(client);
        var fields = Booking(); fields["IdServicio"] = service;
        Assert.Equal(HttpStatusCode.OK, (await PostAsync(client, "/Propietario/Reservar", fields, "/Propietario/Reservar")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await client.GetAsync($"/Propietario/Reservar?idServicio={service}")).StatusCode);
        var availability = await client.GetStringAsync($"/Propietario/Disponibilidad?Fecha={Day:yyyy-MM-dd}&IdServicio={service}&IdEmpleado=1&IdMascota=1");
        Assert.DoesNotContain("asp-route-inicio", availability);
        Assert.DoesNotContain(">11:00</a>", availability);
        await WithDbAsync(async db => Assert.Equal(2, await db.Citas.CountAsync()));
    }

    [Fact]
    public async Task Servicio_DeterminaDuracionDelServidor_IgnorandoFinYDuracionManipulados()
    {
        using var client = Client(); await LoginAsync(client);
        var fields = Booking(); fields["IdServicio"] = "2"; fields["FechaHoraFin"] = "dato-manipulado"; fields["DuracionMinutos"] = "5";
        Assert.Equal(HttpStatusCode.Redirect, (await PostAsync(client, "/Propietario/Reservar", fields, "/Propietario/Reservar")).StatusCode);
        await WithDbAsync(async db =>
        {
            var appointment = await db.Citas.SingleAsync(c => c.Motivo == "NuevaReserva");
            Assert.Equal(2, appointment.IdServicio);
            Assert.Equal(Day.AddHours(12), appointment.FechaHoraFin);
        });
        var html = await client.GetStringAsync("/Propietario/Citas");
        Assert.Contains("Consulta de piel", html);
    }

    [Fact]
    public async Task Disponibilidad_UsaServicioYConservaSeleccion_EnLugarDeDuracionDeQuery()
    {
        using var client = Client(); await LoginAsync(client);
        var html = await client.GetStringAsync($"/Propietario/Disponibilidad?Fecha={Day:yyyy-MM-dd}&IdServicio=2&IdEmpleado=1&IdMascota=1&Duracion=5");
        Assert.Contains("60 minutos", html);
        Assert.Contains(">18:00</a>", html);
        Assert.DoesNotContain(">18:15</a>", html);
        Assert.Contains("idServicio=2", html, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task Servicio_RechazaSolapamientoConParteFinalDeLaDuracionReal()
    {
        await WithDbAsync(async db => { db.Citas.Add(new Cita { IdMascota = 2, IdEmpleado = 1, FechaHoraInicio = Day.AddHours(12), FechaHoraFin = Day.AddHours(12).AddMinutes(30), Motivo = "Ocupado", EstadoCita = "Pendiente" }); await db.SaveChangesAsync(); });
        using var client = Client(); await LoginAsync(client);
        var fields = Booking(); fields["IdServicio"] = "2"; fields["FechaHoraInicio"] = Day.AddHours(11).AddMinutes(30).ToString("yyyy-MM-ddTHH:mm"); fields["FechaHoraFin"] = Day.AddHours(11).AddMinutes(35).ToString("yyyy-MM-ddTHH:mm");
        Assert.Equal(HttpStatusCode.OK, (await PostAsync(client, "/Propietario/Reservar", fields, "/Propietario/Reservar")).StatusCode);
        await WithDbAsync(async db => Assert.False(await db.Citas.AnyAsync(c => c.Motivo == "NuevaReserva")));
    }

    [Fact]
    public async Task Servicio_CambiarDuracionODesactivarNoReescribeCitas_YSePermiteCancelarlas()
    {
        using var owner = Client(); await LoginAsync(owner);
        Assert.Equal(HttpStatusCode.Redirect, (await PostAsync(owner, "/Propietario/Reservar", Booking(), "/Propietario/Reservar")).StatusCode);
        int appointmentId = 0;
        await WithDbAsync(async db =>
        {
            appointmentId = (await db.Citas.SingleAsync(c => c.Motivo == "NuevaReserva")).IdCita;
            var service = (await db.Servicios.FindAsync(1))!; service.DuracionMinutos = 120; service.Activo = false; await db.SaveChangesAsync();
        });
        await WithDbAsync(async db => Assert.Equal(Day.AddHours(11).AddMinutes(30), (await db.Citas.FindAsync(appointmentId))!.FechaHoraFin));
        Assert.Equal(HttpStatusCode.Redirect, (await PostAsync(owner, $"/Propietario/CancelarCita/{appointmentId}", new(), $"/Propietario/CancelarCita/{appointmentId}")).StatusCode);
        await WithDbAsync(async db => { var c = (await db.Citas.FindAsync(appointmentId))!; Assert.Equal("Cancelada", c.EstadoCita); Assert.Equal(1, c.IdServicio); });
    }

    [Fact]
    public async Task Servicios_SinAntiforgeryNoModificaCatalogo()
    {
        using var client = Client(); await AdminLoginAsync(client);
        Assert.Equal(HttpStatusCode.BadRequest, (await client.PostAsync("/Servicios/Create", new FormUrlEncodedContent(ServiceForm()))).StatusCode);
        await WithDbAsync(async db => Assert.Equal(3, await db.Servicios.CountAsync()));
    }

    [Fact]
    public async Task ServicioInactivo_RecepcionConservaReferenciaPeroNoPuedeReprogramarlo()
    {
        await WithDbAsync(async db =>
        {
            (await db.Citas.FindAsync(1))!.IdServicio = 1;
            (await db.Servicios.FindAsync(1))!.Activo = false;
            await db.SaveChangesAsync();
        });
        using var client = Client(); await AdminLoginAsync(client);
        var fields = Booking(hour: 9); fields["IdCita"] = "1"; fields["EstadoCita"] = "Confirmada";
        Assert.Equal(HttpStatusCode.Redirect, (await PostAsync(client, "/Citas/Edit/1", fields, "/Citas/Edit/1")).StatusCode);
        fields["FechaHoraInicio"] = Day.AddHours(11).ToString("yyyy-MM-ddTHH:mm");
        fields["FechaHoraFin"] = Day.AddHours(11).AddMinutes(30).ToString("yyyy-MM-ddTHH:mm");
        Assert.Equal(HttpStatusCode.OK, (await PostAsync(client, "/Citas/Edit/1", fields, "/Citas/Edit/1")).StatusCode);
        await WithDbAsync(async db =>
        {
            var appointment = (await db.Citas.FindAsync(1))!;
            Assert.Equal(1, appointment.IdServicio);
            Assert.Equal("Confirmada", appointment.EstadoCita);
            Assert.Equal(Day.AddHours(9), appointment.FechaHoraInicio);
        });
    }

    [Fact]
    public async Task Servicios_SinOfertaActivaMuestraEstadoVacioYRechazaReservas()
    {
        await WithDbAsync(async db => { foreach (var service in await db.Servicios.ToListAsync()) service.Activo = false; await db.SaveChangesAsync(); });
        using var client = Client(); await LoginAsync(client);
        var html = await client.GetStringAsync("/Propietario/Servicios");
        Assert.Contains("No hay servicios disponibles", html);
        Assert.Equal(HttpStatusCode.OK, (await PostAsync(client, "/Propietario/Reservar", Booking(), "/Propietario/Reservar")).StatusCode);
        await WithDbAsync(async db => Assert.Equal(2, await db.Citas.CountAsync()));
    }
}
