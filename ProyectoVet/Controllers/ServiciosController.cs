using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ProyectoVet.Data;
using ProyectoVet.Models;

namespace ProyectoVet.Controllers;

public class ServiciosController(VeterinariaContext db) : Controller
{
    public async Task<IActionResult> Index() => View(await db.Servicios.AsNoTracking()
        .OrderByDescending(s => s.Activo).ThenBy(s => s.NombreServicio).ToListAsync());

    [HttpGet]
    public IActionResult Create() => View("Formulario", new Servicio());

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Create([Bind("NombreServicio,Descripcion,DuracionMinutos,Activo")] Servicio model)
    {
        await ValidateAsync(model);
        if (ModelState.IsValid)
        {
            db.Servicios.Add(model);
            try
            {
                await db.SaveChangesAsync();
                TempData["SuccessMessage"] = "Servicio registrado.";
                return RedirectToAction(nameof(Index));
            }
            catch (DbUpdateException)
            {
                ModelState.AddModelError(string.Empty, "No se pudo guardar. Revisa si otro usuario registró el mismo nombre.");
            }
        }
        return View("Formulario", model);
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var model = await db.Servicios.AsNoTracking().SingleOrDefaultAsync(s => s.IdServicio == id);
        return model == null ? NotFound() : View("Formulario", model);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, [Bind("IdServicio,NombreServicio,Descripcion,DuracionMinutos,Activo")] Servicio model)
    {
        if (id != model.IdServicio) return NotFound();
        var existing = await db.Servicios.FindAsync(id);
        if (existing == null) return NotFound();
        await ValidateAsync(model);
        if (ModelState.IsValid)
        {
            existing.NombreServicio = model.NombreServicio;
            existing.Descripcion = model.Descripcion;
            existing.DuracionMinutos = model.DuracionMinutos;
            existing.Activo = model.Activo;
            try
            {
                await db.SaveChangesAsync();
                TempData["SuccessMessage"] = "Servicio actualizado. Las citas existentes conservan su horario.";
                return RedirectToAction(nameof(Index));
            }
            catch (DbUpdateConcurrencyException) { return NotFound(); }
            catch (DbUpdateException)
            {
                ModelState.AddModelError(string.Empty, "No se pudo guardar. Revisa si otro usuario registró el mismo nombre.");
            }
        }
        return View("Formulario", model);
    }

    private async Task ValidateAsync(Servicio model)
    {
        model.NombreServicio = model.NombreServicio?.Trim() ?? "";
        model.Descripcion = model.Descripcion?.Trim() ?? "";
        if (await db.Servicios.AnyAsync(s => s.IdServicio != model.IdServicio && s.NombreServicio.ToLower() == model.NombreServicio.ToLower()))
            ModelState.AddModelError(nameof(model.NombreServicio), "Ya existe un servicio con ese nombre, incluso si está inactivo. Puedes editarlo o reactivarlo.");
    }
}
