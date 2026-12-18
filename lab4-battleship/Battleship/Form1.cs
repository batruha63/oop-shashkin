using Battleship.Model;
using System.Globalization;
using static Battleship.Model.Player;

namespace Battleship;

public partial class Form1 : Form
{
    private const int CellSize = 30;
    private const int HeaderSize = 26;
    private static readonly string[] ColumnLabels = { "А", "Б", "В", "Г", "Д", "Е", "Ж", "З", "И", "К" };

    private readonly Game _game = new();
    private readonly Button[,] _myButtons = new Button[Board.Size, Board.Size];
    private readonly Button[,] _enemyButtons = new Button[Board.Size, Board.Size];

    private Connection? _connection;
    private CancellationTokenSource? _cts;
    private bool _waitingShotResponse;
    private bool _isHost;
    private bool _manualMode;
    private int _manualShipIndex;
    private bool _manualHorizontal = true;
    private readonly LocalPlayer _localPlayer = new();
    private Player? _opponent;
    private Board? _botSecretBoard;
    private bool _botMatchActive;


    public Form1()
    {
        InitializeComponent();

        BuildBoardGrid(panelMyBoard, _myButtons, clickable: false);
        BuildBoardGrid(panelEnemyBoard, _enemyButtons, clickable: true);

        btnHost.Click += async (_, _) => await StartHostAsync();
        btnConnect.Click += async (_, _) => await StartConnectAsync();
        btnRearrange.Click += (_, _) => RearrangeFleet();
        btnManual.Click += (_, _) => StartManualPlacement();
        btnNewGame.Click += async (_, _) => await StartNewGameAsync();
        btnBot.Click += (_, _) => StartBotMatch();
        KeyPreview = true;
        KeyDown += (_, e) =>
        {
            if (_manualMode && e.KeyCode == Keys.R)
            {
                _manualHorizontal = !_manualHorizontal;
                RenderBoards();
            }
        };

        FormClosing += (_, _) => CloseConnection();

        RenderBoards();
    }

    private void BuildBoardGrid(Panel panel, Button[,] buttons, bool clickable)
    {
        panel.Controls.Clear();

        for (int i = 0; i < Board.Size; i++)
        {
            var colLabel = new Label
            {
                Text = ColumnLabels[i],
                TextAlign = ContentAlignment.MiddleCenter,
                Location = new Point(HeaderSize + i * CellSize, 0),
                Size = new Size(CellSize, HeaderSize)
            };
            panel.Controls.Add(colLabel);

            var rowLabel = new Label
            {
                Text = (i + 1).ToString(CultureInfo.InvariantCulture),
                TextAlign = ContentAlignment.MiddleCenter,
                Location = new Point(0, HeaderSize + i * CellSize),
                Size = new Size(HeaderSize, CellSize)
            };
            panel.Controls.Add(rowLabel);
        }

        for (int y = 0; y < Board.Size; y++)
        {
            for (int x = 0; x < Board.Size; x++)
            {
                int cx = x;
                int cy = y;
                var btn = new Button
                {
                    Location = new Point(HeaderSize + x * CellSize, HeaderSize + y * CellSize),
                    Size = new Size(CellSize, CellSize),
                    Margin = Padding.Empty,
                    Padding = Padding.Empty,
                    FlatStyle = FlatStyle.Flat,
                    TabStop = false,
                    Font = new Font(Font.FontFamily, 10f, FontStyle.Bold)
                };
                btn.FlatAppearance.BorderColor = Color.SteelBlue;

                if (clickable)
                {
                    btn.Click += async (_, _) => await OnEnemyCellClickAsync(cx, cy);
                }
                else
                {
                    btn.MouseEnter += (_, _) => PreviewManualShip(cx, cy);
                    btn.MouseLeave += (_, _) => { if (_manualMode) RenderBoards(); };
                    btn.MouseUp += (_, e) => OnMyCellMouseUp(cx, cy, e.Button);
                }

                buttons[x, y] = btn;
                panel.Controls.Add(btn);
            }
        }
    }
    private void RearrangeFleet()
    {
        try
        {
            _manualMode = false;
            _game.MyBoard.AutoPlaceFleet();
            RenderBoards();
            lblStatus.Text = "Флот расставлен заново.";
        }
        catch (RuleException ex)
        {
            lblStatus.Text = ex.Message;
        }
    }


