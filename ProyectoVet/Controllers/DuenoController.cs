using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ProyectoVet.Data;
using ProyectoVet.Models;
using ProyectoVet.Security;

namespace ProyectoVet.Controllers
{
    public class DuenoController : Controller
    {
        private readonly VeterinariaContext _context;

        public DuenoController(VeterinariaContext context)
        {
            _context = context;
        }

        // GET: Dueno
        public async Task<IActionResult> Index()
        {
            return View(await _context.Duenos.ToListAsync());
        }

        // GET: Dueno/Details/5
        public async Task<IActionResult> Details(int? id)
        {
            if (id == null) return NotFound();

            var dueno = await _context.Duenos.FirstOrDefaultAsync(m => m.IdDueno == id);
            if (dueno == null) return NotFound();

            return View(dueno);
        }

        // GET: Dueno/Create
        public IActionResult Create()
        {
            return View();
        }

        // POST: Dueno/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create([Bind("Nombre,Apellidos,NumeroCedula,Telefono,TelefonoOpcional,CorreoElectronico,Contrasena,Activo")] Dueno dueno)
        {
            await ValidateAccountAsync(dueno);
            if (string.IsNullOrWhiteSpace(dueno.Contrasena) || dueno.Contrasena.Length < 8 || dueno.Contrasena.Length > 100)
                ModelState.AddModelError(nameof(dueno.Contrasena), "La contraseña debe tener entre 8 y 100 caracteres.");
            if (ModelState.IsValid)
            {
                dueno.Contrasena = OwnerPasswords.Hash(dueno, dueno.Contrasena);
                dueno.FechaRegistro = DateTime.Now;
                _context.Add(dueno);
                await _context.SaveChangesAsync();
                TempData["SuccessMessage"] = $"¡El propietario '{dueno.Nombre} {dueno.Apellidos}' ha sido registrado exitosamente!";
                return RedirectToAction(nameof(Index));
            }
            return View(dueno);
        }

        // GET: Dueno/Edit/5
        public async Task<IActionResult> Edit(int? id)
        {
            if (id == null) return NotFound();

            var dueno = await _context.Duenos.AsNoTracking().SingleOrDefaultAsync(d => d.IdDueno == id);
            if (dueno == null) return NotFound();
            dueno.Contrasena = "";
            return View(dueno);
        }

        // POST: Dueno/Edit/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, [Bind("IdDueno,Nombre,Apellidos,NumeroCedula,Telefono,TelefonoOpcional,CorreoElectronico,Contrasena,Activo")] Dueno dueno)
        {
            if (id != dueno.IdDueno) return NotFound();

            var existing = await _context.Duenos.FindAsync(id);
            if (existing == null) return NotFound();
            await ValidateAccountAsync(dueno);
            if (string.IsNullOrWhiteSpace(dueno.Contrasena)) ModelState.Remove(nameof(dueno.Contrasena));
            else if (dueno.Contrasena.Length < 8 || dueno.Contrasena.Length > 100)
                ModelState.AddModelError(nameof(dueno.Contrasena), "La contraseña debe tener entre 8 y 100 caracteres.");
            if (ModelState.IsValid)
            {
                try
                {
                    existing.Nombre = dueno.Nombre;
                    existing.Apellidos = dueno.Apellidos;
                    existing.NumeroCedula = dueno.NumeroCedula;
                    existing.Telefono = dueno.Telefono;
                    existing.TelefonoOpcional = dueno.TelefonoOpcional;
                    existing.CorreoElectronico = dueno.CorreoElectronico;
                    existing.Activo = dueno.Activo;
                    if (!string.IsNullOrWhiteSpace(dueno.Contrasena))
                        existing.Contrasena = OwnerPasswords.Hash(existing, dueno.Contrasena);
                    await _context.SaveChangesAsync();
                    TempData["SuccessMessage"] = $"¡Los datos del propietario '{dueno.Nombre} {dueno.Apellidos}' han sido actualizados exitosamente!";
                }
                catch (DbUpdateConcurrencyException)
                {
                    if (!DuenoExists(dueno.IdDueno)) return NotFound();
                    throw;
                }
                return RedirectToAction(nameof(Index));
            }
            return View(dueno);
        }

        // GET: Dueno/Delete/5
        public async Task<IActionResult> Delete(int? id)
        {
            if (id == null) return NotFound();

            var dueno = await _context.Duenos.FirstOrDefaultAsync(m => m.IdDueno == id);
            if (dueno == null) return NotFound();

            return View(dueno);
        }

        // POST: Dueno/Delete/5
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var dueno = await _context.Duenos.FindAsync(id);
            if (dueno != null)
            {
                _context.Duenos.Remove(dueno);
                await _context.SaveChangesAsync();
            }
            return RedirectToAction(nameof(Index));
        }

        private bool DuenoExists(int id)
        {
            return _context.Duenos.Any(e => e.IdDueno == id);
        }

        private async Task ValidateAccountAsync(Dueno dueno)
        {
            dueno.CorreoElectronico = dueno.CorreoElectronico?.Trim().ToLowerInvariant() ?? "";
            dueno.NumeroCedula = dueno.NumeroCedula?.Trim() ?? "";
            if (await _context.Duenos.AnyAsync(d => d.IdDueno != dueno.IdDueno &&
                (d.CorreoElectronico.ToLower() == dueno.CorreoElectronico || d.NumeroCedula == dueno.NumeroCedula)))
                ModelState.AddModelError(string.Empty, "Ya existe un propietario con ese correo o cédula.");
        }
    }
}
