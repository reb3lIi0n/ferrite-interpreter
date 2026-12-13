namespace Ferrite.Lexemes.UnitTests;

public class TokenValueTest
{
    [Theory]
    [MemberData(nameof(GetEqualsData))]
    public void Equals_compares_values(TokenValue left, TokenValue right, bool expected)
    {
        bool actual = left.Equals(right);

        Assert.Equal(expected, actual);
    }

    [Theory]
    [MemberData(nameof(GetOtherObjectsData))]
    public void Equals_returns_false_for_other_objects(object? other)
    {
        TokenValue value = new("a");

        bool actual = value.Equals(other);

        Assert.False(actual);
    }

    [Theory]
    [MemberData(nameof(GetEqualValuesData))]
    public void Equal_values_have_equal_hash_codes(TokenValue left, TokenValue right)
    {
        int leftHash = left.GetHashCode();

        int rightHash = right.GetHashCode();

        Assert.Equal(leftHash, rightHash);
    }

    [Theory]
    [MemberData(nameof(GetToStringData))]
    public void Formats_value_as_string(TokenValue value, string expected)
    {
        string actual = value.ToString();

        Assert.Equal(expected, actual);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(42)]
    [InlineData(int.MaxValue)]
    public void ToInt_returns_stored_integer(int number)
    {
        TokenValue value = new(number);

        int actual = value.ToInt();

        Assert.Equal(number, actual);
    }

    [Theory]
    [InlineData("5")]
    [InlineData("abc")]
    public void ToInt_throws_for_string_value(string text)
    {
        TokenValue value = new(text);

        Exception? actual = Record.Exception(() => value.ToInt());

        Assert.IsType<InvalidOperationException>(actual);
    }

    [Fact]
    public void String_constructor_throws_for_null()
    {
        Exception? actual = Record.Exception(() => new TokenValue((string)null!));

        Assert.IsType<ArgumentNullException>(actual);
    }

    public static TheoryData<TokenValue, TokenValue, bool> GetEqualsData()
    {
        return new TheoryData<TokenValue, TokenValue, bool>
        {
            { new TokenValue("a"), new TokenValue("a"), true },
            { new TokenValue(""), new TokenValue(""), true },
            { new TokenValue(7), new TokenValue(7), true },
            { new TokenValue("a"), new TokenValue("b"), false },
            { new TokenValue(7), new TokenValue(8), false },

            // Строка и число никогда не равны.
            { new TokenValue("7"), new TokenValue(7), false },
            { new TokenValue(7), new TokenValue("7"), false },
        };
    }

    public static TheoryData<object?> GetOtherObjectsData()
    {
        return new TheoryData<object?>
        {
            { "a" },
            { 5 },
            { null },
        };
    }

    public static TheoryData<TokenValue, TokenValue> GetEqualValuesData()
    {
        return new TheoryData<TokenValue, TokenValue>
        {
            { new TokenValue("abc"), new TokenValue("abc") },
            { new TokenValue(42), new TokenValue(42) },
        };
    }

    public static TheoryData<TokenValue, string> GetToStringData()
    {
        return new TheoryData<TokenValue, string>
        {
            { new TokenValue("abc"), "abc" },
            { new TokenValue(""), "" },
            { new TokenValue(42), "42" },
            { new TokenValue(-7), "-7" },
        };
    }
}