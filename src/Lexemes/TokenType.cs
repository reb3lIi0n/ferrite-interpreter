namespace Ferrite.Lexemes;

/// <summary>
///  Тип токена.
/// </summary>
public enum TokenType
{
    /// <summary>
    /// Ключевое слово else.
    /// </summary>
    Else,

    /// <summary>
    /// Ключевое слово false.
    /// </summary>
    False,

    /// <summary>
    /// Ключевое слово fn.
    /// </summary>
    Fn,

    /// <summary>
    /// Ключевое слово if.
    /// </summary>
    If,

    /// <summary>
    /// Ключевое слово let.
    /// </summary>
    Let,

    /// <summary>
    /// Ключевое слово new.
    /// </summary>
    New,

    /// <summary>
    /// Ключевое слово return.
    /// </summary>
    Return,

    /// <summary>
    /// Ключевое слово struct.
    /// </summary>
    Struct,

    /// <summary>
    /// Ключевое слово true.
    /// </summary>
    True,

    /// <summary>
    /// Ключевое слово while.
    /// </summary>
    While,

    /// <summary>
    /// Идентификатор.
    /// </summary>
    Identifier,

    /// <summary>
    /// Литерал целого числа.
    /// </summary>
    IntLiteral,

    /// <summary>
    /// Литерал строки.
    /// </summary>
    StringLiteral,

    /// <summary>
    /// Оператор сложения "+".
    /// </summary>
    Plus,

    /// <summary>
    /// Оператор вычитания "-".
    /// </summary>
    Minus,

    /// <summary>
    /// Оператор умножения "*".
    /// </summary>
    Multiply,

    /// <summary>
    /// Оператор деления "/".
    /// </summary>
    Divide,

    /// <summary>
    /// Оператор остатка от деления "%".
    /// </summary>
    Modulo,

    /// <summary>
    /// Оператор сравнения "равно".
    /// </summary>
    Equal,

    /// <summary>
    /// Оператор сравнения "не равно".
    /// </summary>
    NotEqual,

    /// <summary>
    /// Оператор сравнения "меньше".
    /// </summary>
    LessThan,

    /// <summary>
    /// Оператор сравнения "меньше или равно".
    /// </summary>
    LessThanOrEqual,

    /// <summary>
    /// Оператор сравнения "больше".
    /// </summary>
    GreaterThan,

    /// <summary>
    /// Оператор сравнения "больше или равно".
    /// </summary>
    GreaterThanOrEqual,

    /// <summary>
    /// Логический оператор "и" "&amp;&amp;".
    /// </summary>
    And,

    /// <summary>
    /// Логический оператор "или" "||".
    /// </summary>
    Or,

    /// <summary>
    /// Логический оператор "не" "!".
    /// </summary>
    Not,

    /// <summary>
    /// Оператор присваивания "=".
    /// </summary>
    Assign,

    /// <summary>
    /// Оператор доступа к полю ".".
    /// </summary>
    Dot,

    /// <summary>
    /// Открывающая круглая скобка "(".
    /// </summary>
    OpenParenthesis,

    /// <summary>
    /// Закрывающая круглая скобка ")".
    /// </summary>
    CloseParenthesis,

    /// <summary>
    /// Открывающая квадратная скобка "[".
    /// </summary>
    OpenBracket,

    /// <summary>
    /// Закрывающая квадратная скобка "]".
    /// </summary>
    CloseBracket,

    /// <summary>
    /// Открывающая фигурная скобка "{".
    /// </summary>
    OpenBrace,

    /// <summary>
    /// Закрывающая фигурная скобка "}".
    /// </summary>
    CloseBrace,

    /// <summary>
    /// Запятая ",".
    /// </summary>
    Comma,

    /// <summary>
    /// Точка с запятой ";".
    /// </summary>
    Semicolon,

    /// <summary>
    /// Двоеточие ":".
    /// </summary>
    Colon,

    /// <summary>
    /// Стрелка "-&gt;".
    /// </summary>
    Arrow,

    /// <summary>
    /// Недопустимая лексема.
    /// </summary>
    Error,

    /// <summary>
    /// Конец потока токенов.
    /// </summary>
    EndOfFile,
}