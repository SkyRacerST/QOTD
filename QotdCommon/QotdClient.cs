using System.Net.Sockets;

namespace QotdCommon;

/// <summary>
/// Клиентская реализация QOTD (RFC 865) — TCP и UDP.
/// </summary>
public static class QotdClient
{
    /// <summary>
    /// Запрос цитаты по TCP. Сервер сразу присылает одну цитату и закрывает соединение.
    /// </summary>
    public static async Task<QuoteResponse> GetQuoteTcpAsync(
        string host,
        int port = QotdProtocol.DefaultPort,
        TimeSpan? timeout = null,
        CancellationToken cancellationToken = default)
    {
        timeout ??= QotdProtocol.DefaultTimeout;
        using var cts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        cts.CancelAfter(timeout.Value);

        using var tcp = new TcpClient();
        await tcp.ConnectAsync(host, port, cts.Token).ConfigureAwait(false);

        using var stream = tcp.GetStream();
        var buffer = new byte[QotdProtocol.MaxResponseBytes];
        using var ms = new MemoryStream();

        int total = 0;
        try
        {
            int read;
            while ((read = await stream.ReadAsync(buffer.AsMemory(0, buffer.Length), cts.Token).ConfigureAwait(false)) > 0)
            {
                total += read;
                if (total > QotdProtocol.MaxResponseBytes)
                {
                    throw new InvalidOperationException("Ответ превышает допустимый размер.");
                }
                ms.Write(buffer, 0, read);
            }
        }
        catch (OperationCanceledException)
        {
            throw new TimeoutException($"Таймаут ожидания ответа от {host}:{port}.");
        }

        var text = QotdProtocol.Encoding.GetString(ms.ToArray()).TrimEnd('\r', '\n');
        return new QuoteResponse(text, host, port, "TCP");
    }

    /// <summary>
    /// Запрос цитаты по UDP. Отправляем пустую датаграмму, ждём ответную.
    /// </summary>
    public static async Task<QuoteResponse> GetQuoteUdpAsync(
        string host,
        int port = QotdProtocol.DefaultPort,
        TimeSpan? timeout = null,
        CancellationToken cancellationToken = default)
    {
        timeout ??= QotdProtocol.DefaultTimeout;
        using var cts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        cts.CancelAfter(timeout.Value);

        using var udp = new UdpClient();
        udp.Client.ReceiveTimeout = (int)timeout.Value.TotalMilliseconds;

        // RFC 865: содержимое датаграммы клиента игнорируется; отправляем пустую.
        var sendBytes = Array.Empty<byte>();
        await udp.SendAsync(sendBytes, sendBytes.Length, host, port).ConfigureAwait(false);

        UdpReceiveResult result;
        try
        {
            result = await udp.ReceiveAsync(cts.Token).ConfigureAwait(false);
        }
        catch (OperationCanceledException)
        {
            throw new TimeoutException($"Таймаут ожидания UDP-ответа от {host}:{port}.");
        }

        var text = QotdProtocol.Encoding.GetString(result.Buffer).TrimEnd('\r', '\n');
        return new QuoteResponse(text, host, port, "UDP");
    }
}

/// <summary>Результат запроса цитаты.</summary>
public sealed record QuoteResponse(string Text, string Host, int Port, string Transport);
