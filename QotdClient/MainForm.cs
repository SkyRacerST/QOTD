using System.ComponentModel;
using System.Net;
using QotdCommon;

namespace QotdClient;

public sealed class MainForm : Form
{
    // ---- Элементы управления ----
    private readonly TextBox _hostBox = new();
    private readonly NumericUpDown _portBox = new();
    private readonly Button _tcpButton = new();
    private readonly Button _udpButton = new();
    private readonly Label _quoteLabel = new();
    private readonly Label _metaLabel = new();
    private readonly StatusStrip _statusStrip = new();
    private readonly ToolStripStatusLabel _statusLabel = new();
    private readonly Label _hostLabel = new();
    private readonly Label _portLabel = new();

    public MainForm()
    {
        Text = "QOTD Client — Цитата дня (RFC 865)";
        MinimumSize = new Size(560, 420);
        Size = new Size(700, 480);
        StartPosition = FormStartPosition.CenterScreen;
        Font = new Font("Segoe UI", 10f);

        BuildLayout();
        LoadSettings();
    }

    private void BuildLayout()
    {
        var root = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 5,
            Padding = new Padding(16),
        };
        root.RowStyles.Add(new RowStyle(SizeType.AutoSize));      // host/port
        root.RowStyles.Add(new RowStyle(SizeType.AutoSize));      // buttons
        root.RowStyles.Add(new RowStyle(SizeType.Percent, 100));  // quote
        root.RowStyles.Add(new RowStyle(SizeType.AutoSize));      // meta
        root.RowStyles.Add(new RowStyle(SizeType.AutoSize));      // hint