    private async Task StartHostAsync()
    {
        _botMatchActive = false;
        _localPlayer.Reset();

        if (!TryReadPort(out int port))
            return;

        CloseConnection();
        _cts = new CancellationTokenSource();
        var conn = new Connection();
        _connection = conn;

        SetNetworkButtonsEnabled(false);
        lblTurn.Text = "Ожидание соперника...";
        lblStatus.Text = $"Порт {port} открыт. Ждём подключения.";

        try
        {
            await conn.HostAsync(port, _cts.Token);
            if (_connection != conn)
                return;

            _isHost = true;
            BeginMatch(myTurnFirst: true);
            _ = ListenLoopAsync(conn);
        }
        catch (OperationCanceledException)
        {
        }
        catch (Exception ex)
        {
            HandleDisconnect($"Не удалось создать игру: {ex.Message}");
        }
    }

    private async Task StartConnectAsync()
    {
        _botMatchActive = false;
        _localPlayer.Reset();

        string host = txtHost.Text.Trim();
        if (string.IsNullOrWhiteSpace(host))
        {
            lblStatus.Text = "Введите адрес (IP) соперника.";
            return;
        }

        if (!TryReadPort(out int port))
            return;

        CloseConnection();
        _cts = new CancellationTokenSource();
        var conn = new Connection();
        _connection = conn;

        SetNetworkButtonsEnabled(false);
        lblTurn.Text = "Подключение...";
        lblStatus.Text = $"Подключаемся к {host}:{port}...";

        try
        {
            await conn.ConnectAsync(host, port, _cts.Token);
            if (_connection != conn)
                return;
            _isHost = false;
            BeginMatch(myTurnFirst: false);
            _ = ListenLoopAsync(conn);
        }
        catch (OperationCanceledException)
        {
        }
        catch (Exception ex)
        {
            HandleDisconnect($"Не удалось подключиться: {ex.Message}");
        }
    }
    private void BeginMatch(bool myTurnFirst)
    {
        _waitingShotResponse = false;
        btnRearrange.Enabled = true;
        _game.StartMatch(myTurnFirst);
        RenderBoards();
        UpdateTurnLabel();
        lblStatus.Text = myTurnFirst
            ? "Соперник подключился. Стреляйте по правому полю."
            : "Подключение установлено. Ждите выстрел соперника.";
    }

    private async Task OnEnemyCellClickAsync(int x, int y)
    {
        try
        {
            if (_botMatchActive)
            {
                _game.ValidateMyShot(x, y);
                _localPlayer.SubmitClick(x, y);
                return;
            }

            if (_connection is not { IsConnected: true })
                throw new RuleException("Сначала создайте игру или подключитесь к сопернику");

            if (_waitingShotResponse)
                throw new RuleException("Дождитесь результата предыдущего выстрела");

            _game.ValidateMyShot(x, y);
            _waitingShotResponse = true;
            await _connection.SendAsync($"SHOT {x} {y}");
            lblStatus.Text = $"Выстрел по {FormatCoord(x, y)}...";
        }
        catch (RuleException ex)
        {
            lblStatus.Text = ex.Message;
        }
        catch (Exception)
        {
            _waitingShotResponse = false;
            HandleDisconnect("Соединение с соперником разорвано.");
        }
    }

    private async Task ListenLoopAsync(Connection conn)
    {
        try
        {
            while (conn.IsConnected)
            {
                string? line = await conn.ReceiveAsync();
                if (line is null)
                    break;

                if (_connection != conn)
                    return;

                await ProcessIncomingLineAsync(conn, line);
            }

            if (_connection == conn && _game.State != GameState.Over)
                HandleDisconnect("Соперник отключился.");
        }
        catch (Exception)
        {
            if (_connection == conn && _game.State != GameState.Over)
                HandleDisconnect("Соединение с соперником потеряно.");
        }
    }

    private async Task ProcessIncomingLineAsync(Connection conn, string line)
    {
        string[] parts = line.Trim().Split(' ', StringSplitOptions.RemoveEmptyEntries);
        if (parts.Length < 3)
            return;

        if (!int.TryParse(parts[1], out int x) || !int.TryParse(parts[2], out int y))
            return;

        if (parts[0] == "RESET")
        {
            _manualMode = false;
            _waitingShotResponse = false;
            _game.ResetToPlacing();
            BeginMatch(myTurnFirst: _isHost);
            lblStatus.Text = "Соперник начал новую партию. Можно переставить флот.";
            return;
        }

        if (parts[0] == "SHOT")
        {
            try
            {
                var (result, sunkShip) = _game.ReceiveEnemyShot(x, y);
                string reply = result switch
                {
                    ShotResult.Miss => $"RES {x} {y} MISS",
                    ShotResult.Hit => $"RES {x} {y} HIT",
                    ShotResult.Sunk when sunkShip is not null =>
                        $"RES {x} {y} SUNK {string.Join(";", sunkShip.Cells.Select(c => $"{c.X},{c.Y}"))}",
                    _ => $"RES {x} {y} MISS"
                };

                await conn.SendAsync(reply);
                RenderBoards();
                UpdateTurnLabel();
                lblStatus.Text = $"Соперник ({FormatCoord(x, y)}): {ResultToText(result)}";
            }
            catch (RuleException ex)
            {
                lblStatus.Text = ex.Message;
            }
            return;
        }

        if (parts[0] == "RES" && parts.Length >= 4)
        {
            _waitingShotResponse = false;
            ShotResult result = parts[3] switch
            {
                "HIT" => ShotResult.Hit,
                "SUNK" => ShotResult.Sunk,
                _ => ShotResult.Miss
            };

            List<Coord>? sunkCells = null;
            if (result == ShotResult.Sunk && parts.Length >= 5)
                sunkCells = ParseCoords(parts[4]);

            _game.ApplyMyShotResult(x, y, result, sunkCells);
            RenderBoards();
            UpdateTurnLabel();
            lblStatus.Text = $"Ваш выстрел ({FormatCoord(x, y)}): {ResultToText(result)}";
        }
    }

