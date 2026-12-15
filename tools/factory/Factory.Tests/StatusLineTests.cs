using Factory.Cli.Tui;
using Lasts = Factory.Cli.Tui.StatusLine.Lasts;

namespace Factory.Tests;

// The bottom line of `factory view`: which messages give the key legend back, and when.
public class StatusLineTests
{
    [Fact]
    public void A_note_clears_on_the_next_key()
    {
        var s = new StatusLine();
        s.Show("Reloaded.", Lasts.KeyOrTimeout);
        Assert.True(s.KeyPressed());
        Assert.Equal("", s.Message);
        Assert.False(s.KeyPressed());
    }

    [Fact]
    public void A_note_clears_when_its_own_timeout_runs_out()
    {
        var s = new StatusLine();
        var first = s.Show("No earlier item.", Lasts.KeyOrTimeout);
        var second = s.Show("Only tasks have labels.", Lasts.KeyOrTimeout);
        // The first note's timer must not cut the second short.
        Assert.False(s.TimedOut(first));
        Assert.Equal("Only tasks have labels.", s.Message);
        Assert.True(s.TimedOut(second));
        Assert.Equal("", s.Message);
    }

    [Fact]
    public void An_error_stays_until_a_key_whatever_the_time()
    {
        var s = new StatusLine();
        var n = s.Show("decision-9 is not in this workspace", Lasts.Key);
        Assert.False(s.TimedOut(n));
        Assert.Equal("decision-9 is not in this workspace", s.Message);
        Assert.True(s.KeyPressed());
        Assert.Equal("", s.Message);
    }

    [Fact]
    public void Progress_stays_until_replaced()
    {
        var s = new StatusLine();
        var n = s.Show("Running backlog task edit T-1", Lasts.Replaced);
        Assert.False(s.KeyPressed());
        Assert.False(s.TimedOut(n));
        s.Show("Done.", Lasts.KeyOrTimeout);
        Assert.True(s.KeyPressed());
    }
}
