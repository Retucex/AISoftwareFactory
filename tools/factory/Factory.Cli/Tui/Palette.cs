using Terminal.Gui.Drawing;
using Attribute = Terminal.Gui.Drawing.Attribute;

namespace Factory.Cli.Tui;

/// <summary>
/// Rosé Pine (main variant, https://rosepinetheme.com/palette/) for the work
/// view: the colours <see cref="Tone"/> roles map to, and the scheme every view uses.
/// </summary>
public static class Palette
{
    public static readonly Color Base = new("#191724");
    public static readonly Color Surface = new("#1f1d2e");
    public static readonly Color Overlay = new("#26233a");
    public static readonly Color Muted = new("#6e6a86");
    public static readonly Color Subtle = new("#908caa");
    public static readonly Color Text = new("#e0def4");
    public static readonly Color Love = new("#eb6f92");
    public static readonly Color Gold = new("#f6c177");
    public static readonly Color Rose = new("#ebbcba");
    public static readonly Color Pine = new("#31748f");
    public static readonly Color Foam = new("#9ccfd8");
    public static readonly Color Iris = new("#c4a7e7");
    public static readonly Color HighlightLow = new("#21202e");
    public static readonly Color HighlightMed = new("#403d52");
    public static readonly Color HighlightHigh = new("#524f67");

    public static Color Of(Tone tone) => tone switch
    {
        Tone.Text => Text,
        Tone.Title => Text,
        Tone.Muted => Muted,
        Tone.Subtle => Subtle,
        Tone.Kind => Pine,
        Tone.Id => Iris,
        Tone.Relation => Rose,
        Tone.Label => Foam,
        Tone.Todo => Foam,
        Tone.Doing => Gold,
        Tone.Done => Pine,
        Tone.Problem => Love,
        Tone.High => Love,
        Tone.Medium => Gold,
        Tone.Low => Subtle,
        Tone.Key => Gold,
        _ => Text,
    };

    public static Attribute Attr(Tone tone, Color background) =>
        new(Of(tone), background, tone == Tone.Title ? TextStyle.Bold : TextStyle.None);

    /// <summary>The scheme for the window and every view in it.</summary>
    public static Scheme Scheme { get; } = new(new Attribute(Text, Base))
    {
        Focus = new Attribute(Text, HighlightMed),
        HotNormal = new Attribute(Rose, Base),
        HotFocus = new Attribute(Rose, HighlightMed),
        Active = new Attribute(Text, HighlightMed),
        HotActive = new Attribute(Rose, HighlightMed),
        Highlight = new Attribute(Text, HighlightLow),
        Editable = new Attribute(Text, Overlay),
        ReadOnly = new Attribute(Subtle, Base),
        Disabled = new Attribute(Muted, Base),
    };

    /// <summary>The selected row's background: brighter when its list has focus.</summary>
    public static Color Selection(bool focused) => focused ? HighlightMed : HighlightLow;
}
