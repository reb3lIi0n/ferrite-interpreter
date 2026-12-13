namespace Ferrite.Lexemes.UnitTests;

public class LexerTest
{
    private const int RandomCaseCount = 500;

    private const int RandomSeed = 20260101;

    [Theory]
    [MemberData(nameof(GetTokenizeIdentifiersData))]
    [MemberData(nameof(GetTokenizeKeywordsData))]
    [MemberData(nameof(GetTokenizeReservedWordsData))]
    [MemberData(nameof(GetTokenizeIntegersData))]
    [MemberData(nameof(GetTokenizeStringsData))]
    [MemberData(nameof(GetTokenizeStringErrorsData))]
    [MemberData(nameof(GetTokenizeOperatorsData))]
    [MemberData(nameof(GetTokenizeWhitespaceAndCommentsData))]
    [MemberData(nameof(GetTokenizeErrorsData))]
    [MemberData(nameof(GetTokenizeProgramsData))]
    [MemberData(nameof(GetTokenizeAsciiCharactersData))]
    public void Can_tokenize_lexemes(string code, List<Token> expected)
    {
        List<Token> actual = Tokenize(code);

        Assert.Equal(expected, actual);
    }

    [Theory]
    [MemberData(nameof(GetEndOfFileData))]
    public void Returns_end_of_file_repeatedly_after_input_end(string code, List<Token> expected)
    {
        List<Token> actual = ReadTokens(code, 5);

        Assert.Equal(expected, actual);
    }

    [Theory]
    [MemberData(nameof(GetFromBytesData))]
    public void Can_tokenize_source_loaded_from_bytes(byte[] data, List<Token> expected)
    {
        List<Token> actual = Tokenize(Lexer.FromBytes(data));

        Assert.Equal(expected, actual);
    }

    [Theory]
    [InlineData(0xD800)]
    [InlineData(0xDC00)]
    public void Reports_lone_surrogate_as_single_error(int codeUnit)
    {
        string unit = ((char)codeUnit).ToString();
        string code = "a" + unit + "b";
        List<Token> expected = [Id("a"), Err(unit), Id("b")];

        List<Token> actual = Tokenize(code);

        Assert.Equal(expected, actual);
    }

    [Theory]
    [MemberData(nameof(GetRandomCaseNumbers))]
    public void Never_fails_and_always_advances_on_random_input(int caseNumber)
    {
        string code = GenerateRandomInput(caseNumber);

        List<Token> actual = TokenizeWithTail(code);

        Assert.InRange(actual.Count - 3, 0, code.Length);
        Assert.All(actual.TakeLast(3), (Token t) => Assert.Equal(TokenType.EndOfFile, t.Type));
    }

    [Fact]
    public void Can_tokenize_very_long_identifier()
    {
        string name = new('a', 100000);
        List<Token> expected = [Id(name)];

        List<Token> actual = Tokenize(name);

        Assert.Equal(expected, actual);
    }

    [Fact]
    public void Can_tokenize_very_long_string_literal()
    {
        string body = new('a', 100000);
        List<Token> expected = [Str(body)];

        List<Token> actual = Tokenize("\"" + body + "\"");

        Assert.Equal(expected, actual);
    }

    [Fact]
    public void Can_skip_very_long_comment()
    {
        string code = "//" + new string('a', 100000);

        List<Token> actual = Tokenize(code);

        Assert.Empty(actual);
    }

    [Fact]
    public void Can_tokenize_program_with_many_lines()
    {
        string code = string.Concat(Enumerable.Repeat("let x: int = 1;\n", 10000));
        List<Token> expected = [];
        for (int i = 0; i < 10000; i++)
        {
            expected.AddRange([
                Tok(TokenType.Let),
                Id("x"),
                Tok(TokenType.Colon),
                Id("int"),
                Tok(TokenType.Assign),
                Int(1),
                Tok(TokenType.Semicolon),
            ]);
        }

        List<Token> actual = Tokenize(code);

        Assert.Equal(expected, actual);
    }

    public static TheoryData<string, List<Token>> GetTokenizeIdentifiersData()
    {
        return new TheoryData<string, List<Token>>
        {
            { "a", [Id("a")] },
            { "Z", [Id("Z")] },
            { "abc", [Id("abc")] },
            { "a1", [Id("a1")] },
            { "a_b", [Id("a_b")] },
            { "a_", [Id("a_")] },
            { "A_1_b", [Id("A_1_b")] },
            { "x__y", [Id("x__y")] },
            { "a1b2", [Id("a1b2")] },
            {
                "alice Bob C00L D_2 x",
                [
                    Id("alice"),
                    Id("Bob"),
                    Id("C00L"),
                    Id("D_2"),
                    Id("x"),
                ]
            },

            // Очень длинный идентификатор: 10000 символов
            { new string('a', 10000), [Id(new string('a', 10000))] },

            // Идентификатор рядом с оператором
            { "a+b", [Id("a"), Tok(TokenType.Plus), Id("b")] },

            // Идентификатор рядом с разделителем
            { "a(", [Id("a"), Tok(TokenType.OpenParenthesis)] },

            // Идентификатор рядом с комментарием
            { "a// c", [Id("a")] },
            { "a.b", [Id("a"), Tok(TokenType.Dot), Id("b")] },
            { "a-b", [Id("a"), Tok(TokenType.Minus), Id("b")] },

            // Регистр важен: два разных идентификатора
            { "Point point", [Id("Point"), Id("point")] },

            // Встроенные имена это обычные идентификаторы
            {
                "int bool string print read_int",
                [
                    Id("int"),
                    Id("bool"),
                    Id("string"),
                    Id("print"),
                    Id("read_int"),
                ]
            },

            // Одиночное подчёркивание это ошибка
            { "_", [Err("_")] },

            // Подчёркивание в начале: ошибка, затем разбор продолжается
            { "_x", [Err("_"), Id("x")] },
            { "__", [Err("_"), Err("_")] },

            // Не-ASCII буква сразу за идентификатором: aя
            { "a\u044F", [Id("a"), Err("\u044F")] },
            { "Let", [Id("Let")] },
            { "LET", [Id("LET")] },
            { "Fn", [Id("Fn")] },
            { "TRUE", [Id("TRUE")] },
            { "While", [Id("While")] },
            { "letx", [Id("letx")] },
            { "lets", [Id("lets")] },
            { "iff", [Id("iff")] },
            { "fn1", [Id("fn1")] },
            { "struct_", [Id("struct_")] },
            { "return_value", [Id("return_value")] },
            { "newx", [Id("newx")] },
        };
    }

