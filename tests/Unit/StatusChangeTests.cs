using BookingApi;

namespace GubkinUnitTests;

public class StatusChangeTests
{
    private static Booking AnyBooking(BookingStatus status, int ownerId = 7) => new()
    {
        Id = 1, RoomId = 1, UserId = ownerId, Date = new DateOnly(2026, 12, 3),
        Start = new TimeOnly(10, 0), End = new TimeOnly(11, 0),
        Purpose = "Лекция", Attendees = 5, Status = status,
        CreatedAt = new DateTimeOffset(2026, 12, 1, 12, 0, 0, TimeSpan.Zero)
    };

    [Fact]
    public void Teacher_Cancels_Own_Booking()
    {
        var booking = AnyBooking(BookingStatus.Approved);
        BookingRules.ChangeStatus(booking, BookingStatus.Cancelled, 7, Role.Teacher);
        Assert.Equal(BookingStatus.Cancelled, booking.Status);
    }

    [Theory]
    [InlineData(8, Role.Teacher)]
    [InlineData(7, Role.Student)]
    [InlineData(99, Role.Admin)]
    public void Only_The_Teacher_Who_Booked_Can_Cancel(int userId, Role role)
    {
        var booking = AnyBooking(BookingStatus.Approved);
        var error = Assert.Throws<ApiError>(() =>
            BookingRules.ChangeStatus(booking, BookingStatus.Cancelled, userId, role));
        Assert.Equal(403, error.Status);
        Assert.Equal(BookingStatus.Approved, booking.Status);
    }

    [Theory]
    [InlineData(BookingStatus.Cancelled)]
    [InlineData(BookingStatus.Rejected)]
    public void Inactive_Booking_Cannot_Be_Cancelled(BookingStatus status)
    {
        var booking = AnyBooking(status);
        var error = Assert.Throws<ApiError>(() =>
            BookingRules.ChangeStatus(booking, BookingStatus.Cancelled, 7, Role.Teacher));
        Assert.Equal(400, error.Status);
        Assert.Equal(status, booking.Status);
    }
    [Fact]
    public void Teacher_Cancels_Own_Pending_Booking()
    {
        var booking = AnyBooking(BookingStatus.Pending);
        BookingRules.ChangeStatus(booking, BookingStatus.Cancelled, 7, Role.Teacher);
        Assert.Equal(BookingStatus.Cancelled, booking.Status);
    }

    [Theory]
    [InlineData(BookingStatus.Approved)]
    [InlineData(BookingStatus.Rejected)]
    public void Approve_Or_Reject_Is_Not_Available(BookingStatus target)
    {
        var booking = AnyBooking(BookingStatus.Approved);
        var error = Assert.Throws<ApiError>(() =>
            BookingRules.ChangeStatus(booking, target, 7, Role.Teacher));
        Assert.Equal(400, error.Status);
        Assert.Equal(BookingStatus.Approved, booking.Status);
    }
}