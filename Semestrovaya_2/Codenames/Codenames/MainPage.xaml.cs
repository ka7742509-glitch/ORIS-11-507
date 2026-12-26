using System.Collections.ObjectModel;
using Codenames.Services;
using Codenames.Shared;
using Codenames.ViewModels;

namespace Codenames;

public partial class MainPage : ContentPage
{
    private const int BoardSize = 25;

    private readonly CardViewModel[] _cards = new CardViewModel[BoardSize];
    private readonly Border[] _borders = new Border[BoardSize];
    private readonly Label[] _wordLabels = new Label[BoardSize];
    private readonly Label[] _hintLabels = new Label[BoardSize];
    private readonly Grid[] _cardGrids = new Grid[BoardSize];

    private GameClient? _client;
    private Player? _me;
    private string _phase = "Waiting";
    private string _currentTeam = "Red";
    private string? _lastTeam;
    private string? _sessionNotice;
    private bool _connected;
    private bool _rejected;
    private bool _busy;

    public ObservableCollection<Player> Players { get; } = new();
    public ObservableCollection<string> Log { get; } = new();

    public MainPage()
    {
        InitializeComponent();

        PlayersList.ItemsSource = Players;
        LogList.ItemsSource = Log;
        GenderPicker.ItemsSource = new List<string> { "Мужской", "Женский", "Не указан" };
        GenderPicker.SelectedItem = "Не указан";

        BuildBoard();

        SizeChanged += (_, _) => SafeApplyLayout();
        SafeApplyLayout();
    }

    private void BuildBoard()
    {
        BoardGrid.Children.Clear();

        for (int i = 0; i < BoardSize; i++)
        {
            var vm = new CardViewModel { Index = i, Word = string.Empty };
            _cards[i] = vm;

            var wordLabel = new Label
            {
                FontSize = 15,
                MaxLines = 2,
                FontAttributes = FontAttributes.Bold,
                HorizontalTextAlignment = TextAlignment.Center,
                VerticalTextAlignment = TextAlignment.Center,
                LineBreakMode = LineBreakMode.WordWrap
            };
            wordLabel.SetBinding(Label.TextProperty, nameof(CardViewModel.Word));
            wordLabel.SetBinding(Label.TextColorProperty, nameof(CardViewModel.Foreground));

            var hintLabel = new Label
            {
                FontSize = 9,
                MaxLines = 1,
                HorizontalTextAlignment = TextAlignment.Center,
                VerticalTextAlignment = TextAlignment.Center,
                LineBreakMode = LineBreakMode.TailTruncation
            };
            hintLabel.SetBinding(Label.TextProperty, nameof(CardViewModel.Hint));
            hintLabel.SetBinding(Label.TextColorProperty, nameof(CardViewModel.Foreground));

            var inner = new Grid
            {
                RowDefinitions = new RowDefinitionCollection(
                    new RowDefinition(GridLength.Star),
                    new RowDefinition(new GridLength(15)))
            };
            inner.Add(wordLabel, 0, 0);
            inner.Add(hintLabel, 0, 1);

            var border = new Border
            {
                Padding = new Thickness(4, 3),
                StrokeThickness = 0,
                StrokeShape = new Microsoft.Maui.Controls.Shapes.RoundRectangle { CornerRadius = new CornerRadius(10) },
                BindingContext = vm,
                Content = inner
            };
            border.SetBinding(BackgroundColorProperty, nameof(CardViewModel.Background));

            int index = i;
            var tap = new TapGestureRecognizer();
            tap.Tapped += async (_, _) => await OnCardTappedAsync(index);
            border.GestureRecognizers.Add(tap);

            _wordLabels[i] = wordLabel;
            _hintLabels[i] = hintLabel;
            _cardGrids[i] = inner;
            _borders[i] = border;

            BoardGrid.Add(border, i % 5, i / 5);
        }

        BoardGrid.IsVisible = false;
    }