    public static TheoryData<string, List<Token>> GetTokenizeKeywordsData()
    {
        return new TheoryData<string, List<Token>>
        {
            { "else", [Tok(TokenType.Else)] },
            { "false", [Tok(TokenType.False)] },
            { "fn", [Tok(TokenType.Fn)] },
            { "if", [Tok(TokenType.If)] },
            { "let", [Tok(TokenType.Let)] },
            { "new", [Tok(TokenType.New)] },
            { "return", [Tok(TokenType.Return)] },
            { "struct", [Tok(TokenType.Struct)] },
            { "true", [Tok(TokenType.True)] },
            { "while", [Tok(TokenType.While)] },
            { "if(", [Tok(TokenType.If), Tok(TokenType.OpenParenthesis)] },
            { "else{", [Tok(TokenType.Else), Tok(TokenType.OpenBrace)] },
            { "return;", [Tok(TokenType.Return), Tok(TokenType.Semicolon)] },
        };
    }

    public static TheoryData<string, List<Token>> GetTokenizeReservedWordsData()
    {
        return new TheoryData<string, List<Token>>
        {
            { "break", [Err("break")] },
            { "const", [Err("const")] },
            { "continue", [Err("continue")] },
            { "enum", [Err("enum")] },
            { "for", [Err("for")] },
            { "impl", [Err("impl")] },
            { "in", [Err("in")] },
            { "loop", [Err("loop")] },
            { "match", [Err("match")] },
            { "mut", [Err("mut")] },
            { "null", [Err("null")] },
            { "pub", [Err("pub")] },
            { "self", [Err("self")] },
            { "use", [Err("use")] },
            { "breaker", [Id("breaker")] },
            { "Break", [Id("Break")] },
            { "selfish", [Id("selfish")] },
            { "used", [Id("used")] },
        };
    }

    public static TheoryData<string, List<Token>> GetTokenizeIntegersData()
    {
        return new TheoryData<string, List<Token>>
        {
            { "0", [Int(0)] },
            { "7", [Int(7)] },
            { "10", [Int(10)] },
            { "123", [Int(123)] },
            { "56789", [Int(56789)] },

            // Максимальное значение int
            { "2147483647", [Int(2147483647)] },

            // Несколько литералов через пробелы
            { "0 1234 56789", [Int(0), Int(1234), Int(56789)] },

            // Переполнение
            { "2147483648", [Err("2147483648")] },

            // Переполнение
            { "99999999999999999999", [Err("99999999999999999999")] },

            // Ведущие нули
            { "00", [Err("00")] },
            { "01", [Err("01")] },
            { "007", [Err("007")] },
            { "0000", [Err("0000")] },
            { "0017", [Err("0017")] },

            // Буква сразу после литерала
            { "12abc", [Err("12abc")] },
            { "0x1F", [Err("0x1F")] },
            { "1_000", [Err("1_000")] },
            { "5e3", [Err("5e3")] },
            { "1a", [Err("1a")] },
            { "0b1", [Err("0b1")] },
            { "9_", [Err("9_")] },

            // После ошибки разбор продолжается
            { "1abc 2", [Err("1abc"), Int(2)] },

            // Знака у литерала нет
            { "-5", [Tok(TokenType.Minus), Int(5)] },
            { "1.5", [Int(1), Tok(TokenType.Dot), Int(5)] },
            { "1+2", [Int(1), Tok(TokenType.Plus), Int(2)] },
            { "1 2", [Int(1), Int(2)] },

            // Наименьший int так не записать (спецификация 2.5.1)
            { "-2147483648", [Tok(TokenType.Minus), Err("2147483648")] },

            // Наименьший int записывается так
            {
                "-2147483647 - 1",
                [
                    Tok(TokenType.Minus),
                    Int(2147483647),
                    Tok(TokenType.Minus),
                    Int(1),
                ]
            },

            // Литерал рядом со строкой
            { "12\"s\"", [Int(12), Str("s")] },

            // a1 это один идентификатор
            { "a1", [Id("a1")] },
        };
    }

