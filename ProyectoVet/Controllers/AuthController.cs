using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ProyectoVet.Data;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using ProyectoVet.Security;
using ProyectoVet.Models;
using ProyectoVet.Models.ViewModels;

namespace ProyectoVet.Controllers
{
    public class AuthController : Controller
    {
        private readonly VeterinariaContext _context;

        public AuthController(VeterinariaContext context)
        {
            _context = context;
        }

        [HttpGet]
        [AllowAnonymous]
        public IActionResult Login()
        {
            if (User.Identity?.IsAuthenticated == true)
            {
                return RedirectToAction("Index", "Home");
            }

            return View();
        }

        [AllowAnonymous]
        [HttpGet]
        public IActionResult LoginPropietario()
        {
            if (User.Identity?.IsAuthenticated == true) return RedirectToAction("Index", "Home");
            return View(new LoginPropietarioViewModel());
        }

        [AllowAnonymous]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> LoginPropietario(LoginPropietarioViewModel model)
        {
            if (!ModelState.IsValid) return View(model);
            var correo = model.CorreoElectronico.Trim().ToLowerInvariant();
            var owner = await _context.Duenos.SingleOrDefaultAsync(d => d.CorreoElectronico.ToLower() == correo && d.Activo);
            if (owner == null || !OwnerPasswords.Verify(owner, model.Contrasena))
            {
                ModelState.AddModelError(string.Empty, "Credenciales inválidas o el usuario está inactivo.");
                return View(model);
            }
            // Actualiza cuentas antiguas sin modificar ni vincular otros propietarios.
            if (!owner.Contrasena.StartsWith("AQAAAA", StringComparison.Ordinal))
            {
                owner.Contrasena = OwnerPasswords.Hash(owner, model.Contrasena);
                await _context.SaveChangesAsync();
            }
            HttpContext.Session.Clear();
            await HttpContext.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme,
                EmployeeCookieEvents.CreateOwnerPrincipal(owner.IdDueno, owner.Nombre + " " + owner.Apellidos));
            return RedirectToAction("Index", "Propietario");
        }

        [AllowAnonymous]
        [HttpGet]
        public IActionResult Registro()
        {
            if (User.Identity?.IsAuthenticated == true) return RedirectToAction("Index", "Home");
            return View(new RegistroPropietarioViewModel());
        }

        [AllowAnonymous]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Registro(RegistroPropietarioViewModel model)
        {
            if (!ModelState.IsValid) return View(model);
            var correo = model.CorreoElectronico.Trim().ToLowerInvariant();
            var cedula = model.NumeroCedula.Trim();
            if (await _context.Duenos.AnyAsync(d => d.CorreoElectronico.ToLower() == correo || d.NumeroCedula == cedula))
            {
                ModelState.AddModelError(string.Empty, "Ya existe un propietario con ese correo o cédula. Inicia sesión o contacta a recepción para recuperar el acceso.");
                return View(model);
            }
            var owner = new Dueno
            {
                Nombre = model.Nombre.Trim(), Apellidos = model.Apellidos.Trim(), NumeroCedula = cedula,
                Telefono = model.Telefono.Trim(), CorreoElectronico = correo,
                Activo = true, FechaRegistro = DateTime.Now
            };
            owner.Contrasena = OwnerPasswords.Hash(owner, model.Contrasena);
            _context.Duenos.Add(owner);
            try { await _context.SaveChangesAsync(); }
            catch (DbUpdateException)
            {
                ModelState.AddModelError(string.Empty, "No se pudo crear la cuenta. Comprueba que el correo y la cédula no estén registrados.");
                return View(model);
            }
            TempData["InfoMessage"] = "Cuenta creada. Ya puedes iniciar sesión como propietario.";
            return RedirectToAction(nameof(LoginPropietario));
        }

        [HttpPost]
        [AllowAnonymous]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Login(string correoElectronico, string contrasena)
        {
            if (string.IsNullOrWhiteSpace(correoElectronico) || string.IsNullOrWhiteSpace(contrasena))
            {
                ModelState.AddModelError(string.Empty, "Escribe correo y contraseña.");
                return View();
            }

            var empleado = await _context.Empleados
                .Include(e => e.IdRolNavigation)
                .FirstOrDefaultAsync(e => e.CorreoElectronico == correoElectronico
                    && e.Contrasena == contrasena
                    && e.Activo);

            if (empleado == null || !RoleAccess.Roles.Contains(empleado.IdRolNavigation?.NombreRol))
            {
                ModelState.AddModelError(string.Empty, "Credenciales inválidas o el usuario está inactivo.");
                return View();
            }

            HttpContext.Session.SetString("EmpleadoId", empleado.IdEmpleado.ToString());
            HttpContext.Session.SetString("EmpleadoNombre", empleado.Nombre + " " + empleado.Apellidos);
            HttpContext.Session.SetString("EmpleadoRol", empleado.IdRolNavigation?.NombreRol ?? "Empleado");

            await HttpContext.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme,
                EmployeeCookieEvents.CreatePrincipal(empleado.IdEmpleado,
                    empleado.Nombre + " " + empleado.Apellidos, empleado.IdRolNavigation!.NombreRol));

            TempData["SuccessMessage"] = $"Bienvenido(a), {empleado.Nombre} {empleado.Apellidos}.";
            return RedirectToAction("Index", "Home");
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Logout()
        {
            await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
            HttpContext.Session.Clear();
            TempData["InfoMessage"] = "Sesión cerrada correctamente.";
            return RedirectToAction(nameof(Login));
        }

        [AllowAnonymous]
        [HttpGet]
        public IActionResult AccessDenied()
        {
            Response.StatusCode = StatusCodes.Status403Forbidden;
            return View();
        }
    }
}
