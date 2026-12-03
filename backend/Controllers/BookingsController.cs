using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace BookingApi;

[Route("api/bookings")]
public class BookingsController(BookingDb db, BookingService bookings) : ApiControllerBase
{
    [HttpPost]
    public async Task<ActionResult<Booking>> Create(BookingRequest request)
    {
        var booking = await bookings.CreateAsync(request, UserId, UserRole);
        return StatusCode(201, booking);
    }

    [HttpGet("my")]
    public Task<Booking[]> My() => db.Bookings.Where(b => b.UserId == UserId)
        .OrderByDescending(b => b.Date).ThenBy(b => b.Start).ToArrayAsync();

    [HttpPost("{id:int}/cancel")]
    public Task<Booking> Cancel(int id) => bookings.ChangeStatusAsync(id, BookingStatus.Cancelled, UserId, UserRole);
}
