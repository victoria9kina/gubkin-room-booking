using Microsoft.EntityFrameworkCore;

namespace BookingApi;

public class RoomService(BookingDb db)
{
    public async Task<Room> GetAsync(int id) => await db.Rooms.FindAsync(id)
        ?? throw new ApiError(404, "Аудитория не найдена.");

    public async Task<Room> SaveAsync(RoomRequest request, int? id)
    {
        if (string.IsNullOrWhiteSpace(request.Number) || string.IsNullOrWhiteSpace(request.Building) ||
            request.Capacity < 1 || !Enum.IsDefined(request.Type))
            throw new ApiError(400, "Укажите номер, корпус, тип и положительную вместимость.");
        var room = id.HasValue ? await GetAsync(id.Value) : new Room { Number = "", Building = "" };
        room.Number = request.Number.Trim();
        room.Building = request.Building.Trim();
        room.Floor = request.Floor;
        room.Capacity = request.Capacity;
        room.Type = request.Type;
        room.HasProjector = request.HasProjector;
        if (!id.HasValue) db.Rooms.Add(room);
        await db.SaveChangesAsync();
        return room;
    }

    public async Task DeleteAsync(int id)
    {
        await using var transaction = await db.Database.BeginTransactionAsync();
        var room = await GetAsync(id);
        if (await db.Bookings.AnyAsync(b => b.RoomId == id))
            throw new ApiError(400, "Нельзя удалить аудиторию, у которой есть история бронирований.");
        db.Rooms.Remove(room);
        await db.SaveChangesAsync();
        await transaction.CommitAsync();
    }
}
