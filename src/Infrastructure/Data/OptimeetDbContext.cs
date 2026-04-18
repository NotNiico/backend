using Microsoft.EntityFrameworkCore;
using Domain.Entities;

namespace Infrastructure.Data;

public class OptimeetDbContext : DbContext
{
    public OptimeetDbContext(DbContextOptions<OptimeetDbContext> options) : base(options) { }

    public DbSet<Organization> Organizations => Set<Organization>();
    public DbSet<Role> Roles => Set<Role>();
    public DbSet<User> Users => Set<User>();
    public DbSet<Space> Spaces => Set<Space>();
    public DbSet<Resource> Resources => Set<Resource>();
    public DbSet<Reservation> Reservations => Set<Reservation>();
    public DbSet<ReservationResource> ReservationResources => Set<ReservationResource>();
    public DbSet<Approval> Approvals => Set<Approval>();
    public DbSet<Checkin> Checkins => Set<Checkin>();
    public DbSet<CoworkingRate> CoworkingRates => Set<CoworkingRate>();

    protected override void OnModelCreating(ModelBuilder mb)
    {
        // Unique constraints
        mb.Entity<User>().HasIndex(u => u.Email).IsUnique();
        mb.Entity<Role>().HasIndex(r => r.Name).IsUnique();
        mb.Entity<Approval>().HasIndex(a => a.ReservationId).IsUnique();
        mb.Entity<Checkin>().HasIndex(c => c.ReservationId).IsUnique();
        mb.Entity<Checkin>().HasIndex(c => c.QrToken).IsUnique();
        mb.Entity<ReservationResource>().HasIndex(rr => new { rr.ReservationId, rr.ResourceId }).IsUnique();
        mb.Entity<CoworkingRate>().HasIndex(cr => new { cr.SpaceId, cr.Period }).IsUnique();

        // Decimal precision
        mb.Entity<CoworkingRate>().Property(c => c.Price).HasColumnType("decimal(10,2)");

        // Defaults timestamp UTC
        mb.Entity<Organization>().Property(o => o.CreatedAt).HasDefaultValueSql("SYSUTCDATETIME()");
        mb.Entity<User>().Property(u => u.CreatedAt).HasDefaultValueSql("SYSUTCDATETIME()");
        mb.Entity<Space>().Property(s => s.CreatedAt).HasDefaultValueSql("SYSUTCDATETIME()");
        mb.Entity<Resource>().Property(r => r.CreatedAt).HasDefaultValueSql("SYSUTCDATETIME()");
        mb.Entity<Reservation>().Property(r => r.CreatedAt).HasDefaultValueSql("SYSUTCDATETIME()");
        mb.Entity<Approval>().Property(a => a.CreatedAt).HasDefaultValueSql("SYSUTCDATETIME()");
        mb.Entity<Checkin>().Property(c => c.CreatedAt).HasDefaultValueSql("SYSUTCDATETIME()");

        // Cascade deletes
        mb.Entity<ReservationResource>()
            .HasOne(rr => rr.Reservation)
            .WithMany(r => r.ReservationResources)
            .OnDelete(DeleteBehavior.Cascade);

        mb.Entity<Approval>()
            .HasOne(a => a.Reservation)
            .WithOne(r => r.Approval)
            .OnDelete(DeleteBehavior.Cascade);

        mb.Entity<Checkin>()
            .HasOne(c => c.Reservation)
            .WithOne(r => r.Checkin)
            .OnDelete(DeleteBehavior.Cascade);

        // Evita cascade en User → Approval (ciclo)
        mb.Entity<Approval>()
            .HasOne(a => a.Approver)
            .WithMany()
            .OnDelete(DeleteBehavior.Restrict);

        // Seed roles
        mb.Entity<Role>().HasData(
            new Role { Id = 1, Name = "Administrador",   Description = "Gestiona espacios, recursos, usuarios y reglas" },
            new Role { Id = 2, Name = "Empleado",        Description = "Reserva espacios y recursos internos" },
            new Role { Id = 3, Name = "EmpleadoExterno", Description = "Reserva escritorios y salas de coworking" }
        );
    }
}