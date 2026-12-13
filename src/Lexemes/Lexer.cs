using System.Globalization;
using System.Text;

namespace Ferrite.Lexemes;

/// <summary>
/// Лексический анализатор языка Ferrite. Читает текст посимвольно и только вперёд через <see cref="TextScanner"/>.
/// </summary>
public class Lexer
{
    /// <summary>
    /// Символ U+FEFF (BOM).
    /// </summary>
    private const char ByteOrderMark = (char)0xFEFF;

    /// <summary>
    /// Текст вместо некорректного UTF-8: один символ U+FFFD вне строки и комментария.
    /// </summary>
    private static readonly string RejectedSource = ((char)0xFFFD).ToString();

    private static readonly Dictionary<string, TokenType> Keywords = new()
    {
        { "else", TokenType.Else },
        { "false", TokenType.False },
        { "fn", TokenType.Fn },
        { "if", TokenType.If },
        { "let", TokenType.Let },
        { "new", TokenType.New },
        { "return", TokenType.Return },
        { "struct", TokenType.Struct },
        { "true", TokenType.True },
        { "while", TokenType.While },
    };

    private static readonly HashSet<string> ReservedWords =
    [
        "break", "const", "continue", "enum", "for", "impl", "in",
        "loop", "match", "mut", "null", "pub", "self", "use",
    ];

    private static readonly Dictionary<char, char> SimpleEscapes = new()
    {
        { 'n', '\n' },
        { 't', '\t' },
        { '"', '"' },
        { '\\', '\\' },
    };

    private static readonly Dictionary<char, TokenType> SingleCharTokens = new()
    {
        { '+', TokenType.Plus },
        { '*', TokenType.Multiply },
        { '/', TokenType.Divide },
        { '%', TokenType.Modulo },
        { '.', TokenType.Dot },
        { ',', TokenType.Comma },
        { ';', TokenType.Semicolon },
        { ':', TokenType.Colon },
        { '(', TokenType.OpenParenthesis },
        { ')', TokenType.CloseParenthesis },
        { '[', TokenType.OpenBracket },
        { ']', TokenType.CloseBracket },
        { '{', TokenType.OpenBrace },
        { '}', TokenType.CloseBrace },
    };

    private readonly TextScanner _scanner;

    /// <summary>
    /// Создаёт лексер для исходного текста. Символ U+FEFF (BOM) в начале текста пропускается.
    /// </summary>
    public Lexer(string code)
    {
        _scanner = new TextScanner(code);

        if (_scanner.Peek() == ByteOrderMark)
        {
            _scanner.Advance();
        }
    }

    /// <summary>
    /// Создаёт лексер для текста в кодировке UTF-8. Если байты некорректны, отвергается весь ввод (решение D4):
    /// первый токен Error со значением U+FFFD, затем EndOfFile. Файл нужно читать через File.ReadAllBytes,
    /// потому что File.ReadAllText скрывает ошибку.
    /// </summary>
    public static Lexer FromBytes(byte[] data)
    {
        UTF8Encoding strictEncoding = new(encoderShouldEmitUTF8Identifier: false, throwOnInvalidBytes: true);
        try
        {
            return new Lexer(strictEncoding.GetString(data));
        }
        catch (DecoderFallbackException)
        {
            return new Lexer(RejectedSource);
        }
    }

    /// <summary>
    /// Возвращает следующий токен. После конца текста каждый вызов возвращает EndOfFile.
    /// </summary>
    /// <remarks>
    /// Лексер не бросает исключений и каждым вызовом сдвигается хотя бы на один символ (кроме EndOfFile).
    /// Ошибка это токен Error, значение которого равно исходному тексту фрагмента:
    /// <list type="bullet">
    /// <item>D1: зарезервированное слово, значение равно слову;</item>
    /// <item>D2: ошибочное целое, значение равно всей цепочке [A-Za-z0-9_] от начала литерала;</item>
    /// <item>D3: ошибочная строка, один токен от открывающей кавычки до закрывающей (включительно)
    /// либо до LF, CR или конца текста (не включая их);</item>
    /// <item>D4: некорректный UTF-8, значение U+FFFD (см. <see cref="FromBytes"/>);</item>
    /// <item>NUL в комментарии: один Error("\0"), остаток строки комментария пропускается;</item>
    /// <item>любой другой недопустимый символ: Error с этим символом (суррогатная пара целиком).</item>
    /// </list>
    /// </remarks>
    public Token ParseToken()
    {
        Token? commentError = SkipWhiteSpacesAndComments();
        if (commentError != null)
        {
            return commentError;
        }

        if (_scanner.IsEnd())
        {
            return new Token(TokenType.EndOfFile);
        }

        char c = _scanner.Peek();
        if (char.IsAsciiLetter(c))
        {
            return ParseIdentifierOrKeyword();
        }

        if (char.IsAsciiDigit(c))
        {
            return ParseIntLiteral();
        }

        if (c == '"')
        {
            return ParseStringLiteral();
        }

        return ParseOperatorOrDelimiter();
    }

