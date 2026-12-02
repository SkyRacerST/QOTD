namespace QotdCommon;

/// <summary>Модель цитаты дня.</summary>
public sealed class Quote
{
    public long Id { get; init; }
    public string Text { get; init; } = string.Empty;
    public string Author { get; init; } = string.Empty;
    public string? Category { get; init; }

    /// <summary>Формирует текстовое представление для ответа клиенту.</summary>
    public override string ToString()
        => string.IsNullOrWhiteSpace(Author) ? Text : $"\"{Text}\" — {Author}";
}
