using System.Net;
using System.Net.Sockets;
using QotdCommon;

namespace QotdServer;

internal static class Program
{
    private static async Task<int> Main(string[] args)
    {
        Console.OutputEncoding = System.Text.Encoding.UTF8;

        // Порт можно переопределить первым аргументом (для отладки), по умолчанию 17.
        var port = QotdProtocol.DefaultPort;
        if (args.Length > 0 && int.TryParse(args[0], out var p) && p is > 0 and <= 65535)
        {
            port = p;
        }

        var dbPath = Path.Combine(AppContext.BaseDirectory, "quotes.db");
        var repository = new QuoteRepository(dbPath);

        Console.WriteLine("=========================================");
        Console.WriteLine(" QOTD Server (RFC 865)");
        Console.WriteLine("=========================================");
        Console.WriteLine($" База данных : {dbPath}");
        Console.WriteLine($" Цитат в БД  : {repository.Count()}");
        Console.WriteLine($" Порт        : {port} (TCP + UDP)");
        Console.WriteLine("=========================================");
        Console.WriteLine(" Ctrl+C — остановка сервера.");
        Console.WriteLine();

        using var cts = new CancellationTokenSource();
        Console.CancelKeyPress += (_, e) =>
        {
            e.Cancel = true;
            cts.Cancel();
            Console.WriteLine("\nПолучен сигнал остановки, завершаем работу...");
        };

        var tcpTask = RunTcpServerAsync(repository, port, cts.Token);
        var udpTask = RunUdpServerAsync(repository, port, cts.Token);

        try
        {
            await Task.WhenAll(tcpTask, udpTask).ConfigureAwait(false);
        }
        catch (OperationCanceledException)
        {
            // нормальное завершение
        }
        catch (SocketException ex) when (ex.SocketErrorCode == SocketError.AddressAlreadyInUse)
        {
            Console.ForegroundColor = ConsoleColor.Red;
            Console.WriteLine($"Ошибка: порт {port} уже занят. Освободите порт или запустите с другим портом: QotdServer <port>");
            Console.ResetColor();
            return 1;
        }
        catch (Exception ex)
        {
            Console.ForegroundColor = ConsoleColor.Red;
            Console.WriteLine($"Неожиданная ошибка: {ex.Message}");
            Console.ResetColor();
            return 1;
        }

        Console.WriteLine("Сервер остановлен.");
        return 0;
    }

    // ---------- TCP (RFC 865) ----------
    private static async Task RunTcpServerAsync(QuoteRepository repo, int port, CancellationToken ct)
    {
        var listener = new TcpListener(IPAddress.Any, port);
        listener.Start(backlog: 128);
        Console.WriteLine($"[TCP] Слушаем 0.0.0.0:{port}");

        try
        {
            while (!ct.IsCancellationRequested)
            {
                TcpClient client;
                try
                {
                    client = await listener.AcceptTcpClientAsync(ct).ConfigureAwait(false);
                }
                catch (OperationCanceledException) { break; }

                _ = HandleTcpClientAsync(client, repo, ct);
            }
        }
        finally
        {
            listener.Stop();
            Console.WriteLine("[TCP] Остановлен.");
        }
    }

    private static async Task HandleTcpClientAsync(TcpClient client, QuoteRepository repo, CancellationToken ct)
    {
        var remote = client.Client.RemoteEndPoint?.ToString() ?? "?";
        try
        {
            using (client)
            {
                client.NoDelay = true;
                var quote = repo.GetRandomQuote();
                var payload = QotdProtocol.Encoding.GetBytes(quote.ToString() + QotdProtocol.LineTerminator);

                await using var stream = client.GetStream();
                await stream.WriteAsync(payload, ct).ConfigureAwait(false);
                await stream.FlushAsync(ct).ConfigureAwait(false);

                // Закрываем соединение (сервер закрывает — так требует RFC 865).
                client.Client.Shutdown(SocketShutdown.Send);

                Console.WriteLine($"[TCP] {remote} → {quote.Author}");
            }
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            Console.WriteLine($"[TCP] Ошибка с {remote}: {ex.Message}");
        }
    }

    // ---------- UDP (RFC 865) ----------
    private static async Task RunUdpServerAsync(QuoteRepository repo, int port, CancellationToken ct)
    {
        using var udp = new UdpClient(new IPEndPoint(IPAddress.Any, port));
        Console.WriteLine($"[UDP] Слушаем 0.0.0.0:{port}");

        try
        {
            while (!ct.IsCancellationRequested)
            {
                UdpReceiveResult result;
                try
                {
                    result = await udp.ReceiveAsync(ct).ConfigureAwait(false);
                }
                catch (OperationCanceledException) { break; }
                catch (SocketException ex)
                {
                    Console.WriteLine($"[UDP] Ошибка приёма: {ex.Message}");
                    continue;
                }

                var remote = result.RemoteEndPoint;
                try
                {
                    var quote = repo.GetRandomQuote();
                    var payload = QotdProtocol.Encoding.GetBytes(quote.ToString() + QotdProtocol.LineTerminator);
                    await udp.SendAsync(payload, payload.Length, remote).ConfigureAwait(false);

                    Console.WriteLine($"[UDP] {remote} → {quote.Author}");
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"[UDP] Ошибка ответа {remote}: {ex.Message}");
                }
            }
        }
        finally
        {
            Console.WriteLine("[UDP] Остановлен.");
        }
    }
}
