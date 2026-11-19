using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace BookingApi;

public class BookingDb(DbContextOptions<BookingDb> options) : DbContext(options)
{
    public DbSet<Room> Rooms => Set<Room>();
    public DbSet<User> Users => Set<User>();
    public DbSet<Booking> Bookings => Set<Booking>();

    protected override void OnModelCreating(ModelBuilder model)
    {
        model.Entity<User>().HasIndex(user => user.Login).IsUnique();
        model.Entity<Booking>().HasIndex(booking => new { booking.RoomId, booking.Date });
        model.Entity<Booking>().HasOne<Room>().WithMany().HasForeignKey(booking => booking.RoomId)
            .OnDelete(DeleteBehavior.Restrict);
        model.Entity<Booking>().HasOne<User>().WithMany().HasForeignKey(booking => booking.UserId)
            .OnDelete(DeleteBehavior.Restrict);
    }

    public async Task SeedAsync(TimeProvider clock)
    {
        await Database.EnsureCreatedAsync();
        if (await Users.AnyAsync()) return;

        var rooms = Enumerable.Range(1, 10).Select(i => new Room
        {
            Number = (100 + i).ToString(),
            Building = i <= 5 ? "Главный корпус" : "Учебный корпус",
            Floor = 1,
            Capacity = 15 + i * 5,
            Type = (RoomType)((i - 1) % 3),
            HasProjector = i % 2 == 1
        }).ToArray();
        var users = new[]
        {
            new User { Login = "admin", Name = "Администратор", Role = Role.Admin },
            new User { Login = "student1", Name = "Студент 1", Role = Role.Student },
            new User { Login = "student2", Name = "Студент 2", Role = Role.Student },
            new User { Login = "teacher", Name = "Преподаватель", Role = Role.Teacher }
        };
        var passwords = new[] { "admin123", "student123", "student123", "teacher123" };
        var hasher = new PasswordHasher<User>();
        for (var i = 0; i < users.Length; i++)
            users[i].PasswordHash = hasher.HashPassword(users[i], passwords[i]);

        await using var transaction = await Database.BeginTransactionAsync();
        AddRange(rooms);
        AddRange(users);
        await SaveChangesAsync();
        var now = clock.GetUtcNow();
        var date = CampusTime.Date(now).AddDays(1);
        for (var i = 0; i < 3; i++)
        {
            if (date.DayOfWeek == DayOfWeek.Sunday) date = date.AddDays(1);
            Bookings.Add(new Booking
            {
                RoomId = rooms[i].Id, UserId = users[i + 1].Id, Date = date,
                Start = new TimeOnly(10, 0), End = new TimeOnly(11, 0),
                Purpose = "Учебное занятие", Attendees = 10,
                Status = i == 2 ? BookingStatus.Approved : BookingStatus.Pending, CreatedAt = now
            });
            date = date.AddDays(1);
        }
        await SaveChangesAsync();
        await transaction.CommitAsync();
    }
}

public static class CampusTime
{
    private static readonly TimeZoneInfo Zone = TimeZoneInfo.FindSystemTimeZoneById("Europe/Moscow");
    public static DateTime Local(DateTimeOffset instant) => TimeZoneInfo.ConvertTime(instant, Zone).DateTime;
    public static DateOnly Date(DateTimeOffset instant) => DateOnly.FromDateTime(Local(instant));
}
