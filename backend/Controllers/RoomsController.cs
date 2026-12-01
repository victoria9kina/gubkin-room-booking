using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.EntityFrameworkCore;

namespace BookingApi;

[Route("api/rooms")]
public class RoomsController(BookingDb db, RoomService rooms, BookingService bookings) : ApiControllerBase
{
    [HttpGet]
    public Task<Room[]> List(int? minCapacity, RoomType? type, bool? projector)
    {
        var query = db.Rooms.AsQueryable();
        if (minCapacity.HasValue) query = query.Where(r => r.Capacity >= minCapacity);
        if (type.HasValue) query = query.Where(r => r.Type == type);
        if (projector.HasValue) query = query.Where(r => r.HasProjector == projector);
        return query.OrderBy(r => r.Number).ToArrayAsync();
    }

    [HttpGet("{id:int}")]
    public Task<Room> Get(int id) => rooms.GetAsync(id);

    [HttpGet("available")]
    public Task<Room[]> Available([BindRequired] DateOnly date, [BindRequired] TimeOnly start, [BindRequired] TimeOnly end) =>
        bookings.AvailableAsync(date, start, end);

    [HttpGet("{id:int}/schedule")]
    public async Task<Booking[]> Schedule(int id, [BindRequired] DateOnly date)
    {
        await rooms.GetAsync(id);
        return await db.Bookings.Where(b => b.RoomId == id && b.Date == date &&
            (b.Status == BookingStatus.Pending || b.Status == BookingStatus.Approved))
            .OrderBy(b => b.Start).ToArrayAsync();
    }

    [Authorize(Roles = "Admin"), HttpPost]
    public async Task<ActionResult<Room>> Create(RoomRequest request)
    {
        var room = await rooms.SaveAsync(request, null);
        return CreatedAtAction(nameof(Get), new { id = room.Id }, room);
    }

    [Authorize(Roles = "Admin"), HttpPut("{id:int}")]
    public Task<Room> Update(int id, RoomRequest request) => rooms.SaveAsync(request, id);

    [Authorize(Roles = "Admin"), HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id)
    {
        await rooms.DeleteAsync(id);
        return NoContent();
    }
}
