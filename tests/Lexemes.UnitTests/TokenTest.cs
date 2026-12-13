namespace Ferrite.Lexemes.UnitTests;

public class TokenTest
{
    [Theory]
    [MemberData(nameof(GetEqualsData))]
    public void Equals_compares_type_and_value(Token left, Token right, bool expected)
    {
        bool actual = left.Equals(right);

        Assert.Equal(expected, actual);
    }

    [Theory]
    [MemberData(nameof(GetOtherObjectsData))]
    public void Equals_returns_false_for_other_objects(object? other)
    {
        Token token = new(TokenType.Fn);

        bool actual = token.Equals(other);

        Assert.False(actual);
    }

    [Theory]
    [MemberData(nameof(GetEqualTokensData))]
    public void Equal_tokens_have_equal_hash_codes(Token left, Token right)
    {
        int leftHash = left.GetHashCode();

        int rightHash = right.GetHashCode();

        Assert.Equal(leftHash, rightHash);
    }

    [Theory]
    [MemberData(nameof(GetToStringData))]
    public void Formats_token_as_type_and_value(Token token, string expected)
    {
        string actual = token.ToString();

        Assert.Equal(expected, actual);
    }

    public static TheoryData<Token, Token, bool> GetEqualsData()
    {
        return new TheoryData<Token, Token, bool>
        {
            { new Token(TokenType.Fn), new Token(TokenType.Fn), true },
            { new Token(TokenType.Identifier, "a"), new Token(TokenType.Identifier, "a"), true },
            { new Token(TokenType.IntLiteral, 5), new Token(TokenType.IntLiteral, 5), true },
            { new Token(TokenType.Identifier, "a"), new Token(TokenType.Identifier, "b"), false },
            { new Token(TokenType.IntLiteral, 5), new Token(TokenType.IntLiteral, 6), false },
            { new Token(TokenType.Identifier, "a"), new Token(TokenType.StringLiteral, "a"), false },
            { new Token(TokenType.Plus), new Token(TokenType.Minus), false },

            // Токен без значения и токен со значением.
            { new Token(TokenType.Identifier), new Token(TokenType.Identifier, "a"), false },
            { new Token(TokenType.Identifier, "a"), new Token(TokenType.Identifier), false },

            // Строка "5" и число 5 никогда не равны.
            { new Token(TokenType.IntLiteral, 5), new Token(TokenType.IntLiteral, "5"), false },
        };
    }

    public static TheoryData<object?> GetOtherObjectsData()
    {
        return new TheoryData<object?>
        {
            { "fn" },
            { 5 },
            { null },
        };
    }

    public static TheoryData<Token, Token> GetEqualTokensData()
    {
        return new TheoryData<Token, Token>
        {
            { new Token(TokenType.Fn), new Token(TokenType.Fn) },
            { new Token(TokenType.Identifier, "abc"), new Token(TokenType.Identifier, "abc") },
            { new Token(TokenType.IntLiteral, 42), new Token(TokenType.IntLiteral, 42) },
        };
    }

    public static TheoryData<Token, string> GetToStringData()
    {
        return new TheoryData<Token, string>
        {
            { new Token(TokenType.Identifier, "foo"), "Identifier (foo)" },
            { new Token(TokenType.IntLiteral, 42), "IntLiteral (42)" },
            { new Token(TokenType.StringLiteral, "s"), "StringLiteral (s)" },
            { new Token(TokenType.Error, "_"), "Error (_)" },
            { new Token(TokenType.Plus), "Plus" },
            { new Token(TokenType.EndOfFile), "EndOfFile" },
        };
    }
}