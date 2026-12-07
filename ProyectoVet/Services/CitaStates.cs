namespace ProyectoVet.Services;

public static class CitaStates
{
    public const string Pendiente = "Pendiente";
    public const string Confirmada = "Confirmada";
    public const string Completada = "Completada";
    public const string Cancelada = "Cancelada";
    public const string NoAsistio = "No asistio";

    public static string Normalize(string? state) => state?.Trim() switch
    {
        null or "" => Pendiente,
        var value when value.Equals("En Atención", StringComparison.OrdinalIgnoreCase)
            || value.Equals("En Atencion", StringComparison.OrdinalIgnoreCase) => Confirmada,
        var value when value.Equals("No asistió", StringComparison.OrdinalIgnoreCase) => NoAsistio,
        var value => value
    };

    // Conservar el estado permite corregir datos sin reabrir una cita cerrada.
    public static bool CanTransition(string? previous, string next)
    {
        if (previous == null) return next is Pendiente or Confirmada;
        return (Normalize(previous), next) switch
        {
            (Pendiente, Pendiente or Confirmada or Cancelada) => true,
            (Confirmada, Confirmada or Completada or Cancelada or NoAsistio) => true,
            (Completada, Completada) or (Cancelada, Cancelada) or (NoAsistio, NoAsistio) => true,
            _ => false
        };
    }

    public static IEnumerable<string> AllowedStates(string? previous) =>
        new[] { Pendiente, Confirmada, Completada, Cancelada, NoAsistio }
            .Where(next => CanTransition(previous, next));
}