    public static TheoryData<string, List<Token>> GetTokenizeStringsData()
    {
        return new TheoryData<string, List<Token>>
        {
            { "\"\"", [Str("")] },
            { "\"a\"", [Str("a")] },
            { "\"0\"", [Str("0")] },
            { "\"Hello, world!\"", [Str("Hello, world!")] },
            { "\"a b\"", [Str("a b")] },

            // Сырая табуляция внутри строки допустима
            { "\"a\tb\"", [Str("a\tb")] },

            // // внутри строки это текст
            { "\"//not comment\"", [Str("//not comment")] },
            { "\"/* x */\"", [Str("/* x */")] },

            // Символы 0x01, 0x7F и U+FEFF внутри строки допустимы
            { "\"\u0001\u007F\uFEFF\"", [Str("\u0001\u007F\uFEFF")] },

            // Escape-последовательность \"
            { "\"\\\"\"", [Str("\"")] },

            // Escape-последовательность \\
            { "\"\\\\\"", [Str("\\")] },
            { "\"\\n\"", [Str("\n")] },
            { "\"\\t\"", [Str("\t")] },
            { "\"\\n\\t\\\"\\\\\"", [Str("\n\t\"\\")] },

            // Обратная косая черта и буква n, а не перевод строки
            { "\"\\\\n\"", [Str("\\n")] },
            { "\"\\\\\\\"\"", [Str("\\\"")] },
            { "\"a\\nb\\tc\"", [Str("a\nb\tc")] },
            { "\"\\\"\\\"\"", [Str("\"\"")] },

            // Escape в начале тела
            { "\"\\\"a\"", [Str("\"a")] },

            // Escape в конце тела
            { "\"a\\\"\"", [Str("a\"")] },
            {
                "\"\u043F\u0440\u0438\u0432\u0435\u0442\"",
                [
                    Str("\u043F\u0440\u0438\u0432\u0435\u0442"),
                ]
            },
            { "\"\u65E5\u672C\u8A9E\"", [Str("\u65E5\u672C\u8A9E")] },

            // Суррогатная пара сохраняется
            { "\"\U0001F600\"", [Str("\U0001F600")] },
            { "\"a\"+\"b\"", [Str("a"), Tok(TokenType.Plus), Str("b")] },
            {
                "(\"a\")",
                [
                    Tok(TokenType.OpenParenthesis),
                    Str("a"),
                    Tok(TokenType.CloseParenthesis),
                ]
            },
            { "\"a\" \"b\"", [Str("a"), Str("b")] },

            // Две строки подряд
            { "\"a\"\"b\"", [Str("a"), Str("b")] },
            { "\"a\"b", [Str("a"), Id("b")] },
            {
                "x = \"s\";",
                [
                    Id("x"),
                    Tok(TokenType.Assign),
                    Str("s"),
                    Tok(TokenType.Semicolon),
                ]
            },
        };
    }

    public static TheoryData<string, List<Token>> GetTokenizeStringErrorsData()
    {
        return new TheoryData<string, List<Token>>
        {
            // Не закрыта до конца файла
            { "\"abc", [Err("\"abc")] },

            // Не закрыта до LF; следующая строка разбирается как обычно
            { "\"abc\ndef", [Err("\"abc"), Id("def")] },

            // Не закрыта до CRLF
            { "\"abc\r\ndef", [Err("\"abc"), Id("def")] },

            // Не закрыта до одиночного CR
            { "\"abc\rdef", [Err("\"abc"), Id("def")] },

            // Недопустимая escape-последовательность
            { "\"\\q\"", [Err("\"\\q\"")] },
            { "\"\\0\"", [Err("\"\\0\"")] },
            { "\"\\x41\"", [Err("\"\\x41\"")] },

            // Каретная нотация Tiger недопустима
            { "\"\\^A\"", [Err("\"\\^A\"")] },

            // Десятичный код Tiger недопустим
            { "\"\\065\"", [Err("\"\\065\"")] },
            { "\"\\ \"", [Err("\"\\ \"")] },
            { "\"\\'\"", [Err("\"\\'\"")] },

            // \Кавычка после \ это escape, строка не закрыта
            { "\"a\\\"", [Err("\"a\\\"")] },

            // Обратная косая черта в конце файла
            { "\"\\", [Err("\"\\")] },

            // Обратная косая черта перед LF
            { "\"\\\nx", [Err("\"\\"), Id("x")] },

            // NUL внутри строки
            { "\"a\0b\"", [Err("\"a\0b\"")] },

            // Несколько ошибок в строке дают один Error
            { "\"\\q\\w\" x", [Err("\"\\q\\w\""), Id("x")] },

            // Сырой CR заканчивает литерал, последняя кавычка начинает новый
            { "\"ab\rcd\"", [Err("\"ab"), Id("cd"), Err("\"")] },
            { "\"a\\qb\" x", [Err("\"a\\qb\""), Id("x")] },

            // Закрывающей кавычки нет: \" это escape
            { "\"abc\\\" x", [Err("\"abc\\\" x")] },
        };
    }

