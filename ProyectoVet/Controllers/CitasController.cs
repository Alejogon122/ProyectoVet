using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using ProyectoVet.Data;
using ProyectoVet.Models;
using ProyectoVet.Services;

namespace ProyectoVet.Controllers
{
    public class CitasController : Controller
    {
        private readonly VeterinariaContext _context;

        public CitasController(VeterinariaContext context)
        {
            _context = context;
        }

        // GET: Citas
        public async Task<IActionResult> Index()
        {
            var citas = ConsultarCitasConRelaciones()
                .OrderByDescending(c => c.FechaHoraInicio);
            return View(await citas.ToListAsync());
        }

        // GET: Citas/Details/5
        public async Task<IActionResult> Details(int? id)
        {
            if (id == null) return NotFound();

            var cita = await ConsultarCitasConRelaciones()
                .FirstOrDefaultAsync(m => m.IdCita == id);
            if (cita == null) return NotFound();

            return View(cita);
        }

        // GET: Citas/Create
        public IActionResult Create()
        {
            CargarCitasDropDowns();

            var fechaSugerida = DateTime.Today.AddDays(1).AddHours(9);
            if (fechaSugerida.DayOfWeek == DayOfWeek.Sunday)
            {
                fechaSugerida = fechaSugerida.AddDays(1);
            }

            var cita = new Cita
            {
                FechaHoraInicio = fechaSugerida,
                FechaHoraFin = fechaSugerida.AddMinutes(30),
                EstadoCita = "Pendiente"
            };

            return View(cita);
        }

        // POST: Citas/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create([Bind("IdServicio,IdMascota,IdEmpleado,FechaHoraInicio,FechaHoraFin,EstadoCita,Motivo,Observaciones,FechaCreacion,CreadaPorEmpleadoId")] Cita cita)
        {
            await using var transaction = await ProyectoVet.Services.CitaWriteScope.BeginAsync(_context);
            await ProyectoVet.Services.CitaRules.ValidateAsync(_context, cita, ModelState);

            if (ModelState.IsValid)
            {
                _context.Add(cita);
                await _context.SaveChangesAsync();
                if (transaction != null) await transaction.CommitAsync();
                TempData["SuccessMessage"] = "¡La cita ha sido programada exitosamente!";
                return RedirectToAction(nameof(Index));
            }

            CargarCitasDropDowns(cita.IdMascota, cita.IdEmpleado, cita.CreadaPorEmpleadoId, cita.IdServicio);
            return View(cita);
        }

        // GET: Citas/Edit/5
        public async Task<IActionResult> Edit(int? id)
        {
            if (id == null) return NotFound();

            var cita = await _context.Citas.FindAsync(id);
            if (cita == null) return NotFound();
            CargarCitasDropDowns(cita.IdMascota, cita.IdEmpleado, cita.CreadaPorEmpleadoId, cita.IdServicio, cita.EstadoCita);
            return View(cita);
        }

        // POST: Citas/Edit/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, [Bind("IdCita,IdServicio,IdMascota,IdEmpleado,FechaHoraInicio,FechaHoraFin,EstadoCita,Motivo,Observaciones,FechaCreacion,CreadaPorEmpleadoId")] Cita cita)
        {
            if (id != cita.IdCita) return NotFound();

            await using var transaction = await ProyectoVet.Services.CitaWriteScope.BeginAsync(_context);
            var previous = await _context.Citas.AsNoTracking().SingleOrDefaultAsync(c => c.IdCita == id);
            if (previous == null) return NotFound();
            await ProyectoVet.Services.CitaRules.ValidateAsync(_context, cita, ModelState);

            if (ModelState.IsValid)
            {
                try
                {
                    _context.Update(cita);
                    await _context.SaveChangesAsync();
                    if (transaction != null) await transaction.CommitAsync();
                    TempData["SuccessMessage"] = "¡La cita ha sido actualizada exitosamente!";
                }
                catch (DbUpdateConcurrencyException)
                {
                    if (!CitaExists(cita.IdCita)) return NotFound();
                    throw;
                }
                return RedirectToAction(nameof(Index));
            }

            CargarCitasDropDowns(cita.IdMascota, cita.IdEmpleado, cita.CreadaPorEmpleadoId, cita.IdServicio, previous.EstadoCita);
            return View(cita);
        }