    private async void OnConnectClicked(object? sender, EventArgs e)
    {
        if (_busy) return;

        try
        {
            string name = NameEntry.Text?.Trim() ?? string.Empty; 
            string gender = GenderPicker.SelectedItem as string ?? "Не указан";
            string host = HostEntry.Text?.Trim() ?? "127.0.0.1";
            string portText = PortEntry.Text?.Trim() ?? "8888";

            if (name.Length == 0)
            {
                ShowLoginError("Введите никнейм.");
                return;
            }
            
            if (string.IsNullOrWhiteSpace(gender))
            {
                gender = "Не указан";
            }
            
            if (!int.TryParse(portText, out int port) || port < 1 || port > 65535)
            {
                ShowLoginError("Некорректный порт.");
                return;
            }

            _busy = true;
            LoginErrorLabel.IsVisible = false;
            _sessionNotice = null;
            ConnectButton.IsEnabled = false;
            ConnectButton.Text = "Подключение...";

            var client = new GameClient();
            client.MessageReceived += OnMessageReceived;
            client.Disconnected += OnDisconnected;
            _client = client;

            try
            {
                await _client.ConnectAsync(host, port, name, gender);
            }
            catch (Exception ex)
            {
                client.MessageReceived -= OnMessageReceived;
                client.Disconnected -= OnDisconnected;
                client.Dispose();
                _client = null;
                ShowLoginError($"Не удалось подключиться: {ex.Message}");
                return;
            }

            _connected = true;
            LoginPanel.IsVisible = false;
            GamePanel.IsVisible = true;
            AddLog($"Подключились к {host}:{port} как {name}");
            SafeApplyLayout();
        }
        catch (Exception ex)
        {
            ShowLoginError($"Ошибка: {ex.Message}");
        }
        finally
        {
            _busy = false;
            ConnectButton.IsEnabled = true;
            ConnectButton.Text = "Подключиться";
        }
    }

    private void OnExitClicked(object? sender, EventArgs e)
    {
        try { ResetToLogin(); } catch { }
    }

    private async void OnSendClueClicked(object? sender, EventArgs e)
    {
        try
        {
            if (_client is null) return;

            string word = ClueWordEntry.Text?.Trim() ?? string.Empty;
            string numberText = ClueNumberEntry.Text?.Trim() ?? string.Empty;

            if (word.Length == 0 || word.Any(char.IsWhiteSpace))
            {
                await DisplayAlertAsync("Подсказка", "Нужно ровно одно слово без пробелов.", "ОК");
                return;
            }

            if (!int.TryParse(numberText, out int number) || number < 1 || number > 9)
            {
                await DisplayAlertAsync("Подсказка", "Число должно быть от 1 до 9.", "ОК");
                return;
            }

            await _client.SendAsync(new GameMessage { Type = "Clue", ClueWord = word, ClueNumber = number });
            ClueWordEntry.Text = string.Empty;
            ClueNumberEntry.Text = string.Empty;
        }
        catch (Exception ex)
        {
            AddLog($"Ошибка отправки подсказки: {ex.Message}");
        }
    }

    private async void OnRestartClicked(object? sender, EventArgs e)
    {
        try
        {
            if (_client is null) return;
            await _client.SendAsync(new GameMessage { Type = "Restart" });
        }
        catch (Exception ex)
        {
            AddLog($"Ошибка запроса новой игры: {ex.Message}");
        }
    }
    
    private async void OnPassClicked(object? sender, EventArgs e)
    {
        if (_client is null)
        {
            return;
        }

        try
        {
            await _client.SendAsync(new GameMessage { Type = "Pass" });
        }
        catch (Exception ex)
        {
            AddLog($"Ошибка отправки: {ex.Message}");
        }
    }

    private async Task OnCardTappedAsync(int index)
    {
        try
        {
            if (_client is null || _me is null) return;
            if (index < 0 || index >= BoardSize) return;
            if (_cards[index].Revealed is not null) return;

            if (_phase != "Guess")
            {
                AddLog("Сейчас нельзя открывать карты: ждём подсказку капитана.");
                return;
            }

            if (_me.Role != "Operative" || _me.Team != _currentTeam)
            {
                AddLog("Открывать карты может только агент активной команды.");
                return;
            }

            await _client.SendAsync(new GameMessage { Type = "Guess", CardIndex = index });
        }
        catch (Exception ex)
        {
            AddLog($"Ошибка отправки хода: {ex.Message}");
        }
    }

