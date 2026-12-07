using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using ProyectoVet.Controllers;
using ProyectoVet.Data;
using ProyectoVet.Models;
using ProyectoVet.Tests.Support;
using Xunit;

namespace ProyectoVet.Tests;

[Trait("Category", "Unit")]
public class CitaStateTests
{
    private static DbContextOptions<VeterinariaContext> Options() =>
        new DbContextOptionsBuilder<VeterinariaContext>().UseInMemoryDatabase(Guid.NewGuid().ToString()).Options;

    private static Cita Appointment(string state, int id = 1) => new()
    {
        IdCita = id, IdMascota = 1, IdEmpleado = 1, EstadoCita = state,
        FechaHoraInicio = new DateTime(2026, 12, 14, 10, 0, 0),
        FechaHoraFin = new DateTime(2026, 12, 14, 10, 30, 0),
        Motivo = "Control", FechaCreacion = new DateTime(2026, 12, 7)
    };

    [Theory]
    [InlineData("Pendiente", "Pendiente", true)]
    [InlineData("Pendiente", "Confirmada", true)]
    [InlineData("Pendiente", "Completada", false)]
    [InlineData("Pendiente", "Cancelada", true)]
    [InlineData("Pendiente", "No asistio", false)]
    [InlineData("Confirmada", "Pendiente", false)]
    [InlineData("Confirmada", "Confirmada", true)]
    [InlineData("Confirmada", "Completada", true)]
    [InlineData("Confirmada", "Cancelada", true)]
    [InlineData("Confirmada", "No asistio", true)]
    [InlineData("Completada", "Pendiente", false)]
    [InlineData("Completada", "Confirmada", false)]
    [InlineData("Completada", "Completada", true)]
    [InlineData("Completada", "Cancelada", false)]
    [InlineData("Completada", "No asistio", false)]
    [InlineData("Cancelada", "Pendiente", false)]
    [InlineData("Cancelada", "Confirmada", false)]
    [InlineData("Cancelada", "Completada", false)]
    [InlineData("Cancelada", "Cancelada", true)]
    [InlineData("Cancelada", "No asistio", false)]
    [InlineData("No asistio", "Pendiente", false)]
    [InlineData("No asistio", "Confirmada", false)]
    [InlineData("No asistio", "Completada", false)]
    [InlineData("No asistio", "Cancelada", false)]
    [InlineData("No asistio", "No asistio", true)]
    [InlineData("Confirmada", "EstadoInventado", false)]
    [InlineData("En Atención", "Completada", true)]
    [InlineData("No asistió", "Pendiente", false)]
    [InlineData("Confirmada", "No asistió", true)]
    public async Task Edit_ValidaTransicionContraEstadoPersistido(string previous, string next, bool allowed)
    {
        var options = Options();
        await using var db = new VeterinariaContext(options);
        db.Citas.Add(Appointment(previous));
        await db.SaveChangesAsync();
        db.ChangeTracker.Clear();
        using var scope = new ControllerTestScope<CitasController>(new CitasController(db));
        var submitted = Appointment(next);
        submitted.Observaciones = "Corrección de datos";

        var result = await scope.Controller.Edit(1, submitted);

        await using var verify = new VeterinariaContext(options);
        var saved = await verify.Citas.SingleAsync();
        if (allowed)
        {
            Assert.IsType<RedirectToActionResult>(result);
            Assert.Equal(next == "No asistió" ? "No asistio" : next, saved.EstadoCita);
            Assert.Equal("Corrección de datos", saved.Observaciones);
        }
        else
        {
            Assert.IsType<ViewResult>(result);
            Assert.NotEmpty(scope.Controller.ModelState[nameof(Cita.EstadoCita)]!.Errors);
            Assert.Equal(previous, saved.EstadoCita);
            Assert.Null(saved.Observaciones);
        }
    }

    [Theory]
    [InlineData("Pendiente", true)]
    [InlineData("Confirmada", true)]
    [InlineData("Completada", false)]
    [InlineData("Cancelada", false)]
    [InlineData("No asistio", false)]
    [InlineData("Desconocido", false)]
    public async Task Create_SoloAceptaEstadosIniciales(string state, bool allowed)
    {
        var options = Options();
        await using var db = new VeterinariaContext(options);
        using var scope = new ControllerTestScope<CitasController>(new CitasController(db));

        var result = await scope.Controller.Create(Appointment(state, 0));

        await using var verify = new VeterinariaContext(options);
        Assert.Equal(allowed ? 1 : 0, await verify.Citas.CountAsync());
        if (allowed) Assert.IsType<RedirectToActionResult>(result);
        else
        {
            Assert.IsType<ViewResult>(result);
            Assert.NotEmpty(scope.Controller.ModelState[nameof(Cita.EstadoCita)]!.Errors);
        }
    }

    [Fact]
    public async Task Edit_CitaInexistente_Devuelve404SinInsertar()
    {
        await using var db = new VeterinariaContext(Options());
        using var scope = new ControllerTestScope<CitasController>(new CitasController(db));
        Assert.IsType<NotFoundResult>(await scope.Controller.Edit(1, Appointment("Confirmada")));
        Assert.Empty(await db.Citas.ToListAsync());
    }

    [Fact]
    public async Task Validacion_LeeEstadoPersistidoAunqueEntidadRastreadaYaCambio()
    {
        await using var db = new VeterinariaContext(Options());
        var appointment = Appointment("Completada");
        db.Citas.Add(appointment);
        await db.SaveChangesAsync();
        appointment.EstadoCita = "Pendiente";
        var modelState = new Microsoft.AspNetCore.Mvc.ModelBinding.ModelStateDictionary();

        await ProyectoVet.Services.CitaRules.ValidateAsync(db, appointment, modelState);

        Assert.NotEmpty(modelState[nameof(Cita.EstadoCita)]!.Errors);
    }

    [Theory]
    [InlineData("Pendiente", "Pendiente,Confirmada,Cancelada")]
    [InlineData("Confirmada", "Confirmada,Completada,Cancelada,No asistio")]
    [InlineData("Completada", "Completada")]
    [InlineData("Cancelada", "Cancelada")]
    [InlineData("No asistio", "No asistio")]
    public async Task Edit_FormularioOfreceSoloTransicionesPermitidas(string state, string expected)
    {
        await using var db = new VeterinariaContext(Options());
        db.Citas.Add(Appointment(state));
        await db.SaveChangesAsync();
        using var scope = new ControllerTestScope<CitasController>(new CitasController(db));

        Assert.IsType<ViewResult>(await scope.Controller.Edit(1));

        var items = Assert.IsAssignableFrom<IEnumerable<SelectListItem>>(scope.Controller.ViewData["EstadosCita"]);
        Assert.Equal(expected.Split(','), items.Select(item => item.Value));
    }
}