    public static TheoryData<string, List<Token>> GetTokenizeOperatorsData()
    {
        return new TheoryData<string, List<Token>>
        {
            {
                "+ - * / %",
                [
                    Tok(TokenType.Plus),
                    Tok(TokenType.Minus),
                    Tok(TokenType.Multiply),
                    Tok(TokenType.Divide),
                    Tok(TokenType.Modulo),
                ]
            },
            {
                "== != < <= > >=",
                [
                    Tok(TokenType.Equal),
                    Tok(TokenType.NotEqual),
                    Tok(TokenType.LessThan),
                    Tok(TokenType.LessThanOrEqual),
                    Tok(TokenType.GreaterThan),
                    Tok(TokenType.GreaterThanOrEqual),
                ]
            },
            { "&& || !", [Tok(TokenType.And), Tok(TokenType.Or), Tok(TokenType.Not)] },
            { "=", [Tok(TokenType.Assign)] },
            { ".", [Tok(TokenType.Dot)] },
            {
                "( ) [ ] { }",
                [
                    Tok(TokenType.OpenParenthesis),
                    Tok(TokenType.CloseParenthesis),
                    Tok(TokenType.OpenBracket),
                    Tok(TokenType.CloseBracket),
                    Tok(TokenType.OpenBrace),
                    Tok(TokenType.CloseBrace),
                ]
            },
            {
                ", ; : ->",
                [
                    Tok(TokenType.Comma),
                    Tok(TokenType.Semicolon),
                    Tok(TokenType.Colon),
                    Tok(TokenType.Arrow),
                ]
            },
            {
                "x + y / (10 - z * 2)",
                [
                    Id("x"),
                    Tok(TokenType.Plus),
                    Id("y"),
                    Tok(TokenType.Divide),
                    Tok(TokenType.OpenParenthesis),
                    Int(10),
                    Tok(TokenType.Minus),
                    Id("z"),
                    Tok(TokenType.Multiply),
                    Int(2),
                    Tok(TokenType.CloseParenthesis),
                ]
            },
            {
                "a < b || a > c || b == c",
                [
                    Id("a"),
                    Tok(TokenType.LessThan),
                    Id("b"),
                    Tok(TokenType.Or),
                    Id("a"),
                    Tok(TokenType.GreaterThan),
                    Id("c"),
                    Tok(TokenType.Or),
                    Id("b"),
                    Tok(TokenType.Equal),
                    Id("c"),
                ]
            },
            {
                "a <= b && b >= c && a != c",
                [
                    Id("a"),
                    Tok(TokenType.LessThanOrEqual),
                    Id("b"),
                    Tok(TokenType.And),
                    Id("b"),
                    Tok(TokenType.GreaterThanOrEqual),
                    Id("c"),
                    Tok(TokenType.And),
                    Id("a"),
                    Tok(TokenType.NotEqual),
                    Id("c"),
                ]
            },
            {
                "speed.x = v[0];",
                [
                    Id("speed"),
                    Tok(TokenType.Dot),
                    Id("x"),
                    Tok(TokenType.Assign),
                    Id("v"),
                    Tok(TokenType.OpenBracket),
                    Int(0),
                    Tok(TokenType.CloseBracket),
                    Tok(TokenType.Semicolon),
                ]
            },
            {
                "fn f(a: int, b: int) -> int { return a % b; }",
                [
                    Tok(TokenType.Fn),
                    Id("f"),
                    Tok(TokenType.OpenParenthesis),
                    Id("a"),
                    Tok(TokenType.Colon),
                    Id("int"),
                    Tok(TokenType.Comma),
                    Id("b"),
                    Tok(TokenType.Colon),
                    Id("int"),
                    Tok(TokenType.CloseParenthesis),
                    Tok(TokenType.Arrow),
                    Id("int"),
                    Tok(TokenType.OpenBrace),
                    Tok(TokenType.Return),
                    Id("a"),
                    Tok(TokenType.Modulo),
                    Id("b"),
                    Tok(TokenType.Semicolon),
                    Tok(TokenType.CloseBrace),
                ]
            },
            { "!a", [Tok(TokenType.Not), Id("a")] },
            { "!!a", [Tok(TokenType.Not), Tok(TokenType.Not), Id("a")] },
            { "-x", [Tok(TokenType.Minus), Id("x")] },
            {
                "a[i + 1]",
                [
                    Id("a"),
                    Tok(TokenType.OpenBracket),
                    Id("i"),
                    Tok(TokenType.Plus),
                    Int(1),
                    Tok(TokenType.CloseBracket),
                ]
            },
            {
                "f(a, b);",
                [
                    Id("f"),
                    Tok(TokenType.OpenParenthesis),
                    Id("a"),
                    Tok(TokenType.Comma),
                    Id("b"),
                    Tok(TokenType.CloseParenthesis),
                    Tok(TokenType.Semicolon),
                ]
            },

            // Самая длинная лексема
            { "===", [Tok(TokenType.Equal), Tok(TokenType.Assign)] },
            { "!==", [Tok(TokenType.NotEqual), Tok(TokenType.Assign)] },
            { "<>", [Tok(TokenType.LessThan), Tok(TokenType.GreaterThan)] },
            { ":=", [Tok(TokenType.Colon), Tok(TokenType.Assign)] },
            { "->>", [Tok(TokenType.Arrow), Tok(TokenType.GreaterThan)] },
            { "---", [Tok(TokenType.Minus), Tok(TokenType.Minus), Tok(TokenType.Minus)] },
            { "<<", [Tok(TokenType.LessThan), Tok(TokenType.LessThan)] },
            { ">>", [Tok(TokenType.GreaterThan), Tok(TokenType.GreaterThan)] },
            {
                "a < = b",
                [
                    Id("a"),
                    Tok(TokenType.LessThan),
                    Tok(TokenType.Assign),
                    Id("b"),
                ]
            },
            { "- >", [Tok(TokenType.Minus), Tok(TokenType.GreaterThan)] },
            { "! =", [Tok(TokenType.Not), Tok(TokenType.Assign)] },

            // Одиночный & это ошибка
            { "&", [Err("&")] },

            // Одиночный | это ошибка
            { "|", [Err("|")] },
            { "a & b", [Id("a"), Err("&"), Id("b")] },
            { "a | b", [Id("a"), Err("|"), Id("b")] },
            { "&&&", [Tok(TokenType.And), Err("&")] },
            { "|||", [Tok(TokenType.Or), Err("|")] },
        };
    }