    private void OnMessageReceived(GameMessage message)
    {
        MainThread.BeginInvokeOnMainThread(() =>
        {
            try
            {
                HandleMessage(message);
            }
            catch (Exception ex)
            {
                AddLog($"Ошибка обработки сообщения: {ex.Message}");
            }
        });
    }

    private void HandleMessage(GameMessage message)
    {
        switch (message.Type)
        {
            case "JoinRejected":
                _rejected = true;
                ResetToLogin();
                ShowLoginError(message.Reason ?? "Сервер отклонил подключение.");
                break;

            case "Players":
                SetPlayers(message.Players);
                break;

            case "GameState":
                if (!string.IsNullOrEmpty(message.PlayerId))
                {
                    _me = message.Players?.FirstOrDefault(p => p.Id == message.PlayerId) ?? _me;
                }
                SetPlayers(message.Players);
                SetCards(message.Cards);
                _lastTeam = null;
                ApplyState(message.Phase, message.CurrentTeam, message.ClueWord, message.ClueNumber, message.RedLeft, message.BlueLeft);
                UpdateMe();
                break;

            case "GameStarted":
                ResultBanner.IsVisible = false;
                AddLog("Все 4 игрока в сборе. Партия началась! Первыми ходят КРАСНЫЕ.");
                SafeApplyLayout();
                break;

            case "Clue":
                ClueLabel.Text = $"{message.ClueWord?.ToUpperInvariant()} · {message.ClueNumber}";
                ClueViewPanel.IsVisible = true;
                AddLog($"Капитан {TeamName(message.Team ?? _currentTeam)}: «{message.ClueWord}» · {message.ClueNumber}");
                break;

            case "CardRevealed":
                if (message.Cards is not null)
                {
                    foreach (Card card in message.Cards)
                    {
                        _ = FlipCardAsync(card);
                    }
                }
                break;

            case "Status":
                if (!string.IsNullOrWhiteSpace(message.Reason))
                {
                    _sessionNotice = message.Reason;
                    AddLog(message.Reason);
                }
                ApplyState(message.Phase, message.CurrentTeam, message.ClueWord, message.ClueNumber, message.RedLeft, message.BlueLeft);
                break;

            case "GameOver":
                ShowResult(message);
                break;

            default:
                AddLog($"Неизвестный тип сообщения: {message.Type}");
                break;
        }
    }

    private void SetPlayers(List<Player>? players)
    {
        Players.Clear();

        if (players is not null)
        {
            foreach (Player p in players)
            {
                Players.Add(p);
            }
        }

        PlayersHeaderLabel.Text = $"Игроки ({Players.Count}/4)";

        if (_me is not null)
        {
            _me = Players.FirstOrDefault(p => p.Id == _me.Id) ?? _me;
        }

        if (_phase == "Waiting")
        {
            WaitingLabel.Text = $"Ожидаем игроков... {Players.Count}/4";
        }

        UpdateButtons();
    }

    private void SetCards(List<Card>? cards)
    {
        if (cards is null || cards.Count == 0)
        {
            BoardGrid.IsVisible = false;
            WaitingLabel.IsVisible = true;
            return;
        }

        foreach (Card card in cards)
        {
            if (card.Index < 0 || card.Index >= BoardSize) continue;

            _cards[card.Index].Word = card.Word ?? string.Empty;
            _cards[card.Index].Secret = card.Secret ?? string.Empty;
            _cards[card.Index].Revealed = card.Revealed;
        }

        WaitingLabel.IsVisible = false;
        BoardGrid.IsVisible = true;
    }

