using System.Globalization;

namespace Ferrite.Lexemes;

/// <summary>
/// Значение токена: строка или целое число. Строка никогда не равна числу.
/// </summary>
public class TokenValue
{
    private readonly object _value;

    /// <summary>
    /// Создаёт строковое значение.
    /// </summary>
    /// <exception cref="ArgumentNullException">Значение равно null.</exception>
    public TokenValue(string value)
    {
        ArgumentNullException.ThrowIfNull(value);
        _value = value;
    }

    /// <summary>
    /// Создаёт целочисленное значение.
    /// </summary>
    public TokenValue(int value)
    {
        _value = value;
    }

    /// <summary>
    /// Возвращает целое число. Строку не разбирает.
    /// </summary>
    /// <exception cref="InvalidOperationException">Значение является строкой.</exception>
    public int ToInt()
    {
        if (_value is int number)
        {
            return number;
        }

        throw new InvalidOperationException("Значение токена не является целым числом.");
    }

    /// <summary>
    /// Возвращает значение в виде строки.
    /// </summary>
    public override string ToString()
    {
        return _value is int number ? number.ToString(CultureInfo.InvariantCulture) : (string)_value;
    }

    /// <summary>
    /// Сравнивает значения. Строка и число всегда различны.
    /// </summary>
    public override bool Equals(object? obj)
    {
        return obj is TokenValue other && _value.Equals(other._value);
    }

    /// <summary>
    /// Возвращает хеш значения.
    /// </summary>
    public override int GetHashCode()
    {
        return _value.GetHashCode();
    }
}