    /// <summary>
    /// Проверяет, что символ пробельный: SP, HT, LF или CR.
    /// </summary>
    private static bool IsWhiteSpace(char c)
    {
        return c is ' ' or '\t' or '\n' or '\r';
    }

    /// <summary>
    /// Проверяет, что символ может входить в идентификатор: буква, цифра или "_".
    /// </summary>
    private static bool IsIdentifierPart(char c)
    {
        return char.IsAsciiLetterOrDigit(c) || c == '_';
    }

    /// <summary>
    /// Распознаёт идентификаторы и слова. Ключевое слово даёт свой токен,
    /// зарезервированное слово даёт Error (решение D1).
    ///     identifier = letter, { letter | digit | "_" } ;
    /// </summary>
    private Token ParseIdentifierOrKeyword()
    {
        StringBuilder sb = new();
        while (IsIdentifierPart(_scanner.Peek()))
        {
            sb.Append(_scanner.Peek());
            _scanner.Advance();
        }

        string value = sb.ToString();
        if (Keywords.TryGetValue(value, out TokenType type))
        {
            return new Token(type);
        }

        if (ReservedWords.Contains(value))
        {
            return new Token(TokenType.Error, value);
        }

        return new Token(TokenType.Identifier, value);
    }

    /// <summary>
    /// Разбирает литерал целого числа. Читает всю цепочку [A-Za-z0-9_] и возвращает Error с её текстом (решение D2),
    /// если в ней есть буква или "_", у числа есть ведущий ноль или значение больше int.MaxValue.
    /// </summary>
    private Token ParseIntLiteral()
    {
        StringBuilder sb = new();
        bool hasOnlyDigits = true;
        while (IsIdentifierPart(_scanner.Peek()))
        {
            char c = _scanner.Peek();
            hasOnlyDigits &= char.IsAsciiDigit(c);
            sb.Append(c);
            _scanner.Advance();
        }

        string text = sb.ToString();
        bool hasLeadingZero = text.Length > 1 && text[0] == '0';
        if (hasOnlyDigits
            && !hasLeadingZero
            && int.TryParse(text, NumberStyles.None, CultureInfo.InvariantCulture, out int value))
        {
            return new Token(TokenType.IntLiteral, value);
        }

        return new Token(TokenType.Error, text);
    }

    /// <summary>
    /// Разбирает литерал строки. Возвращает Error с исходным текстом литерала (решение D3), если строка не закрыта
    /// до LF, CR или конца текста, содержит NUL или недопустимую escape-последовательность.
    /// После недопустимого "\" пропускается только он сам, следующий символ разбирается как обычно.
    /// </summary>
    private Token ParseStringLiteral()
    {
        StringBuilder value = new();
        StringBuilder raw = new();
        bool hasError = false;

        // Пропускаем открывающую кавычку.
        raw.Append('"');
        _scanner.Advance();

        while (!_scanner.IsEnd())
        {
            char c = _scanner.Peek();
            if (c is '\n' or '\r')
            {
                break;
            }

            raw.Append(c);
            _scanner.Advance();

            if (c == '"')
            {
                return hasError
                    ? new Token(TokenType.Error, raw.ToString())
                    : new Token(TokenType.StringLiteral, value.ToString());
            }

            if (c == '\\')
            {
                hasError |= !TryDecodeEscapeSequence(value, raw);
            }
            else
            {
                hasError |= c == '\0';
                value.Append(c);
            }
        }

        // Строка не закрыта до конца строки или файла.
        return new Token(TokenType.Error, raw.ToString());
    }

