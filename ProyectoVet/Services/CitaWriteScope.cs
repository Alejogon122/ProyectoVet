using System.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using ProyectoVet.Data;

namespace ProyectoVet.Services;

public static class CitaWriteScope
{
    // Lectura de disponibilidad y guardado en la misma transacción para SQL Server.
    // Todos los escritores de citas deben usar este alcance antes de validar horarios.
    public static Task<IDbContextTransaction?> BeginAsync(VeterinariaContext db) =>
        db.Database.IsSqlServer() ? BeginSqlAsync(db) : Task.FromResult<IDbContextTransaction?>(null);

    private static async Task<IDbContextTransaction?> BeginSqlAsync(VeterinariaContext db) =>
        await db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
}
