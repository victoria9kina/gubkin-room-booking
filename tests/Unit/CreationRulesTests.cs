using BookingApi;
using Microsoft.Extensions.Time.Testing;

namespace GubkinUnitTests;

public class CreationRulesTests
{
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

    [Fact]
    public void Attendees_Above_Room_Capacity_Rejected()
    {
        var rules = CreateRules();
        var error = Assert.Throws<ApiError>(() =>
            rules.ValidateCreation(Request(attendees: 11), AnyRoom(), Role.Teacher, []));
        Assert.Equal(400, error.Status);
    }

    [Fact]
    public void Attendees_Zero_Rejected()
    {
        var rules = CreateRules();
        var error = Assert.Throws<ApiError>(() =>
            rules.ValidateCreation(Request(attendees: 0), AnyRoom(), Role.Teacher, []));
        Assert.Equal(400, error.Status);
    }

    [Fact]
    public void Empty_Purpose_Rejected()
    {
        var rules = CreateRules();
        var error = Assert.Throws<ApiError>(() =>
            rules.ValidateCreation(Request(purpose: "   "), AnyRoom(), Role.Teacher, []));
        Assert.Equal(400, error.Status);
    }

    [Fact]
    public void Teacher_Creation_Is_Approved_Immediately()
    {
        var rules = CreateRules();
        var status = rules.ValidateCreation(Request(), AnyRoom(), Role.Teacher, []);
        Assert.Equal(BookingStatus.Approved, status);
    }

    [Fact]
    public void Student_Creation_Is_Forbidden()
    {
        var rules = CreateRules();
        var error = Assert.Throws<ApiError>(() =>
            rules.ValidateCreation(Request(), AnyRoom(), Role.Student, []));
        Assert.Equal(403, error.Status);
    }

    [Fact]
    public void Admin_Creation_Is_Forbidden()
    {
        var rules = CreateRules();
        var error = Assert.Throws<ApiError>(() =>
            rules.ValidateCreation(Request(), AnyRoom(), Role.Admin, []));
        Assert.Equal(403, error.Status);
    }
    [Fact]
    public void Attendees_Equal_To_Capacity_Is_Allowed()
    {
        var rules = CreateRules();
        var status = rules.ValidateCreation(Request(attendees: 10), AnyRoom(capacity: 10), Role.Teacher, []);
        Assert.Equal(BookingStatus.Approved, status);
    }
    [Fact]
    public void Attendees_Null_Is_Accepted_By_Rules()
    {
        var rules = CreateRules();
        var request = new BookingRequest(1, Tomorrow, new TimeOnly(10, 0), new TimeOnly(11, 0), "Лекция", null);
        var status = rules.ValidateCreation(request, AnyRoom(), Role.Teacher, []);
        Assert.Equal(BookingStatus.Approved, status);
    }

    [Fact]
    public void Teacher_Cannot_Book_At_07_00_On_December_31()
    {
        var clock = new FakeTimeProvider(new DateTimeOffset(2026, 12, 30, 6, 0, 0, TimeSpan.Zero));
        var rules = new BookingRules(clock);
        var request = new BookingRequest(1, new DateOnly(2026, 12, 31),
            new TimeOnly(7, 0), new TimeOnly(8, 30), "Лекция", 5);

        var error = Assert.Throws<ApiError>(() =>
            rules.ValidateCreation(request, AnyRoom(), Role.Teacher, []));

        // Intentionally incorrect expectation for the CI failure demo.
        Assert.Equal(409, error.Status);
        Assert.Contains("08:30", error.Message);
    }
}