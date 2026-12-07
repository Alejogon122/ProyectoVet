using Microsoft.AspNetCore.Identity;
using ProyectoVet.Models;

namespace ProyectoVet.Security;

public static class OwnerPasswords
{
    private static readonly PasswordHasher<Dueno> Hasher = new();

    // El hash Identity V3 ocupa 84 caracteres y cabe en Duenos.Contrasena (100).
    public static string Hash(Dueno owner, string password) => Hasher.HashPassword(owner, password);

    public static bool Verify(Dueno owner, string password)
    {
        if (string.IsNullOrEmpty(owner.Contrasena)) return false;
        if (!owner.Contrasena.StartsWith("AQAAAA", StringComparison.Ordinal))
            return owner.Contrasena == password; // Cuentas existentes; se migran al iniciar sesión.
        try
        {
            return Hasher.VerifyHashedPassword(owner, owner.Contrasena, password) != PasswordVerificationResult.Failed;
        }
        catch (FormatException) { return false; }
    }
}
