using System.Collections.Specialized;
using System.Text;
using Terminal.Gui.Drawing;
using Terminal.Gui.ViewBase;
using Terminal.Gui.Views;

namespace Factory.Cli.Tui;

/// <summary>A <see cref="ListView"/> source whose rows are coloured <see cref="Span"/>s.</summary>
public sealed class SpanListSource(IReadOnlyList<List<Span>> rows) : IListDataSource
{
    public int Count => rows.Count;
    public int MaxItemLength => rows.Select(r => r.Sum(s => s.Text.Length)).DefaultIfEmpty(0).Max();
    public bool SuspendCollectionChangedEvent { get; set; }
#pragma warning disable CS0067 // The rows never change; a new source replaces them.
    public event NotifyCollectionChangedEventHandler? CollectionChanged;
#pragma warning restore CS0067

    public bool IsMarked(int item) => false;
    public void SetMark(int item, bool value) { }
    public System.Collections.IList ToList() => rows.Select(r => string.Concat(r.Select(s => s.Text))).ToList();
    public bool RenderMark(ListView listView, int item, int row, bool isMarked, bool markMultiple) => false;
    public void Dispose() { }

    public void Render(ListView listView, bool selected, int item, int col, int row, int width, int viewportX)
    {
        var bg = selected ? Palette.Selection(listView.HasFocus) : Palette.Base;
        listView.Move(col, row);
        var skip = viewportX;
        var left = width;
        foreach (var span in rows[item])
        {
            var text = span.Text;
            if (skip > 0)
            {
                var cut = Math.Min(skip, text.Length);
                text = text[cut..];
                skip -= cut;
            }
            if (text.Length == 0 || left <= 0) continue;
            if (text.Length > left) text = text[..left];
            listView.SetAttribute(Palette.Attr(span.Tone, bg));
            listView.AddStr(text);
            left -= text.Length;
        }
        if (left > 0)
        {
            listView.SetAttribute(Palette.Attr(Tone.Text, bg));
            listView.AddStr(new string(' ', left));
        }
    }
}

/// <summary>Lines of coloured <see cref="Span"/>s, word-wrapped to the view's width.</summary>
public sealed class SpanView : View
{
    IReadOnlyList<List<Span>> lines = [];

    public IReadOnlyList<List<Span>> Lines
    {
        get => lines;
        set
        {
            lines = value;
            SetNeedsDraw();
        }
    }

    /// <summary>How many rows <see cref="Lines"/> take at <paramref name="width"/>.</summary>
    public int RowsAt(int width) => lines.Sum(l => Wrap(l, width).Count);

    protected override bool OnDrawingContent(DrawContext? context)
    {
        var width = Viewport.Width;
        var y = 0;
        foreach (var line in lines)
            foreach (var row in Wrap(line, width))
            {
                if (y >= Viewport.Height) return true;
                Move(0, y++);
                var used = 0;
                foreach (var (text, tone) in row)
                {
                    SetAttribute(Palette.Attr(tone, Palette.Base));
                    AddStr(text);
                    used += text.Length;
                }
                if (used < width)
                {
                    SetAttribute(Palette.Attr(Tone.Text, Palette.Base));
                    AddStr(new string(' ', width - used));
                }
            }
        for (; y < Viewport.Height; y++)
        {
            Move(0, y);
            SetAttribute(Palette.Attr(Tone.Text, Palette.Base));
            AddStr(new string(' ', width));
        }
        return true;
    }

    const char NoBreak = '\u00A0';

    /// <summary>Text that <see cref="Wrap"/> keeps on one row; its spaces show as plain ones.</summary>
    public static string Whole(string text) => text.Replace(' ', NoBreak);

    /// <summary>Breaks one line of spans into rows no wider than <paramref name="width"/>, at spaces where it can.</summary>
    public static List<List<(string Text, Tone Tone)>> Wrap(List<Span> line, int width)
    {
        var chars = line.SelectMany(s => s.Text.Select(c => (c, s.Tone))).ToList();
        var rows = new List<List<(string, Tone)>>();
        if (width <= 0) return rows;
        var start = 0;
        do
        {
            var end = Math.Min(chars.Count, start + width);
            if (end < chars.Count)
            {
                var space = chars.FindLastIndex(end - 1, end - start, x => x.c == ' ');
                if (space > start) end = space;
            }
            rows.Add(Runs(chars, start, end));
            start = end;
            while (start < chars.Count && chars[start].c == ' ' && start > 0) start++;
        } while (start < chars.Count);
        return rows;
    }

    static List<(string, Tone)> Runs(List<(char c, Tone Tone)> chars, int from, int to)
    {
        var runs = new List<(string, Tone)>();
        var sb = new StringBuilder();
        Tone? tone = null;
        for (var i = from; i < to; i++)
        {
            if (tone is { } t && t != chars[i].Tone)
            {
                runs.Add((sb.ToString(), t));
                sb.Clear();
            }
            tone = chars[i].Tone;
            sb.Append(chars[i].c == NoBreak ? ' ' : chars[i].c);
        }
        if (tone is { } last) runs.Add((sb.ToString(), last));
        return runs;
    }
}
