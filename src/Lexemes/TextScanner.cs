namespace Ferrite.Lexemes;

/// <summary>
/// Сканирует исходный код в виде строки, предоставляя операции Peek(N), Advance() и IsEnd(N).
/// </summary>
public class TextScanner
{
    private readonly string _input;
    private int _position;

    /// <summary>
    /// Создаёт сканер для исходного текста.
    /// </summary>
    public TextScanner(string input)
    {
        _input = input;
    }

    /// <summary>
    /// Читает на N символов вперёд от текущей позиции (по умолчанию N=0). За концом текста возвращает '\0',
    /// поэтому конец текста нужно проверять через <see cref="IsEnd"/>: символ NUL может быть в самом тексте.
    /// </summary>
    public char Peek(int n = 0)
    {
        return IsEnd(n) ? '\0' : _input[_position + n];
    }

    /// <summary>
    /// Сдвигает позицию на один символ вперёд. В конце текста ничего не делает.
    /// </summary>
    public void Advance()
    {
        if (_position < _input.Length)
        {
            _position++;
        }
    }

    /// <summary>
    /// Проверяет, что позиция на N символов вперёд (по умолчанию N=0) находится за концом текста.
    /// </summary>
    public bool IsEnd(int n = 0)
    {
        return _position + n >= _input.Length;
    }
}