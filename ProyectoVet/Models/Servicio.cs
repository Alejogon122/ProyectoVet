using System.ComponentModel.DataAnnotations;

namespace ProyectoVet.Models;

public class Servicio
{
    public int IdServicio { get; set; }

    [Required(ErrorMessage = "Escribe el nombre del servicio.")]
    [StringLength(120, ErrorMessage = "El nombre admite hasta 120 caracteres.")]
    [Display(Name = "Nombre del servicio")]
    public string NombreServicio { get; set; } = "";

    [Required(ErrorMessage = "Describe en qué consiste el servicio.")]
    [StringLength(1000, ErrorMessage = "La descripción admite hasta 1000 caracteres.")]
    [Display(Name = "Descripción")]
    public string Descripcion { get; set; } = "";

    [Range(5, 480, ErrorMessage = "La duración debe estar entre 5 y 480 minutos.")]
    [Display(Name = "Duración estimada en minutos")]
    public int DuracionMinutos { get; set; } = 30;

    [Display(Name = "Disponible para reservar")]
    public bool Activo { get; set; } = true;
}
