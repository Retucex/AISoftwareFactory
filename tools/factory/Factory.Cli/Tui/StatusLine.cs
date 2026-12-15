namespace Factory.Cli.Tui;

/// <summary>
/// What the bottom line of `factory view` shows: a message, or the key legend
/// when <see cref="Message"/> is empty. A message lasts as its <see cref="Lasts"/>
/// says, so a one-off note does not hide the legend for good.
/// Free of Terminal.Gui, so it stays testable; <see cref="ViewApp"/> runs the timer.
/// </summary>
public sealed class StatusLine
{
    /// <summary>How long a message stays.</summary>
    public enum Lasts
    {
        /// <summary>Until the next key press: a message the user must read, such as an error.</summary>
        Key,
        /// <summary>Until the next key press or its timeout, whichever comes first: a one-off note.</summary>
        KeyOrTimeout,
        /// <summary>Until another message replaces it: progress, such as a running update.</summary>
        Replaced,
    }

    Lasts lasts;
    int shown;

    public string Message { get; private set; } = "";

    /// <summary>Shows <paramref name="message"/> (empty: the legend); returns its number for <see cref="TimedOut"/>.</summary>
    public int Show(string message, Lasts lasts)
    {
        Message = message;
        this.lasts = lasts;
        return ++shown;
    }

    /// <summary>A key was pressed: a message that lasts until one goes. True when the line changed.</summary>
    public bool KeyPressed() => Clear(lasts is Lasts.Key or Lasts.KeyOrTimeout);

    /// <summary>The timeout of message <paramref name="number"/> ran out. True when the line changed.</summary>
    public bool TimedOut(int number) => Clear(number == shown && lasts == Lasts.KeyOrTimeout);

    bool Clear(bool due)
    {
        if (!due || Message.Length == 0) return false;
        Message = "";
        return true;
    }
}