    private void ApplyState(string? phase, string? team, string? clueWord, int clueNumber, int redLeft, int blueLeft)
    {
        _phase = phase ?? _phase;
        _currentTeam = team ?? _currentTeam;

        RedLeftLabel.Text = $"Красные: {redLeft}";
        BlueLeftLabel.Text = $"Синие: {blueLeft}";

        bool waiting = _phase == "Waiting";
        bool over = _phase == "Over";

        TurnLabel.Text = waiting
            ? "Ожидание игроков"
            : over
                ? "Партия завершена"
                : $"Ход: {TeamName(_currentTeam).ToUpperInvariant()}";

        PhaseLabel.Text = _phase switch
        {
            "Waiting" => "Подключитесь четвёртым, и партия начнётся автоматически",
            "Clue" => "Капитан активной команды даёт подсказку: одно слово + число",
            "Guess" => "Агент активной команды открывает карты",
            "Over" => "Нажмите «Новая игра», чтобы сыграть ещё раз",
            _ => string.Empty
        };

        if (waiting)
        {
            WaitingLabel.IsVisible = true;
            BoardGrid.IsVisible = false;
            WaitingLabel.Text = $"Ожидаем игроков... {Players.Count}/4";
            ResultBanner.IsVisible = false;
        }

        StatusBorder.Stroke = new SolidColorBrush(Color.FromArgb(_currentTeam == "Red" ? "#C0392B" : "#2471A3"));

        if (!string.IsNullOrWhiteSpace(clueWord) && clueNumber > 0)
        {
            ClueLabel.Text = $"{clueWord!.ToUpperInvariant()} · {clueNumber}";
            ClueViewPanel.IsVisible = true;
        }
        else
        {
            ClueViewPanel.IsVisible = false;
        }

        UpdateButtons();

        if (!waiting && !over && _lastTeam is not null && _lastTeam != _currentTeam)
        {
            _ = PulseTurnAsync();
            AddLog($"Ход перешёл к команде {TeamName(_currentTeam)}");
        }

        _lastTeam = waiting || over ? null : _currentTeam;

        SafeApplyLayout();
    }

    private void UpdateButtons()
    {
        bool myTeam = _me is not null && _me.Team == _currentTeam;
        ClueInputPanel.IsVisible = _phase == "Clue" && myTeam && _me!.Role == "Spymaster";
        GuessHintLabel.Text = _phase == "Guess" && myTeam && _me!.Role == "Operative"
            ? "Нажимайте на карты поля"
            : "Карты открывает агент активной команды";
        PassButton.IsVisible = _phase == "Guess" && myTeam && _me!.Role == "Operative";
    }

    private void UpdateMe()
    {
        if (_me is null) return;

        MeLabel.Text = $"{_me.Name} · {TeamName(_me.Team)} · {RoleName(_me.Role)}";
        MeLabel.TextColor = Color.FromArgb(_me.Team == "Red" ? "#C0392B" : "#2471A3");
        RoleHintLabel.Text = _me.Role == "Spymaster"
            ? "Вы видите цвета всех карт. Давайте подсказки, но не открывайте карты."
            : "Цвета карт скрыты. Открывайте карты по подсказке капитана.";
    }

    private async Task FlipCardAsync(Card card)
    {
        if (card.Index < 0 || card.Index >= BoardSize) return;

        CardViewModel vm = _cards[card.Index];

        try
        {
            Border border = _borders[card.Index];

            await border.ScaleXToAsync(0, 130, Easing.CubicIn);
            vm.Revealed = card.Revealed;
            await border.ScaleXToAsync(1, 190, Easing.SpringOut);
        }
        catch
        {
            vm.Revealed = card.Revealed;
            try { _borders[card.Index].ScaleX = 1; } catch { }
        }

        AddLog($"Открыта карта «{card.Word}» — {CardViewModel.Title(card.Revealed ?? string.Empty)}");
    }