        private IQueryable<Cita> ConsultarCitasConRelaciones()
        {
            return _context.Citas
                .Include(c => c.IdMascotaNavigation!)
                    .ThenInclude(m => m.IdDuenoNavigation)
                .Include(c => c.IdEmpleadoNavigation)
                .Include(c => c.CreadaPorEmpleado).Include(c => c.IdServicioNavigation);
        }

        private void CargarCitasDropDowns(object? mascotaId = null, object? veterinarioId = null, object? creadorId = null, int? servicioId = null, string? estadoActual = null)
        {
            ViewBag.EstadosCita = CitaStates.AllowedStates(estadoActual)
                .Select(state => new SelectListItem(state == CitaStates.NoAsistio ? "No asistió" : state, state))
                .ToList();
            var mascotas = _context.Mascotas
                .Include(m => m.IdDuenoNavigation)
                .Where(m => m.Activa)
                .OrderBy(m => m.NombreMascota)
                .Select(m => new
                {
                    m.IdMascota,
                    Descripcion = m.NombreMascota + " - " + m.ClaseAnimal + " (Propietario: " + (m.IdDuenoNavigation != null ? m.IdDuenoNavigation.Nombre + " " + m.IdDuenoNavigation.Apellidos : "Sin propietario") + ")"
                })
                .ToList();

            var empleados = _context.Empleados
                .Where(e => e.Activo)
                .OrderBy(e => e.Nombre)
                .Select(e => new
                {
                    e.IdEmpleado,
                    NombreCompleto = e.Nombre + " " + e.Apellidos,
                    Rol = e.IdRolNavigation.NombreRol
                })
                .ToList();

            var veterinarios = empleados
                .Where(e => e.Rol == "Veterinario")
                .Select(e => new
                {
                    e.IdEmpleado,
                    NombreCompleto = "Dr(a). " + e.NombreCompleto
                })
                .ToList();

            ViewBag.IdMascota = new SelectList(mascotas, "IdMascota", "Descripcion", mascotaId);
            ViewBag.IdEmpleado = new SelectList(veterinarios, "IdEmpleado", "NombreCompleto", veterinarioId);
            ViewBag.CreadaPorEmpleadoId = new SelectList(empleados, "IdEmpleado", "NombreCompleto", creadorId);

            ViewBag.Servicios = _context.Servicios.AsNoTracking()
                .Where(s => s.Activo || s.IdServicio == servicioId)
                .OrderBy(s => s.NombreServicio).ToList();
            ViewBag.NoHayMascotasActivas = mascotas.Count == 0;
            ViewBag.NoHayVeterinariosActivos = veterinarios.Count == 0;
        }

        // GET: Citas/Delete/5
        public async Task<IActionResult> Delete(int? id)
        {
            if (id == null) return NotFound();

            var cita = await _context.Citas
                .Include(c => c.IdMascotaNavigation)
                .Include(c => c.IdEmpleadoNavigation)
                .Include(c => c.CreadaPorEmpleado)
                .FirstOrDefaultAsync(m => m.IdCita == id);
            if (cita == null) return NotFound();

            return View(cita);
        }

        // POST: Citas/Delete/5
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var cita = await _context.Citas.FindAsync(id);
            if (cita != null)
            {
                _context.Citas.Remove(cita);
                await _context.SaveChangesAsync();
            }
            return RedirectToAction(nameof(Index));
        }

        private bool CitaExists(int id)
        {
            return _context.Citas.Any(e => e.IdCita == id);
        }
    }
}
