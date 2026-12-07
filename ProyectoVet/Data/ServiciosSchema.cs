using Microsoft.EntityFrameworkCore;

namespace ProyectoVet.Data;

public static class ServiciosSchema
{
    public static async Task EnsureAsync(VeterinariaContext db)
    {
        if (!db.Database.IsSqlServer()) return;
        using var stream = typeof(ServiciosSchema).Assembly.GetManifestResourceStream("ProyectoVet.Data.Sql.001_catalogo_servicios.sql")
            ?? throw new InvalidOperationException("No se encontró la actualización del catálogo de servicios.");
        using var reader = new StreamReader(stream);
        await db.Database.ExecuteSqlRawAsync(await reader.ReadToEndAsync());
    }
}