    private async Task PulseTurnAsync()
    {
        try
        {
            Color color = Color.FromArgb(_currentTeam == "Red" ? "#C0392B" : "#2471A3");
            StatusBorder.Stroke = new SolidColorBrush(color);
            StatusBorder.BackgroundColor = color.WithAlpha(0.18f);

            await StatusBorder.ScaleToAsync(1.03, 140, Easing.CubicOut);
            await StatusBorder.ScaleToAsync(1.0, 170, Easing.CubicIn);
            await StatusBorder.FadeToAsync(0.7, 110);
            await StatusBorder.FadeToAsync(1.0, 150);
        }
        catch
        {
        }
        finally
        {
            try
            {
                StatusBorder.BackgroundColor = Colors.White;
                StatusBorder.Scale = 1;
                StatusBorder.Opacity = 1;
            }
            catch { }
        }
    }

    private void ShowResult(GameMessage message)
    {
        _phase = "Over";
        _lastTeam = null;

        string team = TeamName(message.WinnerTeam ?? string.Empty);
        string winners = message.Winners is not null && message.Winners.Count > 0
            ? string.Join(", ", message.Winners)
            : "—";

        ResultTitleLabel.Text = $"Победа: {team.ToUpperInvariant()}";
        ResultDetailsLabel.Text = $"Победители: {winners}. Причина: {message.Reason}";
        ResultBanner.BackgroundColor = Color.FromArgb(message.WinnerTeam == "Red" ? "#C0392B" : "#2471A3");
        ResultBanner.IsVisible = true;
        ResultBanner.Opacity = 1;

        ClueInputPanel.IsVisible = false;
        TurnLabel.Text = "Партия завершена";
        PhaseLabel.Text = "Нажмите «Новая игра», чтобы сыграть ещё раз";

        AddLog($"Игра окончена. Победили {team}: {winners}");

        SafeApplyLayout();

        try
        {
            ResultBanner.Opacity = 0;
            _ = ResultBanner.FadeToAsync(1, 350);
        }
        catch
        {
            ResultBanner.Opacity = 1;
        }
    }

    private void OnDisconnected()
    {
        MainThread.BeginInvokeOnMainThread(() =>
        {
            try
            {
                if (_rejected)
                {
                    _rejected = false;
                    return;
                }

                if (!_connected) return;

                string notice = _sessionNotice ?? "Соединение с сервером потеряно. Подключитесь заново.";
                _sessionNotice = null;

                ResetToLogin();
                ShowLoginError(notice);
            }
            catch
            {
            }
        });
    }

    private void ResetToLogin()
    {
        _connected = false;

        var client = _client;
        _client = null;

        if (client is not null)
        {
            client.MessageReceived -= OnMessageReceived;
            client.Disconnected -= OnDisconnected;
            try { client.Dispose(); } catch { }
        }

        _me = null;
        _phase = "Waiting";
        _currentTeam = "Red";
        _lastTeam = null;

        Players.Clear();
        Log.Clear();

        foreach (CardViewModel vm in _cards)
        {
            vm.Revealed = null;
            vm.Secret = string.Empty;
        }

        BoardGrid.IsVisible = false;
        WaitingLabel.IsVisible = true;
        WaitingLabel.Text = "Ожидаем игроков...";
        ResultBanner.IsVisible = false;
        ClueInputPanel.IsVisible = false;
        ClueViewPanel.IsVisible = false;
        StatusBorder.BackgroundColor = Colors.White;
        PlayersHeaderLabel.Text = "Игроки (0/4)";
        MeLabel.Text = string.Empty;
        RoleHintLabel.Text = string.Empty;
        TurnLabel.Text = "Ожидание игроков";
        PhaseLabel.Text = string.Empty;
        RedLeftLabel.Text = string.Empty;
        BlueLeftLabel.Text = string.Empty;

        GamePanel.IsVisible = false;
        LoginPanel.IsVisible = true;

        SafeApplyLayout();
    }

    private void SafeApplyLayout()
    {
        try { ApplyLayout(); } catch { }
    }