        // --- host/port ---
        var top = new TableLayoutPanel
        {
            Dock = DockStyle.Top,
            AutoSize = true,
            ColumnCount = 4,
            RowCount = 1,
        };
        top.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        top.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        top.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        top.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 90));

        _hostLabel.Text = "Сервер:";
        _hostLabel.AutoSize = true;
        _hostLabel.Anchor = AnchorStyles.Left;
        _hostLabel.Margin = new Padding(0, 0, 8, 0);

        _hostBox.Text = "127.0.0.1";
        _hostBox.Dock = DockStyle.Fill;

        _portLabel.Text = "Порт:";
        _portLabel.AutoSize = true;
        _portLabel.Anchor = AnchorStyles.Left;
        _portLabel.Margin = new Padding(12, 0, 8, 0);

        _portBox.Minimum = 1;
        _portBox.Maximum = 65535;
        _portBox.Value = QotdProtocol.DefaultPort;
        _portBox.Dock = DockStyle.Fill;

        top.Controls.Add(_hostLabel, 0, 0);
        top.Controls.Add(_hostBox, 1, 0);
        top.Controls.Add(_portLabel, 2, 0);
        top.Controls.Add(_portBox, 3, 0);

        // --- buttons ---
        var buttons = new FlowLayoutPanel
        {
            Dock = DockStyle.Top,
            AutoSize = true,
            FlowDirection = FlowDirection.LeftToRight,
            Padding = new Padding(0, 12, 0, 12),
        };

        _tcpButton.Text = "Получить цитату (TCP)";
        _tcpButton.AutoSize = true;
        _tcpButton.Padding = new Padding(12, 6, 12, 6);
        _tcpButton.Click += async (_, _) => await RequestQuoteAsync(useTcp: true);

        _udpButton.Text = "Получить цитату (UDP)";
        _udpButton.AutoSize = true;
        _udpButton.Padding = new Padding(12, 6, 12, 6);
        _udpButton.Click += async (_, _) => await RequestQuoteAsync(useTcp: false);

        buttons.Controls.Add(_tcpButton);
        buttons.Controls.Add(_udpButton);

        // --- quote ---
        var quotePanel = new Panel
        {
            Dock = DockStyle.Fill,
            BorderStyle = BorderStyle.FixedSingle,
            Padding = new Padding(16),
            BackColor = Color.FromArgb(250, 250, 252),
        };

        _quoteLabel.Dock = DockStyle.Fill;
        _quoteLabel.TextAlign = ContentAlignment.MiddleCenter;
        _quoteLabel.Font = new Font("Segoe UI", 14f, FontStyle.Italic);
        _quoteLabel.ForeColor = Color.FromArgb(30, 30, 60);
        _quoteLabel.Text = "Нажмите кнопку, чтобы получить цитату дня.";
        quotePanel.Controls.Add(_quoteLabel);

        // --- meta ---
        _metaLabel.AutoSize = true;
        _metaLabel.ForeColor = Color.Gray;
        _metaLabel.Text = string.Empty;
        _metaLabel.Margin = new Padding(0, 8, 0, 0);

        // --- status strip ---
        _statusLabel.Text = "Готов";
        _statusStrip.Items.Add(_statusLabel);
        _statusStrip.Dock = DockStyle.Bottom;

        // --- сборка ---
        root.Controls.Add(top, 0, 0);
        root.Controls.Add(buttons, 0, 1);
        root.Controls.Add(quotePanel, 0, 2);
        root.Controls.Add(_metaLabel, 0, 3);

        Controls.Add(root);
        Controls.Add(_statusStrip);

        AcceptButton = _tcpButton;
    }

    private void LoadSettings()
    {
        // Простое сохранение настроек в %APPDATA%\QotdClient\settings.ini
        try
        {
            var dir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "QotdClient");
            var file = Path.Combine(dir, "settings.ini");
            if (File.Exists(file))
            {
                var lines = File.ReadAllLines(file);
                foreach (var line in lines)
                {
                    var parts = line.Split('=', 2);
                    if (parts.Length != 2) continue;
                    var key = parts[0].Trim();
                    var value = parts[1].Trim();
                    if (key == "host") _hostBox.Text = value;
                    if (key == "port" && int.TryParse(value, out var p)) _portBox.Value = p;
                }
            }
        }
        catch
        {
            // настройки не критичны
        }
    }

    private void SaveSettings()
    {
        try
        {
            var dir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "QotdClient");
            Directory.CreateDirectory(dir);
            var file = Path.Combine(dir, "settings.ini");
            File.WriteAllLines(file, new[]
            {
                "host=" + _hostBox.Text.Trim(),
                "port=" + ((int)_portBox.Value)
            });
        }
        catch
        {
            // игнорируем
        }
    }

    private async Task RequestQuoteAsync(bool useTcp)
    {
        var host = _hostBox.Text.Trim();
        if (string.IsNullOrWhiteSpace(host))
        {
            MessageBox.Show(this, "Укажите адрес сервера.", "Внимание",
                MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        var port = (int)_portBox.Value;

        // Разрешаем localhost / имя хоста
        if (host.Equals("localhost", StringComparison.OrdinalIgnoreCase))
            host = "127.0.0.1";

        if (!IPAddress.TryParse(host, out _))
        {
            try
            {
                var ips = await Dns.GetHostAddressesAsync(host);
                if (ips.Length > 0) host = ips[0].ToString();
            }
            catch
            {
                MessageBox.Show(this, $"Не удалось разрешить адрес '{host}'.", "Ошибка",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }
        }

        SetBusy(true, $"Запрос по {(useTcp ? "TCP" : "UDP")} → {host}:{port} ...");

        try
        {
            QuoteResponse response = useTcp
                ? await QotdCommon.QotdClient.GetQuoteTcpAsync(host, port)
                : await QotdCommon.QotdClient.GetQuoteUdpAsync(host, port);

            _quoteLabel.Text = string.IsNullOrWhiteSpace(response.Text)
                ? "(пустой ответ)"
                : response.Text;
            _metaLabel.Text = $"{response.Transport} · {response.Host}:{response.Port} · {DateTime.Now:HH:mm:ss}";
            SetStatus($"Успешно: ответ получен по {response.Transport} за {DateTime.Now:HH:mm:ss}");
        }
        catch (TimeoutException)
        {
            SetStatus("Таймаут");
            MessageBox.Show(this, "Сервер не ответил за отведённое время.", "Таймаут",
                MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
        catch (System.Net.Sockets.SocketException ex)
        {
            SetStatus("Ошибка сети");
            MessageBox.Show(this, $"Сетевая ошибка: {ex.Message}", "Ошибка",
                MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
        catch (Exception ex)
        {
            SetStatus("Ошибка");
            MessageBox.Show(this, $"Ошибка: {ex.Message}", "Ошибка",
                MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
        finally
        {
            SetBusy(false, null);
        }
    }

    private void SetBusy(bool busy, string? status)
    {
        _tcpButton.Enabled = !busy;
        _udpButton.Enabled = !busy;
        _hostBox.Enabled = !busy;
        _portBox.Enabled = !busy;
        UseWaitCursor = busy;
        if (status is not null) SetStatus(status);
    }

    private void SetStatus(string text) => _statusLabel.Text = text;

    protected override void OnFormClosing(FormClosingEventArgs e)
    {
        SaveSettings();
        base.OnFormClosing(e);
    }
}
