using System.Diagnostics;
using System.Net;
using System.Text.Json;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Hosting.Server;
using Microsoft.AspNetCore.Hosting.Server.Features;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using ProyectoVet.Controllers;
using ProyectoVet.Data;
using ProyectoVet.Models;
using ProyectoVet.Security;

// Execute from the repository root. Never uses the application's connection string.
var directory = new DirectoryInfo(Directory.GetCurrentDirectory());
while (directory != null && !Directory.Exists(Path.Combine(directory.FullName, "ProyectoVet", "wwwroot")))
    directory = directory.Parent;
if (directory == null)
    throw new InvalidOperationException("Ejecutar desde la raíz del repositorio.");
var root = directory.FullName;
var database = "ProyectoVet_Validation_" + Guid.NewGuid().ToString("N");
var connection = new SqlConnectionStringBuilder
{
    DataSource = @"(localdb)\MSSQLLocalDB", InitialCatalog = database,
    IntegratedSecurity = true, TrustServerCertificate = true
}.ConnectionString;
var builder = WebApplication.CreateBuilder(new WebApplicationOptions
{
    ApplicationName = typeof(HomeController).Assembly.FullName,
    ContentRootPath = Path.Combine(root, "ProyectoVet"), EnvironmentName = "Development"
});
builder.Logging.ClearProviders();
builder.Logging.AddConsole().SetMinimumLevel(LogLevel.Warning);
builder.Logging.AddFilter((category, level) => level >= LogLevel.Warning);
builder.WebHost.ConfigureKestrel(k => k.Listen(IPAddress.Loopback, 0));
builder.Services.AddDbContext<VeterinariaContext>(o => o.UseSqlServer(connection));
builder.Services.AddRoleSecurity().AddApplicationPart(typeof(HomeController).Assembly);
builder.Services.AddDistributedMemoryCache();
builder.Services.AddSession();
await using var app = builder.Build();
app.UseStaticFiles();
app.UseRouting();
app.UseSession();
app.UseAuthentication();
app.UseAuthorization();
app.MapControllerRoute("default", "{controller=Auth}/{action=Login}/{id?}");
var options = new DbContextOptionsBuilder<VeterinariaContext>().UseSqlServer(connection).Options;
await using var db = new VeterinariaContext(options);
var concurrencyOnly = args.Contains("--concurrency-only");
var output = Path.Combine(root, "performance", concurrencyOnly ? "sql-diagnostic" : "authenticated");
Directory.CreateDirectory(output);
const string password = "SyntheticValidation123!";
var report = new List<object>();
var failed = false;
try
{
    Console.WriteLine("Creando base SQL temporal: " + database);
    await db.Database.EnsureCreatedAsync();
    Console.WriteLine("SQL conectado; preparando datos sintéticos.");
    db.Roles.AddRange(new Role { NombreRol = "Administrador" }, new Role { NombreRol = "Veterinario" });
    await db.SaveChangesAsync();
    var adminRole = await db.Roles.SingleAsync(r => r.NombreRol == "Administrador");
    var vetRole = await db.Roles.SingleAsync(r => r.NombreRol == "Veterinario");
    for (var i = 0; i <= 5; i++)
        db.Empleados.Add(new Empleado { Nombre = "Sintetico" + i, Apellidos = "Prueba", NumeroCedula = "E" + i,
            Telefono = "88888888", CorreoElectronico = i == 0 ? "admin@test.local" : $"vet{i}@test.local",
            Contrasena = password, IdRol = i == 0 ? adminRole.IdRol : vetRole.IdRol, Activo = true,
            FechaContratacion = DateOnly.FromDateTime(DateTime.Today) });
    var owner = new Dueno { Nombre = "Propietario", Apellidos = "Sintetico", NumeroCedula = "D1",
        Telefono = "88888888", CorreoElectronico = "owner@test.local", Activo = true };
    owner.Contrasena = OwnerPasswords.Hash(owner, password);
    db.Duenos.Add(owner);
    var service = new Servicio { NombreServicio = "Control sintetico", Descripcion = "Solo validacion",
        DuracionMinutos = 30, Activo = true };
    db.Servicios.Add(service);
    await db.SaveChangesAsync();
    for (var i = 1; i <= 10; i++)
        db.Mascotas.Add(new Mascota { NombreMascota = "Paciente" + i, ClaseAnimal = "Perro", IdDueno = owner.IdDueno, Activa = true });
    await db.SaveChangesAsync();
    var pets = await db.Mascotas.OrderBy(m => m.IdMascota).ToListAsync();
    var vets = await db.Empleados.Where(e => e.IdRol == vetRole.IdRol).OrderBy(e => e.IdEmpleado).ToListAsync();
    foreach (var pet in pets)
        db.ExpedientesClinicos.Add(new ExpedientesClinico { IdMascota = pet.IdMascota, FechaApertura = DateTime.Today });
    await db.SaveChangesAsync();
    foreach (var record in await db.ExpedientesClinicos.ToListAsync())
        for (var i = 0; i < 10; i++)
            db.Consultas.Add(new Consulta { IdExpediente = record.IdExpediente, IdVeterinario = vets[0].IdEmpleado,
                FechaConsulta = DateTime.Today.AddDays(-i), MotivoConsulta = "Control sintetico", Diagnostico = "Dato de prueba" });
    await db.SaveChangesAsync();
    await app.StartAsync();
    Console.WriteLine("Servidor iniciado; comenzando reservas simultáneas.");
    var url = app.Services.GetRequiredService<IServer>().Features.Get<IServerAddressesFeature>()!.Addresses.Single();
    HttpClient Client() => new(new HttpClientHandler { AllowAutoRedirect = false }) { BaseAddress = new Uri(url), Timeout = TimeSpan.FromSeconds(60) };
    static string Token(string html)
    {
        var match = Regex.Match(html, "name=\"__RequestVerificationToken\"[^>]*value=\"([^\"]+)\"");
        if (!match.Success) throw new InvalidOperationException("No se encontró antiforgery.");
        return WebUtility.HtmlDecode(match.Groups[1].Value);
    }
    async Task Login(HttpClient client, bool staff)
    {
        var path = staff ? "/Auth/Login" : "/Auth/LoginPropietario";
        var response = await client.PostAsync(path, new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["CorreoElectronico"] = staff ? "admin@test.local" : "owner@test.local", ["Contrasena"] = password,
            ["__RequestVerificationToken"] = Token(await client.GetStringAsync(path))
        }));
        if (response.StatusCode != HttpStatusCode.Redirect) throw new Exception("Falló login sintético.");
        // Check a protected page; login failures must never be timed as successful pages.
        using var check = await client.GetAsync(staff ? "/Consultas/Index" : "/Propietario/Index");
        check.EnsureSuccessStatusCode();
    }
    var day = DateTime.Today.AddDays(2);
    if (day.DayOfWeek == DayOfWeek.Sunday) day = day.AddDays(1);
    foreach (var scenario in new[] { "same_vet", "same_pet", "staggered_overlap", "independent" })
    for (var round = 0; round < (concurrencyOnly ? 1 : 3); round++)
    {
        var start = day.AddDays(7 * (report.Count + 1)).AddHours(10);
        var clients = Enumerable.Range(0, 5).Select(_ => Client()).ToArray();
        try
        {
            await Task.WhenAll(clients.Select(c => Login(c, false)));
            var tokens = await Task.WhenAll(clients.Select(async c => Token(await c.GetStringAsync("/Propietario/Reservar"))));
            var gate = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            var tasks = clients.Select(async (client, i) =>
            {
                var pet = scenario == "same_pet" ? pets[0] : pets[i];
                var vet = scenario is "same_vet" or "staggered_overlap" ? vets[0] : vets[i];
                var time = start.AddMinutes(scenario == "staggered_overlap" ? i * 5 : 0);
                var fields = new Dictionary<string, string> { ["IdMascota"] = pet.IdMascota.ToString(),
                    ["IdEmpleado"] = vet.IdEmpleado.ToString(), ["IdServicio"] = service.IdServicio.ToString(),
                    ["FechaHoraInicio"] = time.ToString("yyyy-MM-ddTHH:mm"), ["Motivo"] = "Contencion sintetica",
                    ["__RequestVerificationToken"] = tokens[i] };
                await gate.Task;
                var watch = Stopwatch.StartNew();
                using var response = await client.PostAsync("/Propietario/Reservar", new FormUrlEncodedContent(fields));
                var body = WebUtility.HtmlDecode(await response.Content.ReadAsStringAsync());
                var saved = response.StatusCode == HttpStatusCode.Redirect && response.Headers.Location?.OriginalString == "/Propietario/Citas";
                var rejected = response.StatusCode == HttpStatusCode.OK &&
                    (body.Contains("ya tiene otra cita") || body.Contains("No se pudo guardar la cita"));
                return new { status = (int)response.StatusCode, saved, rejected, elapsed_ms = watch.Elapsed.TotalMilliseconds };
            }).ToArray();
            gate.SetResult();
            var responses = await Task.WhenAll(tasks);
            var stored = await db.Citas.AsNoTracking().Where(c => c.FechaHoraInicio >= start && c.FechaHoraInicio < start.AddHours(1)).ToListAsync();
            var overlaps = stored.Any(a => stored.Any(b => a.IdCita != b.IdCita &&
                (a.IdEmpleado == b.IdEmpleado || a.IdMascota == b.IdMascota) && a.FechaHoraInicio < b.FechaHoraFin && a.FechaHoraFin > b.FechaHoraInicio));
            var expected = scenario == "independent" ? 5 : 1;
            var passed = stored.Count == expected && responses.Count(r => r.saved) == expected && !overlaps && responses.All(r => r.saved || r.rejected);
            failed |= !passed;
            report.Add(new { scenario, round = round + 1, contenders = 5, expected, stored = stored.Count, overlaps, passed, responses });
            Console.WriteLine($"{scenario} ronda {round + 1}: {stored.Count}/{expected}, passed={passed}");
            Console.WriteLine(JsonSerializer.Serialize(responses));
        }
        finally { foreach (var client in clients) client.Dispose(); }
    }
    await File.WriteAllTextAsync(Path.Combine(output, "concurrency.json"), JsonSerializer.Serialize(new
    {
        timestamp_utc = DateTime.UtcNow, database, sql_version = await SqlVersion(), provider = db.Database.ProviderName,
        isolation = "Serializable", seed = new { owners = 1, pets = 10, employees = 6, services = 1, records = 10, consultations = 100 },
        appointments_after_contention = await db.Citas.CountAsync(), results = report, passed = !failed
    }, new JsonSerializerOptions { WriteIndented = true }));
    // Run sequentially, after contention tests. Python creates a separate authenticated session per worker.
    if (!concurrencyOnly)
    {
    var process = new ProcessStartInfo("python") { UseShellExecute = false, WorkingDirectory = root };
    foreach (var argument in new[] { "performance/http_benchmark.py", "--base-url", url, "--requests", "1000", "--repeats", "3",
        "--output", "performance/authenticated/results.json", "--include-owner" }) process.ArgumentList.Add(argument);
    process.Environment["VET_BENCH_EMAIL"] = "admin@test.local";
    process.Environment["VET_BENCH_PASSWORD"] = password;
    process.Environment["VET_BENCH_OWNER_EMAIL"] = "owner@test.local";
    process.Environment["VET_BENCH_OWNER_PASSWORD"] = password;
    using var benchmark = Process.Start(process)!;
    await benchmark.WaitForExitAsync();
    failed |= benchmark.ExitCode != 0;
    }
}
finally
{
    await app.StopAsync();
    // Only the randomly named database created by this process can be removed.
    if (db.Database.GetDbConnection().Database != database || !database.StartsWith("ProyectoVet_Validation_"))
        throw new InvalidOperationException("Base inesperada; limpieza rechazada.");
    SqlConnection.ClearAllPools();
    await db.Database.EnsureDeletedAsync();
    await File.WriteAllTextAsync(Path.Combine(output, "cleanup.json"), JsonSerializer.Serialize(new
    {
        database, deleted = true, timestamp_utc = DateTime.UtcNow
    }, new JsonSerializerOptions { WriteIndented = true }));
    Console.WriteLine("Base temporal eliminada: " + database);
}
Environment.ExitCode = failed ? 1 : 0;

async Task<string> SqlVersion()
{
    await using var sql = new SqlConnection(connection);
    await sql.OpenAsync();
    await using var cmd = new SqlCommand("SELECT @@VERSION", sql);
    return (string)(await cmd.ExecuteScalarAsync())!;
}
