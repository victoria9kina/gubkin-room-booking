using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace BookingApi;

[Route("api/bookings")]
public class BookingsController(BookingDb db, BookingService bookings) : ApiControllerBase
{
    [HttpPost, Authorize(Roles = "Student,Teacher")]
    public async Task<ActionResult<Booking>> Create(BookingRequest request)
    {
        var booking = await bookings.CreateAsync(request, UserId, UserRole);
        return StatusCode(201, booking);
    }

    [HttpGet("my")]
    public Task<Booking[]> My() => db.Bookings.Where(b => b.UserId == UserId)
        .OrderByDescending(b => b.Date).ThenBy(b => b.Start).ToArrayAsync();

    [HttpGet, Authorize(Roles = "Admin")]
    public Task<Booking[]> List(BookingStatus? status, DateOnly? date)
    {
        var query = db.Bookings.AsQueryable();
        if (status.HasValue) query = query.Where(b => b.Status == status);
        if (date.HasValue) query = query.Where(b => b.Date == date);
        return query.OrderBy(b => b.Date).ThenBy(b => b.Start).ToArrayAsync();
    }

    [HttpPost("{id:int}/approve"), Authorize(Roles = "Admin")]
    public Task<Booking> Approve(int id) => bookings.ChangeStatusAsync(id, BookingStatus.Approved, UserId, UserRole);

    [HttpPost("{id:int}/reject"), Authorize(Roles = "Admin")]
    public Task<Booking> Reject(int id) => bookings.ChangeStatusAsync(id, BookingStatus.Rejected, UserId, UserRole);

    [HttpPost("{id:int}/cancel")]
    public Task<Booking> Cancel(int id) => bookings.ChangeStatusAsync(id, BookingStatus.Cancelled, UserId, UserRole);
}
