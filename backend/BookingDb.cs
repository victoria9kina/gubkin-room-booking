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
        room.Building == "Корпус 1" || room.Building == "Корпус 2" ||
        room.Building == "Корпус 3" || room.Building == "Библиотека");

    public async Task SeedAsync()
    {
        await Database.EnsureCreatedAsync();
        await using var transaction = await Database.BeginTransactionAsync();
        var existing = await Rooms.ToDictionaryAsync(room => room.Number);
        var buildings = new[] { "Корпус 1", "Корпус 2", "Корпус 3", "Библиотека" };
        for (var building = 0; building < buildings.Length; building++)
        for (var floor = 1; floor <= 8; floor++)
        {
            // The first nine rooms in building 1 are technical; rooms ending in 00
            // are included on the floors where they are known from the numbering.
            var first = building == 0 && floor == 1 ? 9 : building == 1 && (floor == 1 || floor == 7) ? 0 : 1;
            var last = first == 0 ? 58 : 59;
            for (var suffix = first; suffix <= last; suffix++)
            {
                var number = building == 3
                    ? $"Б-{floor}{suffix:00}"
                    : (building * 1000 + floor * 100 + suffix).ToString();
                var type = (RoomType)(suffix % 3);
                var capacity = type == RoomType.Lecture ? 120 : type == RoomType.Computer ? 25 : 20;
                SaveRoom(number, buildings[building], floor, type, capacity);
            }
        }

        SaveRoom("ЦА", "Корпус 1", -1, RoomType.Lecture, 120);
        for (var hall = 1; hall <= 3; hall++)
            SaveRoom($"Спортзал {hall}", "Корпус 2", -1, RoomType.SportsHall, 30);

        if (!await Users.AnyAsync(user => user.Login == "teacher"))
        {
            var teacher = new User { Login = "teacher", Name = "Преподаватель", Role = Role.Teacher };
            teacher.PasswordHash = new PasswordHasher<User>().HashPassword(teacher, "teacher123");
            Users.Add(teacher);
        }
        await SaveChangesAsync();
        await transaction.CommitAsync();

        void SaveRoom(string number, string building, int floor, RoomType type, int capacity)
        {
            if (!existing.TryGetValue(number, out var room))
            {
                room = new Room { Number = number, Building = building };
                Rooms.Add(room);
            }
            room.Building = building;
            room.Floor = floor;
            room.Type = type;
            room.Capacity = capacity;
            room.HasProjector = type is RoomType.Lecture or RoomType.Computer;
        }
    }
}

public static class CampusTime
{
    private static readonly TimeZoneInfo Zone = TimeZoneInfo.FindSystemTimeZoneById("Europe/Moscow");
    public static DateTime Local(DateTimeOffset instant) => TimeZoneInfo.ConvertTime(instant, Zone).DateTime;
    public static DateOnly Date(DateTimeOffset instant) => DateOnly.FromDateTime(Local(instant));
}