    private static List<Coord> ParseCoords(string raw)
    {
        var list = new List<Coord>();
        foreach (string token in raw.Split(';', StringSplitOptions.RemoveEmptyEntries))
        {
            string[] xy = token.Split(',');
            if (xy.Length == 2 && int.TryParse(xy[0], out int cx) && int.TryParse(xy[1], out int cy))
                list.Add(new Coord(cx, cy));
        }
        return list;
    }

    private void RenderBoards()
    {
        for (int y = 0; y < Board.Size; y++)
        {
            for (int x = 0; x < Board.Size; x++)
            {
                ApplyCellStyle(_myButtons[x, y], _game.MyBoard.GetCell(x, y), showShips: true);
                ApplyCellStyle(_enemyButtons[x, y], _game.EnemyBoard.GetCell(x, y), showShips: false);
            }
        }
    }

    private static void ApplyCellStyle(Button btn, Cell cell, bool showShips)
    {
        switch (cell)
        {
            case Cell.Empty:
                btn.BackColor = Color.AliceBlue;
                btn.ForeColor = Color.Black;
                btn.Text = "";
                break;
            case Cell.Ship:
                btn.BackColor = showShips ? Color.SlateGray : Color.AliceBlue;
                btn.ForeColor = Color.Black;
                btn.Text = "";
                break;
            case Cell.Miss:
                btn.BackColor = Color.LightCyan;
                btn.ForeColor = Color.SteelBlue;
                btn.Text = "•";
                break;
            case Cell.Hit:
                btn.BackColor = Color.IndianRed;
                btn.ForeColor = Color.White;
                btn.Text = "×";
                break;
        }
    }

    private void UpdateTurnLabel()
    {
        lblTurn.Text = _game.State switch
        {
            GameState.Placing => "Ожидание подключения",
            GameState.MyTurn => "Ваш ход",
            GameState.EnemyTurn => "Ход соперника",
            GameState.Over => _game.IsVictory == true ? "Победа" : "Поражение",
            _ => ""
        };
    }

    private void HandleDisconnect(string message)
    {
        CloseConnection();
        _waitingShotResponse = false;
        SetNetworkButtonsEnabled(true);
        btnRearrange.Enabled = true;
        lblTurn.Text = "Нет подключения";
        lblStatus.Text = message;
    }

    private void CloseConnection()
    {
        try { _cts?.Cancel(); } catch { }
        _cts?.Dispose();
        _cts = null;

        _connection?.Dispose();
        _connection = null;
    }

    private void SetNetworkButtonsEnabled(bool enabled)
    {
        btnHost.Enabled = enabled;
        btnConnect.Enabled = enabled;
    }

    private bool TryReadPort(out int port)
    {
        if (!int.TryParse(txtPort.Text.Trim(), out port) || port is < 1 or > 65535)
        {
            lblStatus.Text = "Порт должен быть числом от 1 до 65535.";
            return false;
        }
        return true;
    }

    private static string FormatCoord(int x, int y) => $"{ColumnLabels[x]}{y + 1}";

    private static string ResultToText(ShotResult result) => result switch
    {
        ShotResult.Miss => "Мимо",
        ShotResult.Hit => "Ранил",
        ShotResult.Sunk => "Убил",
        _ => ""
    };
    private void StartManualPlacement()
    {
        try
        {
            _game.ClearMyBoard();
            _manualMode = true;
            _manualShipIndex = 0;
            _manualHorizontal = true;
            RenderBoards();
            UpdateManualStatus();
        }
        catch (RuleException ex)
        {
            lblStatus.Text = ex.Message;
        }
    }

