using System.Text;

namespace Ferrite.Lexemes;

/// <summary>
/// Токен: тип и необязательное значение.
/// </summary>
public class Token
{
    /// <summary>
    /// Создаёт токен без значения.
    /// </summary>
    public Token(TokenType type)
    {
        Type = type;
    }

    /// <summary>
    /// Создаёт токен со строковым значением.
    /// </summary>
    public Token(TokenType type, string value)
    {
        Type = type;
        Value = new TokenValue(value);
    }

    /// <summary>
    /// Создаёт токен с целым значением.
    /// </summary>
    public Token(TokenType type, int value)
    {
        Type = type;
        Value = new TokenValue(value);
    }

    /// <summary>
    /// Тип токена.
    /// </summary>
    public TokenType Type { get; }

    /// <summary>
    /// Значение токена или null, если значения нет.
    /// </summary>
    public TokenValue? Value { get; }

    /// <summary>
    /// Сравнивает токены по типу и значению.
    /// </summary>
    public override bool Equals(object? obj)
    {
        if (obj is Token other)
        {
            return Type == other.Type && Equals(Value, other.Value);
        }

        return false;
    }

    /// <summary>
    /// Возвращает хеш от типа и значения.
    /// </summary>
    public override int GetHashCode()
    {
        return HashCode.Combine((int)Type, Value);
    }

    /// <summary>
    /// Форматирует токен в стиле "Type (Value)".
    /// </summary>
    public override string ToString()
    {
        StringBuilder sb = new();
        sb.Append(Type.ToString());
        if (Value != null)
        {
            sb.Append($" ({Value})");
        }

        return sb.ToString();
    }
}