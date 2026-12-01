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
    public void Admin_Approves_Pending_Booking()
    {
        var booking = AnyBooking(BookingStatus.Pending);
        BookingRules.ChangeStatus(booking, BookingStatus.Approved, 99, Role.Admin);
        Assert.Equal(BookingStatus.Approved, booking.Status);
    }

    [Fact]
    public void Admin_Rejects_Pending_Booking()
    {
        var booking = AnyBooking(BookingStatus.Pending);
        BookingRules.ChangeStatus(booking, BookingStatus.Rejected, 99, Role.Admin);
        Assert.Equal(BookingStatus.Rejected, booking.Status);
    }

    [Fact]
    public void NonOwner_Student_Cannot_Approve()
    {
        var booking = AnyBooking(BookingStatus.Pending);
        var error = Assert.Throws<ApiError>(() =>
            BookingRules.ChangeStatus(booking, BookingStatus.Approved, 8, Role.Student));
        Assert.Equal(403, error.Status);
        Assert.Equal(BookingStatus.Pending, booking.Status);
    }

    [Fact]
    public void Teacher_Cannot_Approve()
    {
        var booking = AnyBooking(BookingStatus.Pending);
        var error = Assert.Throws<ApiError>(() =>
            BookingRules.ChangeStatus(booking, BookingStatus.Approved, 8, Role.Teacher));
        Assert.Equal(403, error.Status);
    }

    [Fact]
    public void Owner_Student_Cancels_Own_Booking()
    {
        var booking = AnyBooking(BookingStatus.Pending);
        BookingRules.ChangeStatus(booking, BookingStatus.Cancelled, 7, Role.Student);
        Assert.Equal(BookingStatus.Cancelled, booking.Status);
    }

    [Fact]
    public void NonOwner_Student_Cannot_Cancel()
    {
        var booking = AnyBooking(BookingStatus.Pending);
        var error = Assert.Throws<ApiError>(() =>
            BookingRules.ChangeStatus(booking, BookingStatus.Cancelled, 8, Role.Student));
        Assert.Equal(403, error.Status);
    }

    [Fact]
    public void Admin_Cancels_Foreign_Booking()
    {
        var booking = AnyBooking(BookingStatus.Approved);
        BookingRules.ChangeStatus(booking, BookingStatus.Cancelled, 99, Role.Admin);
        Assert.Equal(BookingStatus.Cancelled, booking.Status);
    }

    [Fact]
    public void Cancelled_Booking_Cannot_Be_Approved()
    {
        var booking = AnyBooking(BookingStatus.Cancelled);
        var error = Assert.Throws<ApiError>(() =>
            BookingRules.ChangeStatus(booking, BookingStatus.Approved, 99, Role.Admin));
        Assert.Equal(400, error.Status);
    }

    [Fact]
    public void Rejected_Booking_Cannot_Be_Approved()
    {
        var booking = AnyBooking(BookingStatus.Rejected);
        var error = Assert.Throws<ApiError>(() =>
            BookingRules.ChangeStatus(booking, BookingStatus.Approved, 99, Role.Admin));
        Assert.Equal(400, error.Status);
    }

    [Fact]
    public void Approved_Booking_Cannot_Be_Approved_Again()
    {
        var booking = AnyBooking(BookingStatus.Approved);
        var error = Assert.Throws<ApiError>(() =>
            BookingRules.ChangeStatus(booking, BookingStatus.Approved, 99, Role.Admin));
        Assert.Equal(400, error.Status);
    }

    [Fact]
    public void Owner_Cannot_Cancel_Already_Cancelled()
    {
        var booking = AnyBooking(BookingStatus.Cancelled);
        var error = Assert.Throws<ApiError>(() =>
            BookingRules.ChangeStatus(booking, BookingStatus.Cancelled, 7, Role.Student));
        Assert.Equal(400, error.Status);
    }
}