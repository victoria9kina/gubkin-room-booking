using BookingApi;
using Microsoft.Extensions.Time.Testing;

namespace GubkinUnitTests;

public class CreationRulesTests
{
    private static readonly DateOnly Today = new(2026, 12, 2);
    private static readonly DateOnly Tomorrow = new(2026, 12, 3);

    private static BookingRules CreateRules()
    {
        var clock = new FakeTimeProvider(new DateTimeOffset(2026, 12, 2, 6, 0, 0, TimeSpan.Zero));
        return new BookingRules(clock);
    }

    private static Room AnyRoom(int capacity = 10) => new()
    {
        Id = 1, Number = "101", Building = "Главный корпус", Floor = 1,
        Capacity = capacity, Type = RoomType.Lecture, HasProjector = true
    };

    private static BookingRequest Request(int attendees = 5, string purpose = "Лекция") =>
        new(1, Tomorrow, new TimeOnly(10, 0), new TimeOnly(11, 0), purpose, attendees);

    private static Booking UserBooking(DateOnly date, TimeOnly start, TimeOnly end, BookingStatus status) => new()
    {
        Id = 50, RoomId = 2, UserId = 7, Date = date, Start = start, End = end,
        Purpose = "Моя бронь", Attendees = 3, Status = status,
        CreatedAt = new DateTimeOffset(2026, 12, 1, 12, 0, 0, TimeSpan.Zero)
    };

    private static Booking FutureActive(BookingStatus status, int hour) =>
        UserBooking(Tomorrow, new TimeOnly(hour, 0), new TimeOnly(hour + 1, 0), status);

    [Fact]
    public void Attendees_Above_Room_Capacity_Rejected()
    {
        var rules = CreateRules();
        var error = Assert.Throws<ApiError>(() =>
            rules.ValidateCreation(Request(attendees: 11), AnyRoom(), Role.Student, [], []));
        Assert.Equal(400, error.Status);
    }

    [Fact]
    public void Attendees_Zero_Rejected()
    {
        var rules = CreateRules();
        var error = Assert.Throws<ApiError>(() =>
            rules.ValidateCreation(Request(attendees: 0), AnyRoom(), Role.Student, [], []));
        Assert.Equal(400, error.Status);
    }

    [Fact]
    public void Empty_Purpose_Rejected()
    {
        var rules = CreateRules();
        var error = Assert.Throws<ApiError>(() =>
            rules.ValidateCreation(Request(purpose: "   "), AnyRoom(), Role.Student, [], []));
        Assert.Equal(400, error.Status);
    }

    [Fact]
    public void Student_With_Three_Future_Active_Bookings_Rejected()
    {
        var rules = CreateRules();
        var userBookings = new[]
        {
            FutureActive(BookingStatus.Pending, 12),
            FutureActive(BookingStatus.Approved, 14),
            FutureActive(BookingStatus.Approved, 16)
        };
        var error = Assert.Throws<ApiError>(() =>
            rules.ValidateCreation(Request(), AnyRoom(), Role.Student, [], userBookings));
        Assert.Equal(400, error.Status);
    }

    [Fact]
    public void Student_With_Two_Future_Active_Bookings_Creates_Pending()
    {
        var rules = CreateRules();
        var userBookings = new[]
        {
            FutureActive(BookingStatus.Pending, 12),
            FutureActive(BookingStatus.Approved, 14)
        };
        var status = rules.ValidateCreation(Request(), AnyRoom(), Role.Student, [], userBookings);
        Assert.Equal(BookingStatus.Pending, status);
    }

    [Fact]
    public void Ongoing_Booking_Not_Counted_Toward_Student_Limit()
    {
        var rules = CreateRules();
        var userBookings = new[]
        {
            FutureActive(BookingStatus.Pending, 12),
            FutureActive(BookingStatus.Approved, 14),
            UserBooking(Today, new TimeOnly(8, 30), new TimeOnly(9, 30), BookingStatus.Approved)
        };
        var status = rules.ValidateCreation(Request(), AnyRoom(), Role.Student, [], userBookings);
        Assert.Equal(BookingStatus.Pending, status);
    }

    [Fact]
    public void Cancelled_Booking_Not_Counted_Toward_Student_Limit()
    {
        var rules = CreateRules();
        var userBookings = new[]
        {
            FutureActive(BookingStatus.Pending, 12),
            FutureActive(BookingStatus.Approved, 14),
            FutureActive(BookingStatus.Cancelled, 16)
        };
        var status = rules.ValidateCreation(Request(), AnyRoom(), Role.Student, [], userBookings);
        Assert.Equal(BookingStatus.Pending, status);
    }

    [Fact]
    public void Teacher_Creation_Is_Approved_Immediately()
    {
        var rules = CreateRules();
        var status = rules.ValidateCreation(Request(), AnyRoom(), Role.Teacher, [], []);
        Assert.Equal(BookingStatus.Approved, status);
    }

    [Fact]
    public void Admin_Creation_Is_Forbidden()
    {
        var rules = CreateRules();
        var error = Assert.Throws<ApiError>(() =>
            rules.ValidateCreation(Request(), AnyRoom(), Role.Admin, [], []));
        Assert.Equal(403, error.Status);
    }
}