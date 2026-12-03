using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.EntityFrameworkCore;

namespace BookingApi;

[Route("api/rooms")]
public class RoomsController(BookingDb db, BookingService bookings) : ApiControllerBase
{
    [HttpGet]
    public Task<Room[]> List(int? minCapacity, RoomType? type, bool? projector)
    {
        var query = db.BookableRooms;
        if (minCapacity.HasValue) query = query.Where(r => r.Capacity >= minCapacity);
        if (type.HasValue) query = query.Where(r => r.Type == type);
        if (projector.HasValue) query = query.Where(r => r.HasProjector == projector);
        return query.OrderBy(r => r.Building).ThenBy(r => r.Number).ToArrayAsync();
    }

    [HttpGet("{id:int}")]
    public async Task<Room> Get(int id) => await db.BookableRooms.SingleOrDefaultAsync(room => room.Id == id)
        ?? throw new ApiError(404, "Аудитория не найдена.");

    [HttpGet("available")]
    public Task<Room[]> Available([BindRequired] DateOnly date, [BindRequired] TimeOnly start, [BindRequired] TimeOnly end, int? bookingId) =>
        bookings.AvailableAsync(date, start, end, UserId, bookingId);

    [HttpGet("{id:int}/schedule")]
    public async Task<Booking[]> Schedule(int id, [BindRequired] DateOnly date)
    {
        await Get(id);
        return await db.Bookings.Where(b => b.RoomId == id && b.Date == date &&
            (b.Status == BookingStatus.Pending || b.Status == BookingStatus.Approved))
            .OrderBy(b => b.Start).ToArrayAsync();
    }
}
