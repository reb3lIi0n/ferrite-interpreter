namespace Ferrite.Lexemes.UnitTests;

public class TextScannerTest
{
    [Fact]
    public void Peek_returns_current_char_by_default()
    {
        TextScanner scanner = new("ab");

        char actual = scanner.Peek();

        Assert.Equal('a', actual);
    }

    [Theory]
    [InlineData("abc", 0, 'a')]
    [InlineData("abc", 1, 'b')]
    [InlineData("abc", 2, 'c')]
    [InlineData("abc", 3, '\0')]
    [InlineData("abc", 100, '\0')]
    [InlineData("", 0, '\0')]
    public void Peek_looks_ahead_by_offset_and_returns_nul_past_the_end(string text, int offset, char expected)
    {
        TextScanner scanner = new(text);

        char actual = scanner.Peek(offset);

        Assert.Equal(expected, actual);
    }

    [Fact]
    public void Advance_moves_to_next_char()
    {
        TextScanner scanner = new("ab");

        scanner.Advance();

        Assert.Equal('b', scanner.Peek());
    }

    [Fact]
    public void Advance_at_end_does_nothing()
    {
        TextScanner scanner = new("a");
        scanner.Advance();

        scanner.Advance();

        Assert.True(scanner.IsEnd());
        Assert.Equal('\0', scanner.Peek());
        Assert.True(scanner.IsEnd(0));
    }

    [Theory]
    [InlineData("", 0, true)]
    [InlineData("abc", 0, false)]
    [InlineData("abc", 2, false)]
    [InlineData("abc", 3, true)]
    [InlineData("abc", 100, true)]
    [InlineData("\0", 0, false)]
    [InlineData("\0", 1, true)]
    public void IsEnd_checks_position_with_offset(string text, int offset, bool expected)
    {
        TextScanner scanner = new(text);

        bool actual = scanner.IsEnd(offset);

        Assert.Equal(expected, actual);
    }

    [Fact]
    public void IsEnd_is_false_for_real_nul_char()
    {
        TextScanner scanner = new("\0");

        bool actual = scanner.IsEnd();

        Assert.False(actual);
    }
}