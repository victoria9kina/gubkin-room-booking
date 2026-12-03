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

    public IQueryable<Room> BookableRooms => Rooms.Where(room =>
        room.Building == "Корпус 1" || room.Building == "Корпус 2");

    public async Task SeedAsync()
    {
        await Database.EnsureCreatedAsync();
        await using var transaction = await Database.BeginTransactionAsync();
        var existing = await Rooms.ToDictionaryAsync(room => room.Number);
        for (var building = 0; building <= 1; building++)
        for (var floor = 1; floor <= 8; floor++)
        {
            // The first nine rooms in building 1 are technical; rooms ending in 00
            // are included on the floors where they are known from the numbering.
            var first = building == 0 && floor == 1 ? 9 : building == 1 && (floor == 1 || floor == 7) ? 0 : 1;
            var last = first == 0 ? 58 : 59;
            for (var suffix = first; suffix <= last; suffix++)
            {
                var number = (building * 1000 + floor * 100 + suffix).ToString();
                if (!existing.TryGetValue(number, out var room))
                {
                    room = new Room { Number = number, Building = "" };
                    Rooms.Add(room);
                }
                room.Building = $"Корпус {building + 1}";
                room.Floor = floor;
                room.Type = (RoomType)(suffix % 3);
                room.Capacity = room.Type == RoomType.Lecture ? 120 : room.Type == RoomType.Computer ? 25 : 20;
                room.HasProjector = room.Type != RoomType.Laboratory;
            }
        }

        if (!await Users.AnyAsync(user => user.Login == "teacher"))
        {
            var teacher = new User { Login = "teacher", Name = "Преподаватель", Role = Role.Teacher };
            teacher.PasswordHash = new PasswordHasher<User>().HashPassword(teacher, "teacher123");
            Users.Add(teacher);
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
