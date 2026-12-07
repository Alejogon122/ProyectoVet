using Microsoft.EntityFrameworkCore;
using ProyectoVet.Models;

namespace ProyectoVet.Data;

public partial class VeterinariaContext
{
    public virtual DbSet<Servicio> Servicios { get; set; }

    partial void OnModelCreatingPartial(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Servicio>(entity =>
        {
            entity.ToTable("Servicios", table =>
            {
                table.HasCheckConstraint("CK_Servicios_Duracion", "[DuracionMinutos] BETWEEN 5 AND 480");
                table.HasCheckConstraint("CK_Servicios_Nombre", "LEN(LTRIM(RTRIM([NombreServicio]))) > 0");
                table.HasCheckConstraint("CK_Servicios_Descripcion", "LEN(LTRIM(RTRIM([Descripcion]))) > 0");
            });
            entity.HasKey(s => s.IdServicio);
            entity.Property(s => s.NombreServicio).HasMaxLength(120).IsRequired();
            entity.Property(s => s.Descripcion).HasMaxLength(1000).IsRequired();
            entity.Property(s => s.Activo).HasDefaultValue(true);
            entity.HasIndex(s => s.NombreServicio, "UQ_Servicios_Nombre").IsUnique();
        });

        modelBuilder.Entity<Cita>(entity =>
        {
            entity.HasIndex(c => c.IdServicio, "IX_Citas_IdServicio");
            entity.HasOne(c => c.IdServicioNavigation).WithMany().HasForeignKey(c => c.IdServicio)
                .OnDelete(DeleteBehavior.Restrict).HasConstraintName("FK_Citas_Servicios");
        });
    }
}