    public static TheoryData<string, List<Token>> GetTokenizeWhitespaceAndCommentsData()
    {
        return new TheoryData<string, List<Token>>
        {
            { " ", [] },
            { "\t", [] },
            { "\n", [] },
            { "\r\n", [] },
            { "\r", [] },
            { " \t\r\n ", [] },

            // Между токенами: пробел
            { "a b", [Id("a"), Id("b")] },

            // Между токенами: HT
            { "a\tb", [Id("a"), Id("b")] },

            // Между токенами: LF
            { "a\nb", [Id("a"), Id("b")] },

            // Между токенами: CRLF
            { "a\r\nb", [Id("a"), Id("b")] },

            // Между токенами: одиночный CR
            { "a\rb", [Id("a"), Id("b")] },

            // Между токенами: смесь
            { "a \t\r\n b", [Id("a"), Id("b")] },

            // Не пробельные символы
            { "\v", [Err("\v")] },
            { "\f", [Err("\f")] },
            { "\u00A0", [Err("\u00A0")] },
            { "\u2003", [Err("\u2003")] },
            { "\u0001", [Err("\u0001")] },
            { "\u001F", [Err("\u001F")] },
            { "\u007F", [Err("\u007F")] },

            // Разбор продолжается после непробельного символа
            { "a\fb", [Id("a"), Err("\f"), Id("b")] },

            // Комментарий без кода
            { "// c", [] },

            // Комментарий после токена
            { "a // c", [Id("a")] },

            // Комментарий перед токеном следующей строки
            { "// c\nb", [Id("b")] },

            // Комментарий не поглощает следующую строку
            { "a // c\nb", [Id("a"), Id("b")] },

            // Два комментария подряд
            { "// c1\n// c2\nx", [Id("x")] },

            // Пустой комментарий
            { "//", [] },
            { "///", [] },

            // Содержимое комментария игнорируется
            { "// // /* */ \" \\ \t \u044F x", [] },

            // Одиночный CR внутри комментария поглощается им
            { "// a\rb\nc", [Id("c")] },

            // CRLF после комментария
            { "a // x\r\nb", [Id("a"), Id("b")] },
            { "a//b\nc", [Id("a"), Id("c")] },

            // NUL в комментарии: один Error, остаток строки пропущен
            { "a // x\0y\nb", [Id("a"), Err("\0"), Id("b")] },
            { "// \0", [Err("\0")] },
            { "/", [Tok(TokenType.Divide)] },
            { "a / b", [Id("a"), Tok(TokenType.Divide), Id("b")] },

            // Блочных комментариев нет
            { "/*", [Tok(TokenType.Divide), Tok(TokenType.Multiply)] },
            { "*/", [Tok(TokenType.Multiply), Tok(TokenType.Divide)] },
            {
                "a /* b */ c",
                [
                    Id("a"),
                    Tok(TokenType.Divide),
                    Tok(TokenType.Multiply),
                    Id("b"),
                    Tok(TokenType.Multiply),
                    Tok(TokenType.Divide),
                    Id("c"),
                ]
            },
        };
    }

    public static TheoryData<string, List<Token>> GetTokenizeErrorsData()
    {
        return new TheoryData<string, List<Token>>
        {
            // Лишний печатный символ ASCII
            { "@", [Err("@")] },
            { "#", [Err("#")] },
            { "$", [Err("$")] },
            { "^", [Err("^")] },
            { "~", [Err("~")] },
            { "?", [Err("?")] },
            { "\\", [Err("\\")] },
            { "'", [Err("'")] },
            { "`", [Err("`")] },

            // Не-ASCII вне строки: знак евро
            { "\u20AC", [Err("\u20AC")] },

            // Не-ASCII вне строки: я
            { "\u044F", [Err("\u044F")] },

            // Суррогатная пара даёт один Error с обоими символами UTF-16
            { "\U0001F600", [Err("\U0001F600")] },
            { "\U0001F600a", [Err("\U0001F600"), Id("a")] },

            // BOM в начале игнорируется
            { "\uFEFFfn", [Tok(TokenType.Fn)] },

            // BOM в середине это ошибка
            { "a\uFEFFb", [Id("a"), Err("\uFEFF"), Id("b")] },

            // Два BOM: первый игнорируется, второй даёт ошибку
            { "\uFEFF\uFEFFfn", [Err("\uFEFF"), Tok(TokenType.Fn)] },

            // NUL в коде
            { "a\0b", [Id("a"), Err("\0"), Id("b")] },
        };
    }

