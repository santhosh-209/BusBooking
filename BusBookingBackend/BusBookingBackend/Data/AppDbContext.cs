using BusBookingBackend.Models;
using Microsoft.EntityFrameworkCore;


namespace BusBookingBackend.Data;

public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options)
    {
    }
    public DbSet<User> Users => Set<User>();
    public DbSet<AdminUser> AdminUsers => Set<AdminUser>();
    public DbSet<BusRoute> Routes => Set<BusRoute>();
    public DbSet<Bus> Buses => Set<Bus>();
    public DbSet<Seat> Seats => Set<Seat>();
    public DbSet<Trip> Trips => Set<Trip>();
    public DbSet<Booking> Bookings => Set<Booking>();
    public DbSet<BookingSeat> BookingSeats => Set<BookingSeat>();


    protected override void OnModelCreating(ModelBuilder b)
    {
        b.Entity<User>().HasIndex(u => u.Email).IsUnique();
        b.Entity<Seat>().HasIndex(s => new { s.BusId, s.SeatNumber }).IsUnique();
        b.Entity<BookingSeat>().HasIndex(x => new { x.TripId, x.SeatId })
            .IsUnique().HasFilter("[IsActive] = 1");
        b.Entity<Trip>().Property(t => t.Fare).HasPrecision(10, 2);
        b.Entity<Booking>().Property(x => x.TotalAmount).HasPrecision(10, 2);

        // Prevents SQL Server's "multiple cascade paths" error
        foreach (var fk in b.Model.GetEntityTypes().SelectMany(e => e.GetForeignKeys()))
            fk.DeleteBehavior = DeleteBehavior.Restrict;
    }
}