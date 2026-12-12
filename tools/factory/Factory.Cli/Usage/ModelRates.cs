namespace Factory.Cli.Usage;

/// <summary>
/// Price multipliers relative to a model's own base input price, so a weighted
/// total survives list-price changes. STACK SPECIFIC: the table holds the
/// model families this toolkit has been measured on; add a row for any other.
/// </summary>
public sealed record ModelRates(double Input, double CacheWrite5m, double CacheWrite1h, double CacheRead, double Output)
{
    // Anthropic list prices, read 2026-12-11 (knowledge/research/benchmarking-token-usage.md),
    // checked 2026-12-12 against Claude Code cost-state totals: Opus 5.5 at $4/M base matches to the cent.
    static readonly (string Prefix, ModelRates Rates)[] Known =
    [
        ("claude-opus-5", new(1, 1.25, 2, 0.05, 5)),
        ("claude-sonnet-5", new(1, 1.25, 2, 0.05, 5)),
        ("claude-", new(1, 1.25, 2, 0.1, 5)),
    ];

    /// <summary>Used for a model the table does not know; the report says so.</summary>
    public static readonly ModelRates Fallback = new(1, 1.25, 2, 0.1, 5);

    public static ModelRates? For(string model)
    {
        foreach (var (prefix, rates) in Known)
            if (model.StartsWith(prefix, StringComparison.Ordinal)) return rates;
        return null;
    }

    public double Weigh(UsageRow r) =>
        r.Input * Input + r.CacheWrite5m * CacheWrite5m + r.CacheWrite1h * CacheWrite1h
        + r.CacheRead * CacheRead + r.Output * Output;
}
