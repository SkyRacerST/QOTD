namespace QotdCommon;

/// <summary>
/// Константы протокола QOTD (RFC 865).
/// </summary>
public static class QotdProtocol
{
    /// <summary>Стандартный порт QOTD (RFC 865).</summary>
    public const int DefaultPort = 17;

    /// <summary>
    /// Терминатор строки ответа по RFC 865 — CRLF.
    /// </summary>
    public const string LineTerminator = "\r\n";

    /// <summary>Кодировка ответа/запроса.</summary>
    public static readonly System.Text.Encoding Encoding = System.Text.Encoding.UTF8;

    /// <summary>Таймаут по умолчанию для клиентских запросов.</summary>
    public static readonly TimeSpan DefaultTimeout = TimeSpan.FromSeconds(5);

    /// <summary>Максимальный размер ответа (защита от мусора).</summary>
    public const int MaxResponseBytes = 8192;
}
