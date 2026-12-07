using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.AspNetCore.Mvc.ModelBinding;

namespace ProyectoVet.Models.ViewModels;

public record ServicioSelectorViewModel(List<Servicio> Servicios, int IdServicio);

public class RegistroPropietarioViewModel
{
    [Required, StringLength(50)]
    public string Nombre { get; set; } = "";
    [Required, StringLength(80)]
    public string Apellidos { get; set; } = "";
    [Required, StringLength(20), Display(Name = "Número de cédula")]
    public string NumeroCedula { get; set; } = "";
    [Required, StringLength(20), Phone, Display(Name = "Teléfono")]
    public string Telefono { get; set; } = "";
    [Required, StringLength(254), EmailAddress, Display(Name = "Correo electrónico")]
    public string CorreoElectronico { get; set; } = "";
    [Required, StringLength(100, MinimumLength = 8), DataType(DataType.Password), Display(Name = "Contraseña")]
    public string Contrasena { get; set; } = "";
    [Required, Compare(nameof(Contrasena), ErrorMessage = "Las contraseñas no coinciden."), DataType(DataType.Password), Display(Name = "Confirmar contraseña")]
    public string ConfirmarContrasena { get; set; } = "";
}

public class LoginPropietarioViewModel
{
    [Required, EmailAddress, StringLength(254), Display(Name = "Correo electrónico")]
    public string CorreoElectronico { get; set; } = "";
    [Required, StringLength(100), DataType(DataType.Password), Display(Name = "Contraseña")]
    public string Contrasena { get; set; } = "";
}

public class CitaPropietarioViewModel
{
    [Range(1, int.MaxValue, ErrorMessage = "Selecciona un servicio activo."), Display(Name = "Servicio")]
    public int IdServicio { get; set; }
    [Range(1, int.MaxValue), Display(Name = "Mascota")]
    public int IdMascota { get; set; }
    [Range(1, int.MaxValue), Display(Name = "Veterinario")]
    public int IdEmpleado { get; set; }
    [Required, Display(Name = "Fecha y hora de inicio")]
    public DateTime FechaHoraInicio { get; set; }
    [Required, Display(Name = "Fecha y hora de finalización")]
    public DateTime FechaHoraFin { get; set; }
    [Required, StringLength(300), Display(Name = "Motivo de la cita")]
    public string Motivo { get; set; } = "";
    [StringLength(500)]
    public string? Observaciones { get; set; }
    public List<SelectListItem> Mascotas { get; set; } = [];
    public List<SelectListItem> Veterinarios { get; set; } = [];
    [BindNever]
    public List<Servicio> Servicios { get; set; } = [];
}

public class VeterinarioPropietarioViewModel
{
    public int IdEmpleado { get; set; }
    public string Nombre { get; set; } = "";
    public string? Especialidad { get; set; }
    public string? Descripcion { get; set; }
}

public class DisponibilidadPropietarioViewModel
{
    public DateTime Fecha { get; set; }
    public int IdEmpleado { get; set; }
    public int IdMascota { get; set; }
    [Range(1, int.MaxValue, ErrorMessage = "Selecciona un servicio activo."), Display(Name = "Servicio")]
    public int IdServicio { get; set; }
    [BindNever]
    public int Duracion { get; set; } = 30;
    [BindNever]
    public List<Servicio> Servicios { get; set; } = [];
    public List<SelectListItem> Veterinarios { get; set; } = [];
    public List<SelectListItem> Mascotas { get; set; } = [];
    public List<DateTime> Horarios { get; set; } = [];
}