    /// <summary>
    /// Разбирает символ после "\". Для допустимой escape-последовательности пропускает символ и возвращает true,
    /// иначе ничего не пропускает и возвращает false.
    /// </summary>
    private bool TryDecodeEscapeSequence(StringBuilder value, StringBuilder raw)
    {
        char c = _scanner.Peek();
        if (SimpleEscapes.TryGetValue(c, out char unescaped))
        {
            raw.Append(c);
            value.Append(unescaped);
            _scanner.Advance();
            return true;
        }

        return false;
    }

    /// <summary>
    /// Разбирает операторы и разделители. Для любого другого символа возвращает Error.
    /// </summary>
    private Token ParseOperatorOrDelimiter()
    {
        char c = _scanner.Peek();
        _scanner.Advance();

        if (SingleCharTokens.TryGetValue(c, out TokenType type))
        {
            return new Token(type);
        }

        return ParseCompoundOperator(c);
    }

    /// <summary>
    /// Разбирает операторы, у которых может быть продолжение: "->", "==", "!=", "&lt;=", "&gt;=", "&amp;&amp;", "||".
    /// Первый символ уже пропущен.
    /// </summary>
    private Token ParseCompoundOperator(char c)
    {
        return c switch
        {
            '-' => ParseOptionalSecondChar('>', TokenType.Arrow, TokenType.Minus),
            '=' => ParseOptionalSecondChar('=', TokenType.Equal, TokenType.Assign),
            '!' => ParseOptionalSecondChar('=', TokenType.NotEqual, TokenType.Not),
            '<' => ParseOptionalSecondChar('=', TokenType.LessThanOrEqual, TokenType.LessThan),
            '>' => ParseOptionalSecondChar('=', TokenType.GreaterThanOrEqual, TokenType.GreaterThan),
            '&' => ParseDoubledChar('&', TokenType.And),
            '|' => ParseDoubledChar('|', TokenType.Or),
            _ => ParseInvalidCharacter(c),
        };
    }

    /// <summary>
    /// Если следующий символ равен second, пропускает его и возвращает двухсимвольный оператор, иначе односимвольный.
    /// </summary>
    private Token ParseOptionalSecondChar(char second, TokenType twoCharType, TokenType oneCharType)
    {
        if (_scanner.Peek() == second)
        {
            _scanner.Advance();
            return new Token(twoCharType);
        }

        return new Token(oneCharType);
    }

    /// <summary>
    /// Распознаёт оператор из двух одинаковых символов ("&amp;&amp;", "||"). Одиночный символ даёт Error.
    /// </summary>
    private Token ParseDoubledChar(char c, TokenType doubledType)
    {
        if (_scanner.Peek() == c)
        {
            _scanner.Advance();
            return new Token(doubledType);
        }

        return new Token(TokenType.Error, c.ToString());
    }

    /// <summary>
    /// Возвращает Error для недопустимого символа. Суррогатная пара UTF-16 это один символ и один токен.
    /// </summary>
    private Token ParseInvalidCharacter(char c)
    {
        char next = _scanner.Peek();
        if (char.IsHighSurrogate(c) && char.IsLowSurrogate(next))
        {
            _scanner.Advance();
            return new Token(TokenType.Error, string.Concat(c, next));
        }

        return new Token(TokenType.Error, c.ToString());
    }

    /// <summary>
    /// Пропускает пробельные символы и комментарии, пока не встретит лексему.
    /// Возвращает Error, если в комментарии есть NUL, иначе null.
    /// </summary>
    private Token? SkipWhiteSpacesAndComments()
    {
        while (true)
        {
            SkipWhiteSpaces();
            if (_scanner.Peek() != '/' || _scanner.Peek(1) != '/')
            {
                return null;
            }

            if (SkipComment())
            {
                return new Token(TokenType.Error, "\0");
            }
        }
    }

    /// <summary>
    /// Пропускает пробельные символы, пока не встретит иной символ.
    /// </summary>
    private void SkipWhiteSpaces()
    {
        while (IsWhiteSpace(_scanner.Peek()))
        {
            _scanner.Advance();
        }
    }

    /// <summary>
    /// Пропускает однострочный комментарий до LF или конца файла. Символ LF не пропускается.
    /// Возвращает true, если в комментарии есть NUL.
    /// </summary>
    private bool SkipComment()
    {
        bool hasNul = false;
        while (!_scanner.IsEnd() && _scanner.Peek() != '\n')
        {
            hasNul |= _scanner.Peek() == '\0';
            _scanner.Advance();
        }

        return hasNul;
    }
}