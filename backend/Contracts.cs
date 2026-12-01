namespace BookingApi;

public record LoginRequest(string Login, string Password);
public record UserProfile(int Id, string Login, string Name, Role Role);
public record LoginResponse(string Token, UserProfile User);
public record BookingRequest(int RoomId, DateOnly Date, TimeOnly Start, TimeOnly End, string Purpose, int Attendees);
public record RoomRequest(string Number, string Building, int Floor, int Capacity, RoomType Type, bool HasProjector);
public record RoomUsage(int RoomId, string Number, string Building, double Hours);
public class ApiError(int status, string message) : Exception(message)
{
    public int Status { get; } = status;
}
