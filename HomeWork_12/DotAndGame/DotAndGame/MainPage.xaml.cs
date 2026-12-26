using System.Collections.ObjectModel;
using DotAndGame.Graphics;
using DotAndGame.Services;
using DotAndGame.Shared;

namespace DotAndGame;

public partial class MainPage : ContentPage
{
    private readonly TcpGameClient _client = new();
    private readonly GameFieldDrawable _gameField = new();
    private bool _inGame;

    public ObservableCollection<PlayerViewItem> Players { get; } = new();

    public MainPage()
    {
        InitializeComponent();
        PlayersCollectionView.ItemsSource = Players;
        GameGraphicsView.Drawable = _gameField;
        _client.MessageReceived += OnMessageReceived;
        _client.Disconnected += OnDisconnected;
    }

    private async void ConnectButton_Clicked(object sender, EventArgs e)
    {
        string userName = UserNameEntry.Text?.Trim() ?? string.Empty;

        if (string.IsNullOrWhiteSpace(userName))
        {
            await DisplayAlertAsync("Ошибка", "Введите имя пользователя", "ОК");
            return;
        }

        try
        {
            await _client.ConnectAsync("127.0.0.1", 8888, userName);
            _inGame = true;
            UserNameLabel.Text = $"Игрок: {userName}";
            LoginLayout.IsVisible = false;
            GameLayout.IsVisible = true;
        }
        catch (Exception ex)
        {
            await DisplayAlertAsync("Ошибка подключения", ex.Message, "ОК");
        }
    }

    private async void GameGraphicsView_StartInteraction(object sender, TouchEventArgs e)
    {
        if (!_inGame || e.Touches.Length == 0)
        {
            return;
        }

        if (GameGraphicsView.Width <= 0 || GameGraphicsView.Height <= 0)
        {
            return;
        }

        PointF touch = e.Touches[0];
        float x = (float)(touch.X / GameGraphicsView.Width);
        float y = (float)(touch.Y / GameGraphicsView.Height);

        if (x < 0 || x > 1 || y < 0 || y > 1)
        {
            return;
        }

        try
        {
            await _client.SendPointAsync(x, y);
        }
        catch (Exception ex)
        {
            await DisplayAlertAsync("Ошибка отправки", ex.Message, "ОК");
        }
    }

    private void OnMessageReceived(GameMessage message)
    {
        MainThread.BeginInvokeOnMainThread(async () =>
        {
            switch (message.Type)
            {
                case "GameState":
                    ReplacePlayers(message.Players);
                    _gameField.Points.Clear();
                    foreach (GamePoint point in message.Points ?? [])
                    {
                        _gameField.Points.Add(point);
                    }
                    GameGraphicsView.Invalidate();
                    break;

                case "Players":
                    ReplacePlayers(message.Players);
                    break;

                case "PointAdded":
                    _gameField.Points.Add(new GamePoint
                    {
                        X = message.X,
                        Y = message.Y,
                        PlayerId = message.PlayerId ?? string.Empty,
                        Color = message.Color ?? string.Empty
                    });
                    GameGraphicsView.Invalidate();
                    break;

                case "JoinRejected":
                    _inGame = false;
                    _client.Dispose();
                    GameLayout.IsVisible = false;
                    LoginLayout.IsVisible = true;
                    await DisplayAlertAsync("Отказ сервера", message.Reason ?? "Сервер отклонил подключение.", "ОК");
                    break;
            }
        });
    }

    private void OnDisconnected()
    {
        MainThread.BeginInvokeOnMainThread(async () =>
        {
            if (!_inGame)
            {
                return;
            }

            _inGame = false;
            _client.Dispose();
            GameLayout.IsVisible = false;
            LoginLayout.IsVisible = true;
            await DisplayAlertAsync("Соединение", "Соединение с сервером прервано.", "ОК");
        });
    }

    private void ReplacePlayers(List<Player>? players)
    {
        Players.Clear();

        foreach (Player player in players ?? [])
        {
            Players.Add(new PlayerViewItem
            {
                Name = player.Name,
                Color = string.IsNullOrEmpty(player.Color) ? Colors.Gray : Color.FromArgb(player.Color)
            });
        }
    }
}

public sealed class PlayerViewItem
{
    public string Name { get; init; } = string.Empty;
    public Color Color { get; init; } = Colors.Gray;
}