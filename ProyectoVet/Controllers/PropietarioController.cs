using System.Security.Claims;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using ProyectoVet.Data;
using ProyectoVet.Models;
using ProyectoVet.Models.ViewModels;
using ProyectoVet.Security;
using ProyectoVet.Services;

namespace ProyectoVet.Controllers;

public class PropietarioController(VeterinariaContext db) : Controller
{
    private int OwnerId => int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var id) ? id : 0;
    private IQueryable<Mascota> OwnPets() => db.Mascotas.Where(m => m.IdDueno == OwnerId);
    private IQueryable<Cita> OwnAppointments() => db.Citas.Where(c => c.IdMascotaNavigation != null && c.IdMascotaNavigation.IdDueno == OwnerId);
    private IQueryable<Empleado> ActiveVets() => db.Empleados.Where(e => e.Activo && e.IdRolNavigation.NombreRol == RoleAccess.Veterinario);
    private IQueryable<Cita> AppointmentDetails() => OwnAppointments().Include(c => c.IdMascotaNavigation)
        .Include(c => c.IdEmpleadoNavigation).Include(c => c.IdServicioNavigation);

    public async Task<IActionResult> Index()
    {
        ViewBag.TotalMascotas = await OwnPets().CountAsync();
        return View(await AppointmentDetails().AsNoTracking()
            .Where(c => c.FechaHoraInicio > DateTime.Now && (c.EstadoCita == "Pendiente" || c.EstadoCita == "Confirmada"))
            .OrderBy(c => c.FechaHoraInicio).Take(5).ToListAsync());
    }

    public async Task<IActionResult> Mascotas() => View(await OwnPets().AsNoTracking().OrderBy(m => m.NombreMascota).ToListAsync());

    public async Task<IActionResult> Servicios() => View(await db.Servicios.AsNoTracking().Where(s => s.Activo)
        .OrderBy(s => s.NombreServicio).ToListAsync());

    public async Task<IActionResult> Veterinarios()
    {
        ViewBag.Especialidades = await db.Especialidades.AsNoTracking().OrderBy(e => e.NombreEspecialidad).ToListAsync();
        return View(await ActiveVets().AsNoTracking().OrderBy(e => e.Nombre)
        .Select(e => new VeterinarioPropietarioViewModel
        {
            IdEmpleado = e.IdEmpleado, Nombre = e.Nombre + " " + e.Apellidos,
            Especialidad = e.EmpleadosEspecialidade == null ? null : e.EmpleadosEspecialidade.IdEspecialidadNavigation.NombreEspecialidad,
            Descripcion = e.EmpleadosEspecialidade == null ? null : e.EmpleadosEspecialidade.IdEspecialidadNavigation.Descripcion
        }).ToListAsync());
    }

    public async Task<IActionResult> Citas() => View(await AppointmentDetails().AsNoTracking().OrderByDescending(c => c.FechaHoraInicio).ToListAsync());

    public async Task<IActionResult> DetalleCita(int id)
    {
        var cita = await AppointmentDetails().AsNoTracking().SingleOrDefaultAsync(c => c.IdCita == id);
        return cita == null ? NotFound() : View(cita);
    }

    public async Task<IActionResult> Disponibilidad(DisponibilidadPropietarioViewModel model)
    {
        model.Fecha = model.Fecha == default ? DateTime.Today.AddDays(1) : model.Fecha.Date;
        var options = new CitaPropietarioViewModel();
        await LoadOptionsAsync(options);
        model.Mascotas = options.Mascotas;
        model.Veterinarios = options.Veterinarios;
        model.Servicios = options.Servicios;
        if (model.IdServicio == 0 && !Request.Query.ContainsKey(nameof(model.IdServicio)) && model.Servicios.Count > 0)
        {
            model.IdServicio = model.Servicios[0].IdServicio;
            ModelState.Remove(nameof(model.IdServicio));
        }
        var service = model.Servicios.SingleOrDefault(s => s.IdServicio == model.IdServicio);
        model.Duracion = service?.DuracionMinutos ?? 0;
        if (service == null || model.Duracion is < 5 or > 480)
            ModelState.AddModelError(nameof(model.IdServicio), "Selecciona un servicio activo.");
        if (model.IdEmpleado == 0 && model.Veterinarios.Count > 0) model.IdEmpleado = int.Parse(model.Veterinarios[0].Value);
        if (model.IdMascota == 0 && model.Mascotas.Count > 0) model.IdMascota = int.Parse(model.Mascotas[0].Value);
        // Nunca admitir horarios enviados por query string como resultados calculados.
        model.Horarios = [];
        if (!await OwnPets().AnyAsync(m => m.IdMascota == model.IdMascota && m.Activa))
            ModelState.AddModelError(nameof(model.IdMascota), "Selecciona una de tus mascotas activas. Si no tienes mascotas registradas, contacta a recepción.");
        if (!await ActiveVets().AnyAsync(e => e.IdEmpleado == model.IdEmpleado))
            ModelState.AddModelError(nameof(model.IdEmpleado), "Selecciona un veterinario disponible.");
        if (model.Fecha < DateTime.Today || model.Fecha > DateTime.Today.AddYears(1))
            ModelState.AddModelError(nameof(model.Fecha), "Busca una fecha entre hoy y el próximo año.");
        if (model.Fecha.DayOfWeek == DayOfWeek.Sunday)
            ModelState.AddModelError(nameof(model.Fecha), "La clínica atiende de lunes a sábado.");
        if (ModelState.IsValid)
        {
            var start = model.Fecha.AddHours(8);
            var end = model.Fecha.AddHours(19);
            var occupied = await db.Citas.AsNoTracking().Where(c => c.EstadoCita != "Cancelada"
                && (c.IdEmpleado == model.IdEmpleado || c.IdMascota == model.IdMascota)
                && c.FechaHoraInicio < end && c.FechaHoraFin > start)
                .Select(c => new { c.FechaHoraInicio, c.FechaHoraFin }).ToListAsync();
            for (var slot = start; slot.AddMinutes(model.Duracion) <= end; slot = slot.AddMinutes(15))
                if (slot > DateTime.Now && !occupied.Any(c => slot < c.FechaHoraFin && slot.AddMinutes(model.Duracion) > c.FechaHoraInicio))
                    model.Horarios.Add(slot);
        }
        return View(model);
    }

    [HttpGet]
    public async Task<IActionResult> Reservar(int? idMascota, int? idEmpleado, DateTime? inicio, int? idServicio)
    {
        var suggested = DateTime.Today.AddDays(1);
        if (suggested.DayOfWeek == DayOfWeek.Sunday) suggested = suggested.AddDays(1);
        var start = inicio ?? suggested.AddHours(9);
        if (start > DateTime.MaxValue.AddMinutes(-480)) return BadRequest();
        var model = new CitaPropietarioViewModel
        {
            IdMascota = idMascota ?? 0, IdEmpleado = idEmpleado ?? 0, IdServicio = idServicio ?? 0,
            FechaHoraInicio = start, FechaHoraFin = start.AddMinutes(30)
        };
        await LoadOptionsAsync(model);
        if (idServicio.HasValue)
        {
            var service = model.Servicios.SingleOrDefault(s => s.IdServicio == idServicio);
            if (service == null) return NotFound();
            model.FechaHoraFin = start.AddMinutes(service.DuracionMinutos);
        }
        return View("FormularioCita", model);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public Task<IActionResult> Reservar(CitaPropietarioViewModel model) => SaveAppointmentAsync(model, null);

    [HttpGet]
    public async Task<IActionResult> EditarCita(int id)
    {
        var cita = await OwnAppointments().AsNoTracking().SingleOrDefaultAsync(c => c.IdCita == id);
        if (cita == null) return NotFound();
        if (!CanChange(cita)) return AppointmentClosed();
        var model = new CitaPropietarioViewModel
        {
            IdMascota = cita.IdMascota, IdEmpleado = cita.IdEmpleado, IdServicio = cita.IdServicio ?? 0, FechaHoraInicio = cita.FechaHoraInicio,
            FechaHoraFin = cita.FechaHoraFin, Motivo = cita.Motivo ?? "", Observaciones = cita.Observaciones
        };
        ViewBag.CitaId = id;
        await LoadOptionsAsync(model);
        return View("FormularioCita", model);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public Task<IActionResult> EditarCita(int id, CitaPropietarioViewModel model) => SaveAppointmentAsync(model, id);

    [HttpGet]
    public async Task<IActionResult> CancelarCita(int id)
    {
        var cita = await AppointmentDetails().AsNoTracking().SingleOrDefaultAsync(c => c.IdCita == id);
        if (cita == null) return NotFound();
        return CanChange(cita) ? View(cita) : AppointmentClosed();
    }

    [HttpPost, ActionName("CancelarCita"), ValidateAntiForgeryToken]
    public async Task<IActionResult> ConfirmarCancelacion(int id)
    {
        try
        {
            await using var transaction = await CitaWriteScope.BeginAsync(db);
            var cita = await OwnAppointments().SingleOrDefaultAsync(c => c.IdCita == id);
            if (cita == null) return NotFound();
            if (!CanChange(cita)) return AppointmentClosed();
            cita.EstadoCita = "Cancelada";
            await db.SaveChangesAsync();
            if (transaction != null) await transaction.CommitAsync();
            TempData["SuccessMessage"] = "Cita cancelada. El horario vuelve a estar disponible.";
        }
        catch (Exception ex) when (ex is DbUpdateException or SqlException)
        {
            TempData["ErrorMessage"] = "No se pudo cancelar la cita. Actualiza la página e inténtalo nuevamente.";
        }
        return RedirectToAction(nameof(Citas));
    }

    private async Task<IActionResult> SaveAppointmentAsync(CitaPropietarioViewModel model, int? id)
    {
        try
        {
            await using var transaction = await CitaWriteScope.BeginAsync(db);
            Cita cita;
            if (id.HasValue)
            {
                var existing = await OwnAppointments().SingleOrDefaultAsync(c => c.IdCita == id.Value);
                if (existing == null) return NotFound();
                if (!CanChange(existing)) return AppointmentClosed();
                cita = existing;
            }
            else cita = new Cita { EstadoCita = "Pendiente", FechaCreacion = DateTime.Now };

            if (!await OwnPets().AnyAsync(m => m.IdMascota == model.IdMascota && m.Activa))
                ModelState.AddModelError(nameof(model.IdMascota), "Selecciona una de tus mascotas activas.");
            if (!await ActiveVets().AnyAsync(e => e.IdEmpleado == model.IdEmpleado))
                ModelState.AddModelError(nameof(model.IdEmpleado), "Selecciona un veterinario activo.");
            if (model.FechaHoraInicio <= DateTime.Now)
                ModelState.AddModelError(nameof(model.FechaHoraInicio), "La cita debe programarse para una fecha y hora futuras.");
            cita.IdMascota = model.IdMascota;
            cita.IdEmpleado = model.IdEmpleado;
            cita.IdServicio = model.IdServicio > 0 ? model.IdServicio : null;
            cita.FechaHoraInicio = model.FechaHoraInicio;
            cita.FechaHoraFin = model.FechaHoraInicio; // El servidor calcula el fin a partir del servicio.
            cita.Motivo = model.Motivo;
            cita.Observaciones = model.Observaciones;
            ModelState.Remove(nameof(model.FechaHoraFin));
            await CitaRules.ValidateAsync(db, cita, ModelState, requireService: true);
            model.FechaHoraFin = cita.FechaHoraFin;
            if (ModelState.IsValid)
            {
                if (!id.HasValue) db.Citas.Add(cita);
                await db.SaveChangesAsync();
                if (transaction != null) await transaction.CommitAsync();
                TempData["SuccessMessage"] = id.HasValue ? "Tu cita fue actualizada." : "Tu cita fue reservada.";
                return RedirectToAction(nameof(Citas));
            }
        }
        catch (Exception ex) when (ex is DbUpdateException or SqlException)
        {
            ModelState.AddModelError(string.Empty, "No se pudo guardar la cita. El horario pudo cambiar; consulta la disponibilidad e inténtalo nuevamente.");
        }
        db.ChangeTracker.Clear();
        ViewBag.CitaId = id;
        await LoadOptionsAsync(model);
        return View("FormularioCita", model);
    }

    private async Task LoadOptionsAsync(CitaPropietarioViewModel model)
    {
        model.Mascotas = await OwnPets().AsNoTracking().Where(m => m.Activa).OrderBy(m => m.NombreMascota)
            .Select(m => new SelectListItem(m.NombreMascota + " (" + m.ClaseAnimal + ")", m.IdMascota.ToString())).ToListAsync();
        model.Veterinarios = await ActiveVets().AsNoTracking().OrderBy(e => e.Nombre)
            .Select(e => new SelectListItem(e.Nombre + " " + e.Apellidos, e.IdEmpleado.ToString())).ToListAsync();
        model.Servicios = await db.Servicios.AsNoTracking().Where(s => s.Activo).OrderBy(s => s.NombreServicio).ToListAsync();
    }

    public static bool CanChange(Cita cita) => cita.FechaHoraInicio > DateTime.Now
        && cita.EstadoCita != CitaStates.Cancelada
        && CitaStates.CanTransition(cita.EstadoCita, CitaStates.Cancelada);

    private IActionResult AppointmentClosed()
    {
        TempData["ErrorMessage"] = "Solo puedes modificar o cancelar citas futuras pendientes o confirmadas. Para otros cambios, contacta a recepción.";
        return RedirectToAction(nameof(Citas));
    }
}
