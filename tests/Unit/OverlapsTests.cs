using BookingApi;
using Microsoft.Extensions.Time.Testing;

namespace GubkinUnitTests;

public class OverlapsTests
{
    private static readonly DateTime CampusNowUtc = new(2026, 12, 2, 6, 0, 0, DateTimeKind.Utc);
    private static readonly DateOnly Tomorrow = new(2026, 12, 3);

    private static BookingRules CreateRules()
    {
        var clock = new FakeTimeProvider(new DateTimeOffset(CampusNowUtc, TimeSpan.Zero));
        return new BookingRules(clock);
    }

    private static Room AnyRoom(int id = 1, int capacity = 30) => new()
    {
        Id = id, Number = "101", Building = "Main", Floor = 1,
        Capacity = capacity, Type = RoomType.Lecture, HasProjector = true
    };

    private static BookingRequest AnyRequest(int roomId, TimeOnly start, TimeOnly end) => new(
        roomId, Tomorrow, start, end, "Лекция", 10);

    private static Booking ExistingBooking(int roomId, TimeOnly start, TimeOnly end,
        BookingStatus status = BookingStatus.Approved) => new()
    {
        Id = 100, RoomId = roomId, UserId = 1, Date = Tomorrow,
        Start = start, End = end, Purpose = "Уже занято", Attendees = 5,
        Status = status, CreatedAt = DateTimeOffset.UtcNow
    };

    [Fact]
    public void Overlap_NewBooking_CoversExisting_Throws409()
    {
        var rules = CreateRules();
        var room = AnyRoom();
        var existing = new[] { ExistingBooking(room.Id, new TimeOnly(10, 0), new TimeOnly(11, 0)) };
        var request = AnyRequest(room.Id, new TimeOnly(9, 0), new TimeOnly(12, 0));
        var error = Assert.Throws<ApiError>(() =>
            rules.ValidateCreation(request, room, Role.Teacher, existing));
        Assert.Equal(409, error.Status);
    }

    [Fact]
    public void Overlap_NewBooking_StartsBeforeEndsInside_Throws409()
    {
        var rules = CreateRules();
        var room = AnyRoom();
        var existing = new[] { ExistingBooking(room.Id, new TimeOnly(10, 0), new TimeOnly(12, 0)) };
        var request = AnyRequest(room.Id, new TimeOnly(9, 0), new TimeOnly(11, 0));
        var error = Assert.Throws<ApiError>(() =>
            rules.ValidateCreation(request, room, Role.Teacher, existing));
        Assert.Equal(409, error.Status);
    }

    [Fact]
    public void Overlap_NewBooking_StartsInsideEndsAfter_Throws409()
    {
        var rules = CreateRules();
        var room = AnyRoom();
        var existing = new[] { ExistingBooking(room.Id, new TimeOnly(10, 0), new TimeOnly(12, 0)) };
        var request = AnyRequest(room.Id, new TimeOnly(11, 0), new TimeOnly(13, 0));
        var error = Assert.Throws<ApiError>(() =>
            rules.ValidateCreation(request, room, Role.Teacher, existing));
        Assert.Equal(409, error.Status);
    }

    [Fact]
    public void Adjacent_NewBookingStartsExactlyAtExistingEnd_Passes()
    {
        var rules = CreateRules();
        var room = AnyRoom();
        var existing = new[] { ExistingBooking(room.Id, new TimeOnly(10, 0), new TimeOnly(11, 0)) };
        var request = AnyRequest(room.Id, new TimeOnly(11, 0), new TimeOnly(12, 0));
        var status = rules.ValidateCreation(request, room, Role.Teacher, existing);
        Assert.Equal(BookingStatus.Approved, status);
    }

    [Fact]
    public void Adjacent_NewBookingEndsExactlyAtExistingStart_Passes()
    {
        var rules = CreateRules();
        var room = AnyRoom();
        var existing = new[] { ExistingBooking(room.Id, new TimeOnly(11, 0), new TimeOnly(12, 0)) };
        var request = AnyRequest(room.Id, new TimeOnly(10, 0), new TimeOnly(11, 0));
        var status = rules.ValidateCreation(request, room, Role.Teacher, existing);
        Assert.Equal(BookingStatus.Approved, status);
    }

