using Factory.Cli;

namespace Factory.Tests;

public class FlatYamlTests
{
    [Theory]
    [InlineData("toolkit: 0.1.0\n", "0.1.0")]
    [InlineData("# toolkit: 9\ntoolkit: 0.1.0\n", "0.1.0")]
    [InlineData("toolkit: 0.1.0   # a comment\n", "0.1.0")]
    [InlineData("toolkit: \"0.1.0\"\r\n", "0.1.0")]
    [InlineData("toolkit: '0.1.0'\n", "0.1.0")]
    [InlineData("toolkit:\n", "")]
    [InlineData("toolkit: a#b\n", "a#b")]
    public void Reads_a_top_level_scalar(string text, string expected) =>
        Assert.Equal(expected, FlatYaml.GetScalar(text, "toolkit"));

    [Theory]
    [InlineData("node: 22\n")]
    [InlineData("packages:\n  toolkit: 0.1.0\n")]
    [InlineData("  - toolkit: 0.1.0\n")]
    public void Ignores_other_and_nested_keys(string text) =>
        Assert.Null(FlatYaml.GetScalar(text, "toolkit"));

    [Fact]
    public void Takes_the_first_match() =>
        Assert.Equal("1", FlatYaml.GetScalar("toolkit: 1\ntoolkit: 2\n", "toolkit"));
}
