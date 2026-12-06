using BookingApi;
using Microsoft.Extensions.Time.Testing;

namespace GubkinUnitTests;

public class SlotRulesTests
{
    private static readonly DateOnly Tomorrow = new(2026, 12, 3);

    private static BookingRules RulesAtFixedCampusTime()
    {
        var clock = new FakeTimeProvider(new DateTimeOffset(2026, 12, 2, 6, 0, 0, TimeSpan.Zero));
        return new BookingRules(clock);
    }

    [Fact]
    public void Duration_Of_30_Minutes_Is_Allowed()
    {
        var rules = RulesAtFixedCampusTime();
        rules.ValidateSlot(Tomorrow, new TimeOnly(10, 0), new TimeOnly(10, 30));
    }

    [Fact]
    public void Duration_Below_30_Minutes_Is_Rejected()
    {
        var rules = RulesAtFixedCampusTime();
        var error = Assert.Throws<ApiError>(() =>
            rules.ValidateSlot(Tomorrow, new TimeOnly(10, 0), new TimeOnly(10, 15)));
        Assert.Equal(400, error.Status);
    }

    [Fact]
    public void Duration_Of_4_Hours_Is_Allowed()
    {
        var rules = RulesAtFixedCampusTime();
        rules.ValidateSlot(Tomorrow, new TimeOnly(10, 0), new TimeOnly(14, 0));
    }

    [Fact]
    public void Duration_Above_4_Hours_Is_Rejected()
    {
        var rules = RulesAtFixedCampusTime();
        var error = Assert.Throws<ApiError>(() =>
            rules.ValidateSlot(Tomorrow, new TimeOnly(10, 0), new TimeOnly(14, 15)));
        Assert.Equal(400, error.Status);
    }

    [Fact]
    public void End_Not_After_Start_Is_Rejected()
    {
        var rules = RulesAtFixedCampusTime();
        Assert.Throws<ApiError>(() =>
            rules.ValidateSlot(Tomorrow, new TimeOnly(10, 0), new TimeOnly(10, 0)));
        Assert.Throws<ApiError>(() =>
            rules.ValidateSlot(Tomorrow, new TimeOnly(11, 0), new TimeOnly(10, 0)));
    }

    [Fact]
    public void Time_Off_15_Minute_Grid_Is_Rejected()
    {
        var rules = RulesAtFixedCampusTime();
        var error = Assert.Throws<ApiError>(() =>
            rules.ValidateSlot(Tomorrow, new TimeOnly(10, 5), new TimeOnly(11, 0)));
        Assert.Equal(400, error.Status);
    }
    [Fact]
    public void Duration_29_Minutes_Is_Rejected()
    {
        var rules = RulesAtFixedCampusTime();
        var error = Assert.Throws<ApiError>(() =>
            rules.ValidateSlot(Tomorrow, new TimeOnly(10, 0), new TimeOnly(10, 29)));
        Assert.Equal(400, error.Status);
    }

    [Fact]
    public void Duration_4_Hours_1_Minute_Is_Rejected()
    {
        var rules = RulesAtFixedCampusTime();
        var error = Assert.Throws<ApiError>(() =>
            rules.ValidateSlot(Tomorrow, new TimeOnly(10, 0), new TimeOnly(14, 1)));
        Assert.Equal(400, error.Status);
    }

    [Fact]
    public void End_Off_15_Minute_Grid_Is_Rejected()
    {
        var rules = RulesAtFixedCampusTime();
        var error = Assert.Throws<ApiError>(() =>
            rules.ValidateSlot(Tomorrow, new TimeOnly(10, 0), new TimeOnly(11, 5)));
        Assert.Equal(400, error.Status);
    }
}