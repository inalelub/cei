using backend.Services;

namespace backend.Tests.unit;

public class ElectionSettingsTests
{
    private static readonly DateTimeOffset Start = new(2027, 5, 1, 5, 0, 0, TimeSpan.Zero);
    private static readonly DateTimeOffset End = new(2027, 5, 1, 19, 0, 0, TimeSpan.Zero);
    private static readonly ElectionSettings Election = new() { Start = Start, End = End };

    [Fact]
    public void Voting_OpensExactlyAtStart()
    {
        Assert.False(Election.HasStarted(Start.AddTicks(-1)));
        Assert.True(Election.HasStarted(Start));
    }

    [Fact]
    public void Voting_ClosesExactlyAtEnd()
    {
        Assert.False(Election.HasEnded(End.AddTicks(-1)));
        Assert.True(Election.HasEnded(End));
    }

    [Theory]
    [InlineData("2027-05-01T05:00:00Z", "2027-05-01T19:00:00Z", true)]
    [InlineData("2027-05-01T19:00:00Z", "2027-05-01T05:00:00Z", false)] // end before start
    [InlineData("2027-05-01T05:00:00Z", "2027-05-01T05:00:00Z", false)] // empty period
    [InlineData("2027-05-01T07:00:00+02:00", "2027-05-01T19:00:00Z", false)] // start not UTC
    [InlineData("2027-05-01T05:00:00Z", "2027-05-01T21:00:00+02:00", false)] // end not UTC
    public void IsValid_RequiresAUtcPeriodThatStartsBeforeItEnds(string start, string end, bool expected)
    {
        var settings = new ElectionSettings { Start = DateTimeOffset.Parse(start), End = DateTimeOffset.Parse(end) };

        Assert.Equal(expected, settings.IsValid());
    }

    [Fact]
    public void IsValid_RejectsAnUnconfiguredPeriod()
    {
        Assert.False(new ElectionSettings().IsValid());
        Assert.False(new ElectionSettings { End = End }.IsValid());
        Assert.False(new ElectionSettings { Start = Start }.IsValid());
    }
}
