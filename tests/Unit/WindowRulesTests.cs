using BookingApi;
using Microsoft.Extensions.Time.Testing;

namespace GubkinUnitTests;

public class WindowRulesTests
{
    private static readonly DateOnly Today = new(2026, 12, 2);
    private static readonly DateOnly Sunday = new(2026, 12, 6);
    private static readonly DateOnly Plus14Days = new(2026, 12, 16);
    private static readonly DateOnly Plus15Days = new(2026, 12, 17);

    private static BookingRules CreateRules()
    {
        var clock = new FakeTimeProvider(new DateTimeOffset(2026, 12, 2, 6, 0, 0, TimeSpan.Zero));
        return new BookingRules(clock);
    }

    [Fact]
    public void Start_Before_08_30_Is_Rejected()
    {
        var rules = CreateRules();
        var error = Assert.Throws<ApiError>(() =>
            rules.ValidateSlot(Today.AddDays(1), new TimeOnly(8, 15), new TimeOnly(9, 45)));
        Assert.Equal(400, error.Status);
    }

    [Fact]
    public void First_Pair_At_08_30_Is_Allowed()
    {
        CreateRules().ValidateSlot(Today.AddDays(1), new TimeOnly(8, 30), new TimeOnly(10, 0));
    }

    [Fact]
    public void End_After_21_00_Is_Rejected()
    {
        var rules = CreateRules();
        var error = Assert.Throws<ApiError>(() =>
            rules.ValidateSlot(Today.AddDays(1), new TimeOnly(20, 0), new TimeOnly(21, 15)));
        Assert.Equal(400, error.Status);
    }

    [Fact]
    public void Sunday_Is_Rejected()
    {
        var rules = CreateRules();
        var error = Assert.Throws<ApiError>(() =>
            rules.ValidateSlot(Sunday, new TimeOnly(10, 0), new TimeOnly(11, 0)));
        Assert.Equal(400, error.Status);
    }

    [Fact]
    public void Past_Slot_Is_Rejected()
    {
        var rules = CreateRules();
        var error = Assert.Throws<ApiError>(() =>
            rules.ValidateSlot(Today, new TimeOnly(8, 30), new TimeOnly(10, 0)));
        Assert.Equal(400, error.Status);
    }

    [Fact]
    public void Beyond_14_Days_Is_Rejected()
    {
        var rules = CreateRules();
        var error = Assert.Throws<ApiError>(() =>
            rules.ValidateSlot(Plus15Days, new TimeOnly(10, 0), new TimeOnly(11, 0)));
        Assert.Equal(400, error.Status);
    }

    [Fact]
    public void Exactly_14_Days_Ahead_Is_Allowed()
    {
        var rules = CreateRules();
        rules.ValidateSlot(Plus14Days, new TimeOnly(10, 0), new TimeOnly(11, 0));
    }
    [Fact]
    public void Start_At_08_29_Is_Rejected()
    {
        var rules = CreateRules();
        var error = Assert.Throws<ApiError>(() =>
            rules.ValidateSlot(Today.AddDays(1), new TimeOnly(8, 29), new TimeOnly(9, 29)));
        Assert.Equal(400, error.Status);
    }

    [Fact]
    public void End_At_21_00_Is_Allowed()
    {
        CreateRules().ValidateSlot(Today.AddDays(1), new TimeOnly(20, 0), new TimeOnly(21, 0));
    }

    [Fact]
    public void End_At_21_01_Is_Rejected()
    {
        var rules = CreateRules();
        var error = Assert.Throws<ApiError>(() =>
            rules.ValidateSlot(Today.AddDays(1), new TimeOnly(20, 0), new TimeOnly(21, 1)));
        Assert.Equal(400, error.Status);
    }

    [Fact]
    public void Yesterday_Is_Rejected()
    {
        var rules = CreateRules();
        var error = Assert.Throws<ApiError>(() =>
            rules.ValidateSlot(Today.AddDays(-1), new TimeOnly(10, 0), new TimeOnly(11, 0)));
        Assert.Equal(400, error.Status);
    }
    [Fact]
    public void Slot_Starting_Exactly_Now_Is_Allowed()
    {
        CreateRules().ValidateSlot(Today, new TimeOnly(9, 0), new TimeOnly(10, 0));
    }
}