    private void PreviewManualShip(int x, int y)
    {
        if (!_manualMode || _manualShipIndex >= Board.FleetSizes.Length)
            return;

        RenderBoards();
        int len = Board.FleetSizes[_manualShipIndex];
        bool ok = _game.MyBoard.CanPlaceShip(x, y, len, _manualHorizontal);
        Color color = ok ? Color.LightGreen : Color.LightCoral;

        for (int i = 0; i < len; i++)
        {
            int px = _manualHorizontal ? x + i : x;
            int py = _manualHorizontal ? y : y + i;
            if (px >= 0 && px < Board.Size && py >= 0 && py < Board.Size)
                _myButtons[px, py].BackColor = color;
        }
    }

    private void OnMyCellMouseUp(int x, int y, MouseButtons button)
    {
        if (!_manualMode || _manualShipIndex >= Board.FleetSizes.Length)
            return;

        if (button == MouseButtons.Right)
        {
            _manualHorizontal = !_manualHorizontal;
            PreviewManualShip(x, y);
            return;
        }

        if (button != MouseButtons.Left)
            return;

        try
        {
            int len = Board.FleetSizes[_manualShipIndex];
            _game.MyBoard.PlaceShip(x, y, len, _manualHorizontal);
            _manualShipIndex++;

            if (_manualShipIndex >= Board.FleetSizes.Length)
            {
                _manualMode = false;
                lblStatus.Text = "Все 10 кораблей расставлены вручную.";
            }
            else
            {
                UpdateManualStatus();
            }

            RenderBoards();
        }
        catch (RuleException ex)
        {
            lblStatus.Text = ex.Message;
        }
    }

    private void UpdateManualStatus()
    {
        int len = Board.FleetSizes[_manualShipIndex];
        lblStatus.Text = $"Поставьте корабль на {len} кл. (ПКМ или R — поворот).";
    }

    private async Task StartNewGameAsync()
    {
        _manualMode = false;
        _waitingShotResponse = false;

        if (_connection is { IsConnected: true })
        {
            try
            {
                await _connection.SendAsync("RESET 0 0");
            }
            catch
            {
                HandleDisconnect("Не удалось отправить сброс партии.");
                return;
            }
        }

        _game.ResetToPlacing();
        if (_botMatchActive)
        {
            StartBotMatch();
            return;
        }

        if (_connection is { IsConnected: true })
            BeginMatch(myTurnFirst: _isHost);
        else
            btnRearrange.Enabled = true;

        RenderBoards();
        UpdateTurnLabel();
        lblStatus.Text = "Начата новая партия. Можно переставить флот.";
    }
    private void StartBotMatch()
    {
        CloseConnection();
        _manualMode = false;
        _waitingShotResponse = false;
        _botMatchActive = true;

        _localPlayer.Reset();
        var bot = new BotPlayer();
        bot.Reset();
        _opponent = bot;

        _botSecretBoard = new Board();
        _botSecretBoard.AutoPlaceFleet();

        _game.StartMatch(myTurnFirst: true);
        RenderBoards();
        UpdateTurnLabel();
        lblStatus.Text = "Игра против бота началась. Ваш ход!";

        _ = RunBotLoopAsync();
    }

    private async Task RunBotLoopAsync()
    {
        try
        {
            while (_botMatchActive && _game.State != GameState.Over && _opponent is not null)
            {
                if (_game.State == GameState.MyTurn)
                {
                    Coord shot = await _game.RequestShotFromAsync(_localPlayer);
                    if (!_botMatchActive || _botSecretBoard is null)
                        return;

                    var (result, sunkShip) = _botSecretBoard.ReceiveShot(shot.X, shot.Y);
                    _game.ApplyMyShotResult(shot.X, shot.Y, result, sunkShip?.Cells);
                    _localPlayer.NotifyShotResult(shot, result, sunkShip?.Cells);
                    RenderBoards();
                    UpdateTurnLabel();
                    lblStatus.Text = $"Ваш выстрел ({FormatCoord(shot.X, shot.Y)}): {ResultToText(result)}";
                }
                else if (_game.State == GameState.EnemyTurn)
                {
                    await Task.Delay(350);
                    if (!_botMatchActive)
                        return;

                    Coord shot = await _game.RequestShotFromAsync(_opponent);
                    var (result, sunkShip) = _game.ReceiveEnemyShot(shot.X, shot.Y);
                    _opponent.NotifyShotResult(shot, result, sunkShip?.Cells);
                    RenderBoards();
                    UpdateTurnLabel();
                    lblStatus.Text = $"{_opponent.Name} ({FormatCoord(shot.X, shot.Y)}): {ResultToText(result)}";
                }
            }
        }
        catch (OperationCanceledException)
        {
        }
        catch (RuleException ex)
        {
            lblStatus.Text = ex.Message;
        }
    }

    private void btnConnect_Click(object sender, EventArgs e)
    {

    }
}