    public static TheoryData<string, List<Token>> GetTokenizeProgramsData()
    {
        return new TheoryData<string, List<Token>>
        {
            // Пример программы из раздела 1 спецификации
            {
                "struct Point { x: int, y: int }\n"
                + "\n"
                + "fn dist2(a: Point, b: Point) -> int {\n"
                + "    let dx: int = a.x - b.x;\n"
                + "    let dy: int = a.y - b.y;\n"
                + "    return dx * dx + dy * dy;\n"
                + "}\n"
                + "\n"
                + "fn main() {\n"
                + "    let n: int = read_int();\n"
                + "    let p: Point = new Point { x: n, y: 0 };\n"
                + "    print(dist2(p, p));\n"
                + "}",
                [
                    Tok(TokenType.Struct),
                    Id("Point"),
                    Tok(TokenType.OpenBrace),
                    Id("x"),
                    Tok(TokenType.Colon),
                    Id("int"),
                    Tok(TokenType.Comma),
                    Id("y"),
                    Tok(TokenType.Colon),
                    Id("int"),
                    Tok(TokenType.CloseBrace),
                    Tok(TokenType.Fn),
                    Id("dist2"),
                    Tok(TokenType.OpenParenthesis),
                    Id("a"),
                    Tok(TokenType.Colon),
                    Id("Point"),
                    Tok(TokenType.Comma),
                    Id("b"),
                    Tok(TokenType.Colon),
                    Id("Point"),
                    Tok(TokenType.CloseParenthesis),
                    Tok(TokenType.Arrow),
                    Id("int"),
                    Tok(TokenType.OpenBrace),
                    Tok(TokenType.Let),
                    Id("dx"),
                    Tok(TokenType.Colon),
                    Id("int"),
                    Tok(TokenType.Assign),
                    Id("a"),
                    Tok(TokenType.Dot),
                    Id("x"),
                    Tok(TokenType.Minus),
                    Id("b"),
                    Tok(TokenType.Dot),
                    Id("x"),
                    Tok(TokenType.Semicolon),
                    Tok(TokenType.Let),
                    Id("dy"),
                    Tok(TokenType.Colon),
                    Id("int"),
                    Tok(TokenType.Assign),
                    Id("a"),
                    Tok(TokenType.Dot),
                    Id("y"),
                    Tok(TokenType.Minus),
                    Id("b"),
                    Tok(TokenType.Dot),
                    Id("y"),
                    Tok(TokenType.Semicolon),
                    Tok(TokenType.Return),
                    Id("dx"),
                    Tok(TokenType.Multiply),
                    Id("dx"),
                    Tok(TokenType.Plus),
                    Id("dy"),
                    Tok(TokenType.Multiply),
                    Id("dy"),
                    Tok(TokenType.Semicolon),
                    Tok(TokenType.CloseBrace),
                    Tok(TokenType.Fn),
                    Id("main"),
                    Tok(TokenType.OpenParenthesis),
                    Tok(TokenType.CloseParenthesis),
                    Tok(TokenType.OpenBrace),
                    Tok(TokenType.Let),
                    Id("n"),
                    Tok(TokenType.Colon),
                    Id("int"),
                    Tok(TokenType.Assign),
                    Id("read_int"),
                    Tok(TokenType.OpenParenthesis),
                    Tok(TokenType.CloseParenthesis),
                    Tok(TokenType.Semicolon),
                    Tok(TokenType.Let),
                    Id("p"),
                    Tok(TokenType.Colon),
                    Id("Point"),
                    Tok(TokenType.Assign),
                    Tok(TokenType.New),
                    Id("Point"),
                    Tok(TokenType.OpenBrace),
                    Id("x"),
                    Tok(TokenType.Colon),
                    Id("n"),
                    Tok(TokenType.Comma),
                    Id("y"),
                    Tok(TokenType.Colon),
                    Int(0),
                    Tok(TokenType.CloseBrace),
                    Tok(TokenType.Semicolon),
                    Id("print"),
                    Tok(TokenType.OpenParenthesis),
                    Id("dist2"),
                    Tok(TokenType.OpenParenthesis),
                    Id("p"),
                    Tok(TokenType.Comma),
                    Id("p"),
                    Tok(TokenType.CloseParenthesis),
                    Tok(TokenType.CloseParenthesis),
                    Tok(TokenType.Semicolon),
                    Tok(TokenType.CloseBrace),
                ]
            },

            // Большая программа: комментарии, блоки, строка с escape-последовательностями, все операторы сравнения
            {
                "// Larger program\n"
                + "struct Node { value: int, name: string }\n"
                + "\n"
                + "fn classify(a: int, b: int) -> bool {\n"
                + "    // comparisons\n"
                + "    if (a < b && a <= b) || (a > b && a >= b) {\n"
                + "        while a != b {\n"
                + "            if !(a == b) {\n"
                + "                return true;\n"
                + "            }\n"
                + "        }\n"
                + "    }\n"
                + "    return false;\n"
                + "}\n"
                + "\n"
                + "fn main() {\n"
                + "    let v: int = a[i + 1];\n"
                + "    let s: string = \"tab\\there \\\"quoted\\\"\\n\";\n"
                + "    let p: Node = new Node { value: p.x % 2, name: s };\n"
                + "    print(classify(v, 10)); // done\n"
                + "}",
                [
                    Tok(TokenType.Struct),
                    Id("Node"),
                    Tok(TokenType.OpenBrace),
                    Id("value"),
                    Tok(TokenType.Colon),
                    Id("int"),
                    Tok(TokenType.Comma),
                    Id("name"),
                    Tok(TokenType.Colon),
                    Id("string"),
                    Tok(TokenType.CloseBrace),
                    Tok(TokenType.Fn),
                    Id("classify"),
                    Tok(TokenType.OpenParenthesis),
                    Id("a"),
                    Tok(TokenType.Colon),
                    Id("int"),
                    Tok(TokenType.Comma),
                    Id("b"),
                    Tok(TokenType.Colon),
                    Id("int"),
                    Tok(TokenType.CloseParenthesis),
                    Tok(TokenType.Arrow),
                    Id("bool"),
                    Tok(TokenType.OpenBrace),
                    Tok(TokenType.If),
                    Tok(TokenType.OpenParenthesis),
                    Id("a"),
                    Tok(TokenType.LessThan),
                    Id("b"),
                    Tok(TokenType.And),
                    Id("a"),
                    Tok(TokenType.LessThanOrEqual),
                    Id("b"),
                    Tok(TokenType.CloseParenthesis),
                    Tok(TokenType.Or),
                    Tok(TokenType.OpenParenthesis),
                    Id("a"),
                    Tok(TokenType.GreaterThan),
                    Id("b"),
                    Tok(TokenType.And),
                    Id("a"),
                    Tok(TokenType.GreaterThanOrEqual),
                    Id("b"),
                    Tok(TokenType.CloseParenthesis),
                    Tok(TokenType.OpenBrace),
                    Tok(TokenType.While),
                    Id("a"),
                    Tok(TokenType.NotEqual),
                    Id("b"),
                    Tok(TokenType.OpenBrace),
                    Tok(TokenType.If),
                    Tok(TokenType.Not),
                    Tok(TokenType.OpenParenthesis),
                    Id("a"),
                    Tok(TokenType.Equal),
                    Id("b"),
                    Tok(TokenType.CloseParenthesis),
                    Tok(TokenType.OpenBrace),
                    Tok(TokenType.Return),
                    Tok(TokenType.True),
                    Tok(TokenType.Semicolon),
                    Tok(TokenType.CloseBrace),
                    Tok(TokenType.CloseBrace),
                    Tok(TokenType.CloseBrace),
                    Tok(TokenType.Return),
                    Tok(TokenType.False),
                    Tok(TokenType.Semicolon),
                    Tok(TokenType.CloseBrace),
                    Tok(TokenType.Fn),
                    Id("main"),
                    Tok(TokenType.OpenParenthesis),
                    Tok(TokenType.CloseParenthesis),
                    Tok(TokenType.OpenBrace),
                    Tok(TokenType.Let),
                    Id("v"),
                    Tok(TokenType.Colon),
                    Id("int"),
                    Tok(TokenType.Assign),
                    Id("a"),
                    Tok(TokenType.OpenBracket),
                    Id("i"),
                    Tok(TokenType.Plus),
                    Int(1),
                    Tok(TokenType.CloseBracket),
                    Tok(TokenType.Semicolon),
                    Tok(TokenType.Let),
                    Id("s"),
                    Tok(TokenType.Colon),
                    Id("string"),
                    Tok(TokenType.Assign),
                    Str("tab\there \"quoted\"\n"),
                    Tok(TokenType.Semicolon),
                    Tok(TokenType.Let),
                    Id("p"),
                    Tok(TokenType.Colon),
                    Id("Node"),
                    Tok(TokenType.Assign),
                    Tok(TokenType.New),
                    Id("Node"),
                    Tok(TokenType.OpenBrace),
                    Id("value"),
                    Tok(TokenType.Colon),
                    Id("p"),
                    Tok(TokenType.Dot),
                    Id("x"),
                    Tok(TokenType.Modulo),
                    Int(2),
                    Tok(TokenType.Comma),
                    Id("name"),
                    Tok(TokenType.Colon),
                    Id("s"),
                    Tok(TokenType.CloseBrace),
                    Tok(TokenType.Semicolon),
                    Id("print"),
                    Tok(TokenType.OpenParenthesis),
                    Id("classify"),
                    Tok(TokenType.OpenParenthesis),
                    Id("v"),
                    Tok(TokenType.Comma),
                    Int(10),
                    Tok(TokenType.CloseParenthesis),
                    Tok(TokenType.CloseParenthesis),
                    Tok(TokenType.Semicolon),
                    Tok(TokenType.CloseBrace),
                ]
            },

            // Несколько ошибок: после каждой разбор продолжается
            {
                "let x = 0x1F; let s = \"bad\\q\"; @ let y = 2;\n"
                + "let z = \"open\n"
                + "break;",
                [
                    Tok(TokenType.Let),
                    Id("x"),
                    Tok(TokenType.Assign),
                    Err("0x1F"),
                    Tok(TokenType.Semicolon),
                    Tok(TokenType.Let),
                    Id("s"),
                    Tok(TokenType.Assign),
                    Err("\"bad\\q\""),
                    Tok(TokenType.Semicolon),
                    Err("@"),
                    Tok(TokenType.Let),
                    Id("y"),
                    Tok(TokenType.Assign),
                    Int(2),
                    Tok(TokenType.Semicolon),
                    Tok(TokenType.Let),
                    Id("z"),
                    Tok(TokenType.Assign),
                    Err("\"open"),
                    Err("break"),
                    Tok(TokenType.Semicolon),
                ]
            },
        };
    }

