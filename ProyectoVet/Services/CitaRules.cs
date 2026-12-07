using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.EntityFrameworkCore;
using ProyectoVet.Data;
using ProyectoVet.Models;

namespace ProyectoVet.Services;

public static class CitaRules
{
    public static async Task ValidateAsync(VeterinariaContext _context, Cita cita, ModelStateDictionary ModelState, bool requireService = false)
    {
        if (requireService && cita.IdServicio == null)
            ModelState.AddModelError(nameof(Cita.IdServicio), "Selecciona un servicio activo.");
        if (cita.IdServicio.HasValue)
        {
            var service = await _context.Servicios.AsNoTracking().SingleOrDefaultAsync(s => s.IdServicio == cita.IdServicio);
            // Permite conservar un servicio desactivado en citas históricas sin reprogramarlas.
            var unchanged = !requireService && cita.IdCita > 0 && await _context.Citas.AsNoTracking().AnyAsync(c =>
                c.IdCita == cita.IdCita && c.IdServicio == cita.IdServicio &&
                c.FechaHoraInicio == cita.FechaHoraInicio && c.FechaHoraFin == cita.FechaHoraFin);
            if (service == null || (!service.Activo && !unchanged))
                ModelState.AddModelError(nameof(Cita.IdServicio), "El servicio ya no está disponible. Selecciona otro servicio activo.");
            else if (!unchanged)
            {
                if (service.DuracionMinutos is < 5 or > 480 || cita.FechaHoraInicio > DateTime.MaxValue.AddMinutes(-480))
                    ModelState.AddModelError(nameof(Cita.FechaHoraInicio), "No se puede calcular el horario para este servicio.");
                else
                    cita.FechaHoraFin = cita.FechaHoraInicio.AddMinutes(service.DuracionMinutos);
            }
        }
        cita.Motivo = string.IsNullOrWhiteSpace(cita.Motivo) ? "Consulta general" : cita.Motivo.Trim();
        cita.Observaciones = string.IsNullOrWhiteSpace(cita.Observaciones) ? null : cita.Observaciones.Trim();

        cita.EstadoCita = CitaStates.Normalize(cita.EstadoCita);
        // Consultar el valor persistido, incluso si el controlador ya modificó la entidad rastreada.
        var previousState = cita.IdCita > 0
            ? await _context.Citas.AsNoTracking().Where(c => c.IdCita == cita.IdCita)
                .Select(c => c.EstadoCita).SingleOrDefaultAsync()
            : null;
        if (!CitaStates.CanTransition(previousState, cita.EstadoCita))
        {
            ModelState.AddModelError(nameof(Cita.EstadoCita), previousState == null
                ? "Una cita nueva debe quedar Pendiente o Confirmada."
                : $"No se permite cambiar una cita de {CitaStates.Normalize(previousState)} a {cita.EstadoCita}.");
        }

        if (cita.FechaCreacion == default)
        {
            cita.FechaCreacion = DateTime.Now;
        }

        // Validaciones según restricciones de base de datos
        // 1. Rango horario: Fin > Inicio
        if (cita.FechaHoraFin <= cita.FechaHoraInicio)
        {
            ModelState.AddModelError(nameof(Cita.FechaHoraFin), "La hora de finalización debe ser posterior a la hora de inicio.");
        }

        // 2. Mismo día
        if (cita.FechaHoraInicio.Date != cita.FechaHoraFin.Date)
        {
            ModelState.AddModelError(nameof(Cita.FechaHoraFin), "La cita debe iniciar y finalizar el mismo día.");
        }

        // 3. Duración: entre 5 y 480 minutos
        var duracionMinutos = (cita.FechaHoraFin - cita.FechaHoraInicio).TotalMinutes;
        if (duracionMinutos < 5 || duracionMinutos > 480)
        {
            ModelState.AddModelError(nameof(Cita.FechaHoraFin), "La duración de la cita debe estar entre 5 minutos y 8 horas (480 minutos).");
        }

        // 4. Día de atención: Lunes a Sábado
        if (cita.FechaHoraInicio.DayOfWeek == DayOfWeek.Sunday)
        {
            ModelState.AddModelError(nameof(Cita.FechaHoraInicio), "La clínica no atiende los domingos. Debe agendar entre lunes y sábado.");
        }

        // 5. Horario de atención: 08:00 a 19:00
        var horaInicio = cita.FechaHoraInicio.TimeOfDay;
        var horaFin = cita.FechaHoraFin.TimeOfDay;
        var horaApertura = new TimeSpan(8, 0, 0);
        var horaCierre = new TimeSpan(19, 0, 0);

        if (horaInicio < horaApertura || horaInicio >= horaCierre)
        {
            ModelState.AddModelError(nameof(Cita.FechaHoraInicio), "Las citas deben iniciar entre las 08:00 y las 18:59.");
        }

        if (horaFin > horaCierre)
        {
            ModelState.AddModelError(nameof(Cita.FechaHoraFin), "La cita no puede finalizar después de las 19:00.");
        }

        // 6. Conflicto de horario del Veterinario
        if (cita.IdEmpleado > 0 && cita.EstadoCita != "Cancelada")
        {
            var solapamientoVeterinario = await _context.Citas.AnyAsync(c =>
                c.IdCita != cita.IdCita &&
                c.IdEmpleado == cita.IdEmpleado &&
                c.EstadoCita != "Cancelada" &&
                cita.FechaHoraInicio < c.FechaHoraFin &&
                cita.FechaHoraFin > c.FechaHoraInicio);

            if (solapamientoVeterinario)
            {
                ModelState.AddModelError(nameof(Cita.IdEmpleado), "El veterinario seleccionado ya tiene otra cita activa programada en ese horario.");
            }
        }

        // 7. Conflicto de horario de la Mascota
        if (cita.IdMascota > 0 && cita.EstadoCita != "Cancelada")
        {
            var solapamientoMascota = await _context.Citas.AnyAsync(c =>
                c.IdCita != cita.IdCita &&
                c.IdMascota == cita.IdMascota &&
                c.EstadoCita != "Cancelada" &&
                cita.FechaHoraInicio < c.FechaHoraFin &&
                cita.FechaHoraFin > c.FechaHoraInicio);

            if (solapamientoMascota)
            {
                ModelState.AddModelError(nameof(Cita.IdMascota), "La mascota seleccionada ya tiene otra cita activa programada en ese horario.");
            }
        }

        // Remover referencias de navegación para evitar validaciones espurias
        ModelState.Remove(nameof(Cita.IdEmpleadoNavigation));
        ModelState.Remove(nameof(Cita.IdMascotaNavigation));
        ModelState.Remove(nameof(Cita.CreadaPorEmpleado));
        ModelState.Remove(nameof(Cita.Consulta));
    }

}