    [Fact]
    public void Overlap_WithCancelledBooking_IsAllowed()
    {
        var rules = CreateRules();
        var room = AnyRoom();
        var existing = new[] {
            ExistingBooking(room.Id, new TimeOnly(10, 0), new TimeOnly(11, 0), BookingStatus.Cancelled)
        };
        var request = AnyRequest(room.Id, new TimeOnly(10, 0), new TimeOnly(11, 0));
        var status = rules.ValidateCreation(request, room, Role.Teacher, existing);
        Assert.Equal(BookingStatus.Approved, status);
    }

    [Fact]
    public void Overlap_WithRejectedBooking_IsAllowed()
    {
        var rules = CreateRules();
        var room = AnyRoom();
        var existing = new[] {
            ExistingBooking(room.Id, new TimeOnly(10, 0), new TimeOnly(11, 0), BookingStatus.Rejected)
        };
        var request = AnyRequest(room.Id, new TimeOnly(10, 0), new TimeOnly(11, 0));
        var status = rules.ValidateCreation(request, room, Role.Teacher, existing);
        Assert.Equal(BookingStatus.Approved, status);
    }

    [Fact]
    public void Teacher_Cannot_Book_Another_Room_At_The_Same_Time()
    {
        var existing = ExistingBooking(2, new TimeOnly(10, 0), new TimeOnly(11, 0));
        var error = Assert.Throws<ApiError>(() => BookingRules.EnsureTeacherAvailable(
            [existing], existing.UserId, Tomorrow, new TimeOnly(10, 30), new TimeOnly(11, 30)));
        Assert.Equal(409, error.Status);
    }

    [Fact]
    public void Another_Teacher_Can_Book_At_The_Same_Time()
    {
        var existing = ExistingBooking(2, new TimeOnly(10, 0), new TimeOnly(11, 0));
        BookingRules.EnsureTeacherAvailable([existing], existing.UserId + 1,
            Tomorrow, existing.Start, existing.End);
    }
    [Fact]
    public void Overlap_WithPendingBooking_Throws409()
    {
        var rules = CreateRules();
        var room = AnyRoom();
        var existing = new[] {
            ExistingBooking(room.Id, new TimeOnly(10, 0), new TimeOnly(11, 0), BookingStatus.Pending)
        };
        var request = AnyRequest(room.Id, new TimeOnly(10, 0), new TimeOnly(11, 0));
        var error = Assert.Throws<ApiError>(() =>
            rules.ValidateCreation(request, room, Role.Teacher, existing));
        Assert.Equal(409, error.Status);
    }

    [Fact]
    public void Teacher_Adjacent_Booking_Is_Allowed()
    {
        var existing = ExistingBooking(2, new TimeOnly(10, 0), new TimeOnly(11, 0));
        BookingRules.EnsureTeacherAvailable([existing], existing.UserId, Tomorrow,
            new TimeOnly(11, 0), new TimeOnly(12, 0));
    }

    [Fact]
    public void Teacher_Empty_Bookings_Is_Allowed()
    {
        BookingRules.EnsureTeacherAvailable([], 1, Tomorrow, new TimeOnly(10, 0), new TimeOnly(11, 0));
    }

    [Fact]
    public void Teacher_Same_Time_Different_Date_Is_Allowed()
    {
        var existing = ExistingBooking(2, new TimeOnly(10, 0), new TimeOnly(11, 0));
        BookingRules.EnsureTeacherAvailable([existing], existing.UserId, Tomorrow.AddDays(1),
            new TimeOnly(10, 0), new TimeOnly(11, 0));
    }
    [Fact]
    public void Overlap_NewBooking_Inside_Existing_Throws409()
    {
        var rules = CreateRules();
        var room = AnyRoom();
        var existing = new[] { ExistingBooking(room.Id, new TimeOnly(10, 0), new TimeOnly(11, 0)) };
        var request = AnyRequest(room.Id, new TimeOnly(10, 15), new TimeOnly(10, 45));
        var error = Assert.Throws<ApiError>(() =>
            rules.ValidateCreation(request, room, Role.Teacher, existing));
        Assert.Equal(409, error.Status);
    }

    [Fact]
    public void Teacher_Conflict_With_Second_Booking_Is_Rejected()
    {
        var bookings = new[]
        {
            ExistingBooking(2, new TimeOnly(12, 0), new TimeOnly(13, 0)),
            ExistingBooking(3, new TimeOnly(10, 0), new TimeOnly(11, 0))
        };
        var error = Assert.Throws<ApiError>(() => BookingRules.EnsureTeacherAvailable(
            bookings, 1, Tomorrow, new TimeOnly(10, 30), new TimeOnly(11, 30)));
        Assert.Equal(409, error.Status);
    }

}