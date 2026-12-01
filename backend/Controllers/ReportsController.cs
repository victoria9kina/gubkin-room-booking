using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;

namespace BookingApi;

[Authorize(Roles = "Admin")]
[Route("api/reports")]
public class ReportsController(BookingService bookings) : ApiControllerBase
{
    [HttpGet("room-usage")]
    public Task<RoomUsage[]> Usage([BindRequired] DateOnly from, [BindRequired] DateOnly to) =>
        bookings.UsageAsync(from, to);
}