    private void ApplyLayout()
    {
        double w = Width > 0 ? Width : 1200;
        double h = Height > 0 ? Height : 800;

        bool compact = h < 700 || w < 1100;

        double rootPad = compact ? 10 : 18;
        double gap = compact ? 8 : 14;
        double sideWidth = compact ? Math.Clamp(w * 0.28, 150, 230) : 280;
        double chrome = compact ? 112 : 178;
        double banner = ResultBanner.IsVisible ? (compact ? 66 : 84) : 0;

        double availH = h - rootPad * 2 - chrome - banner;
        double availW = w - rootPad * 2 - sideWidth - gap;

        double board = Math.Clamp(Math.Min(availH, availW), 170, 520);

        ContentGrid.ColumnDefinitions = new ColumnDefinitionCollection(
            new ColumnDefinition(GridLength.Star),
            new ColumnDefinition(new GridLength(sideWidth)));
        ContentGrid.ColumnSpacing = gap;
        ContentGrid.RowSpacing = 0;
        ContentGrid.RowDefinitions = new RowDefinitionCollection(new RowDefinition(GridLength.Star));

        Grid.SetColumn(BoardBorder, 0);
        Grid.SetRow(BoardBorder, 0);
        Grid.SetColumnSpan(BoardBorder, 1);
        Grid.SetColumn(SideScroll, 1);
        Grid.SetRow(SideScroll, 0);
        Grid.SetColumnSpan(SideScroll, 1);
        SideScroll.MaximumHeightRequest = double.PositiveInfinity;

        double boardPad = compact ? 6 : 10;
        double cellGap = compact ? 4 : 8;
        double hintRow = compact ? 11 : 15;

        BoardBorder.HeightRequest = board;
        BoardBorder.Padding = new Thickness(boardPad);
        BoardGrid.RowSpacing = cellGap;
        BoardGrid.ColumnSpacing = cellGap;

        double cellHeight = (board - boardPad * 2 - cellGap * 4) / 5.0;
        double wordFont = Math.Clamp(cellHeight * 0.23, 9, 16);
        double hintFont = Math.Clamp(cellHeight * 0.14, 6.5, 9);

        for (int i = 0; i < BoardSize; i++)
        {
            _wordLabels[i].FontSize = wordFont;
            _hintLabels[i].FontSize = hintFont;
            _borders[i].Padding = compact ? new Thickness(3, 2) : new Thickness(4, 3);
            _cardGrids[i].RowDefinitions[1].Height = new GridLength(hintRow);
        }

        if (Content is Grid root)
        {
            root.Padding = new Thickness(rootPad);
        }

        GamePanel.RowSpacing = compact ? 6 : 12;
        RoleHintLabel.IsVisible = !compact;
        MeLabel.FontSize = compact ? 12 : 14;
        StatusBorder.Padding = compact ? new Thickness(10, 6) : new Thickness(14, 10);
        TurnLabel.FontSize = compact ? 14 : 17;
        PhaseLabel.FontSize = compact ? 10 : 12;
        RedLeftLabel.FontSize = compact ? 15 : 22;
        BlueLeftLabel.FontSize = compact ? 15 : 22;
        PlayersList.HeightRequest = compact ? 104 : 150;
        LogList.HeightRequest = compact ? 130 : 210;
        ClueLabel.FontSize = compact ? 19 : 24;
        ResultTitleLabel.FontSize = compact ? 16 : 20;
        ResultDetailsLabel.FontSize = compact ? 11 : 13;
        ResultBanner.Padding = compact ? new Thickness(12, 8) : new Thickness(16);
    }

    private void AddLog(string text)
    {
        try
        {
            Log.Insert(0, $"{DateTime.Now:HH:mm:ss}  {text}");

            while (Log.Count > 60)
            {
                Log.RemoveAt(Log.Count - 1);
            }
        }
        catch
        {
        }
    }

    private void ShowLoginError(string text)
    {
        LoginErrorLabel.Text = text;
        LoginErrorLabel.IsVisible = true;
    }

    private static string TeamName(string team) => team == "Red" ? "Красные" : team == "Blue" ? "Синие" : team;

    private static string RoleName(string role) => role == "Spymaster" ? "Капитан" : "Агент";
}