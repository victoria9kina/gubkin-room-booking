namespace BookingApi;

public enum RoomType { Lecture, Computer, Laboratory, SportsHall }
public enum Role { Student, Teacher, Admin }
public enum BookingStatus { Pending, Approved, Rejected, Cancelled }

public class Room
{
    public int Id { get; set; }
    public required string Number { get; set; }
    public required string Building { get; set; }
    public int Floor { get; set; }
    public int Capacity { get; set; }
    public RoomType Type { get; set; }
    public bool HasProjector { get; set; }
}

public class User
{
    public int Id { get; set; }
    public required string Login { get; set; }
    public string PasswordHash { get; set; } = "";
    public required string Name { get; set; }
    public Role Role { get; set; }
}

public class Booking
{
    public int Id { get; set; }
    public int RoomId { get; set; }
    public int UserId { get; set; }
    public DateOnly Date { get; set; }
    public TimeOnly Start { get; set; }
    public TimeOnly End { get; set; }
    public required string Purpose { get; set; }
    public int Attendees { get; set; }
    public BookingStatus Status { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
}