    public static TheoryData<string, List<Token>> GetTokenizeAsciiCharactersData()
    {
        const string whitespace = " \t\n\r";
        const string letters = "abcdefghijklmnopqrstuvwxyzABCDEFGHIJKLMNOPQRSTUVWXYZ";
        const string digits = "0123456789";
        Dictionary<char, TokenType> singles = new()
        {
            { '+', TokenType.Plus },
            { '-', TokenType.Minus },
            { '*', TokenType.Multiply },
            { '/', TokenType.Divide },
            { '%', TokenType.Modulo },
            { '=', TokenType.Assign },
            { '!', TokenType.Not },
            { '<', TokenType.LessThan },
            { '>', TokenType.GreaterThan },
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
        TheoryData<string, List<Token>> data = [];
        for (int code = 0; code <= 0x7F; code++)
        {
            char c = (char)code;
            if (whitespace.Contains(c))
            {
                data.Add(c.ToString(), []);
            }
            else if (letters.Contains(c))
            {
                data.Add(c.ToString(), [Id(c.ToString())]);
            }
            else if (digits.Contains(c))
            {
                data.Add(c.ToString(), [Int(c - '0')]);
            }
            else if (singles.TryGetValue(c, out TokenType type))
            {
                data.Add(c.ToString(), [Tok(type)]);
            }
            else
            {
                data.Add(c.ToString(), [Err(c.ToString())]);
            }
        }

        return data;
    }

    public static TheoryData<string, List<Token>> GetEndOfFileData()
    {
        return new TheoryData<string, List<Token>>
        {
            { "", [Eof(), Eof(), Eof(), Eof(), Eof()] },
            { " \t\r\n ", [Eof(), Eof(), Eof(), Eof(), Eof()] },
            { "// comment", [Eof(), Eof(), Eof(), Eof(), Eof()] },
            { "fn", [Tok(TokenType.Fn), Eof(), Eof(), Eof(), Eof()] },
            { "\"abc", [Err("\"abc"), Eof(), Eof(), Eof(), Eof()] },
        };
    }

    public static TheoryData<byte[], List<Token>> GetFromBytesData()
    {
        return new TheoryData<byte[], List<Token>>
        {
            // Корректный UTF-8 без BOM и с BOM (EF BB BF).
            { [0x66, 0x6E], [Tok(TokenType.Fn)] },
            { [0xEF, 0xBB, 0xBF, 0x66, 0x6E], [Tok(TokenType.Fn)] },
            { [0x22, 0xD1, 0x8F, 0x22], [Str("\u044F")] },
            { [0xEF, 0xBB, 0xBF, 0x22, 0xD1, 0x8F, 0x22], [Str("\u044F")] },
            { [0x2F, 0x2F, 0x20, 0xD1, 0x8F, 0x0A, 0x78], [Id("x")] },
            { [0xEF, 0xBB, 0xBF, 0x2F, 0x2F, 0x20, 0xD1, 0x8F, 0x0A, 0x78], [Id("x")] },
            { [], [] },
            { [0xEF, 0xBB, 0xBF], [] },

            // Некорректный UTF-8 (решение D4): отвергается весь ввод.
            { [0xC0, 0xAF], [Err("\uFFFD")] },
            { [0xFF], [Err("\uFFFD")] },
            { [0xC3, 0x28], [Err("\uFFFD")] },
            { [0x66, 0x6E, 0xE2, 0x82], [Err("\uFFFD")] },
            { [0xED, 0xA0, 0x80], [Err("\uFFFD")] },
            { [0x66, 0x6E, 0x20, 0x6D, 0x61, 0x69, 0x6E, 0xFF], [Err("\uFFFD")] },
            { [0x22, 0x61, 0xFF, 0x22], [Err("\uFFFD")] },
            { [0x2F, 0x2F, 0x20, 0xFF], [Err("\uFFFD")] },
        };
    }

    public static TheoryData<int> GetRandomCaseNumbers()
    {
        TheoryData<int> data = [];
        for (int i = 0; i < RandomCaseCount; i++)
        {
            data.Add(i);
        }

        return data;
    }

    private static Token Tok(TokenType type)
    {
        return new Token(type);
    }

    private static Token Eof()
    {
        return new Token(TokenType.EndOfFile);
    }

    private static Token Id(string name)
    {
        return new Token(TokenType.Identifier, name);
    }

    private static Token Int(int value)
    {
        return new Token(TokenType.IntLiteral, value);
    }

    private static Token Str(string value)
    {
        return new Token(TokenType.StringLiteral, value);
    }

    private static Token Err(string text)
    {
        return new Token(TokenType.Error, text);
    }

    private static List<Token> Tokenize(string code)
    {
        return Tokenize(new Lexer(code));
    }

    private static List<Token> Tokenize(Lexer lexer)
    {
        List<Token> results = [];
        for (Token t = lexer.ParseToken(); t.Type != TokenType.EndOfFile; t = lexer.ParseToken())
        {
            results.Add(t);
        }

        return results;
    }

    private static List<Token> ReadTokens(string code, int count)
    {
        Lexer lexer = new(code);
        List<Token> results = [];
        for (int i = 0; i < count; i++)
        {
            results.Add(lexer.ParseToken());
        }

        return results;
    }

    /// <summary>
    /// Читает токены до EndOfFile и ещё два после него. Если лексер не доходит до EndOfFile, бросает исключение.
    /// </summary>
    private static List<Token> TokenizeWithTail(string code)
    {
        Lexer lexer = new(code);
        List<Token> results = [];
        for (int i = 0; i <= code.Length; i++)
        {
            Token t = lexer.ParseToken();
            results.Add(t);
            if (t.Type == TokenType.EndOfFile)
            {
                break;
            }
        }

        if (results[^1].Type != TokenType.EndOfFile)
        {
            throw new InvalidOperationException("Лексер не дошёл до EndOfFile.");
        }

        results.Add(lexer.ParseToken());
        results.Add(lexer.ParseToken());
        return results;
    }

    private static string GenerateRandomInput(int caseNumber)
    {
        string[] pieces =
        [
            "\"", "\\", "/", "*", "-", ">", "<", "=", "!", "&", "|", "_", "0", "9", "a", "z",
            " ", "\t", "\n", "\r", "\0", "\u00E9", "\uD800", "\uDC00", "//", "\"\"", "\\n",
        ];
        Random random = new(RandomSeed + caseNumber);
        int length = random.Next(0, 41);
        System.Text.StringBuilder sb = new();
        for (int i = 0; i < length; i++)
        {
            sb.Append(pieces[random.Next(pieces.Length)]);
        }

        return sb.ToString();
    }
}