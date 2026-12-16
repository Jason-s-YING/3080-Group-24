using System.Diagnostics;
using System.Windows;
using System.Windows.Input;
using System.Windows.Media;
using Osmos.Core.Commands;
using Osmos.Core.Engine;
using Osmos.Core.Events;
using Osmos.Core.Math;
using Osmos.Wpf.Rendering;

namespace Osmos.Wpf;

/// <summary>
/// lecA_pattern View + Controller: CompositionTarget loop (~60 FPS), Command enqueue, Observer HUD.
/// </summary>
public partial class MainWindow : Window
{
    private readonly GameEngine _engine;
    private readonly OrbVisualPool _visualPool;
    private readonly Stopwatch _clock = new();
    private GameSnapshot? _latestSnapshot;
    private string _latestState = "Menu";
    private bool _renderingHooked;

    public MainWindow()
    {
        InitializeComponent();

        _engine = new GameEngine();
        _visualPool = new OrbVisualPool(GameCanvas, OrbBrushFlyweight.Instance);

        _engine.EventBus.Subscribe<HudUpdatedEvent>(OnHudUpdated);
        _engine.EventBus.Subscribe<GameSnapshot>(OnSnapshot);

        Loaded += (_, _) =>
        {
            SyncViewport();
            _engine.PublishSnapshot();
            StartRenderLoop();
        };

        Closed += (_, _) => StopRenderLoop();
    }

    private void StartRenderLoop()
    {
        if (_renderingHooked)
        {
            return;
        }

        _clock.Restart();
        CompositionTarget.Rendering += OnRendering;
        _renderingHooked = true;
    }

    private void StopRenderLoop()
    {
        if (!_renderingHooked)
        {
            return;
        }

        CompositionTarget.Rendering -= OnRendering;
        _renderingHooked = false;
    }

    private void OnRendering(object? sender, EventArgs e)
    {
        double rawDt = _clock.Elapsed.TotalSeconds;
        _clock.Restart();

        // PHYSICS_AND_GAMEPLAY_SPEC §4.2: clamp frame Δt to 0.05s (engine also clamps).
        double dt = System.Math.Min(rawDt, 0.05);
        _engine.Update(dt);

        if (_latestSnapshot is not null)
        {
            _visualPool.Render(_latestSnapshot, _engine.Camera);
        }

        UpdateOverlays(_latestState);
    }

    private void OnHudUpdated(HudUpdatedEvent hud)
    {
        _latestState = hud.StateName;
        HudSizeText.Text = $"Size: {hud.PlayerRadius:F1} wu";
        HudWinText.Text = $"Win at: {hud.VictoryRadius:F1} wu";
        HudProgressText.Text = $"Progress: {hud.Progress * 100.0:F0}%";
        HudZoomText.Text = $"Zoom: {hud.Zoom:F2}";
    }

    private void OnSnapshot(GameSnapshot snapshot) => _latestSnapshot = snapshot;

    private void SyncViewport()
    {
        double w = GameCanvas.ActualWidth > 1 ? GameCanvas.ActualWidth : ActualWidth;
        double h = GameCanvas.ActualHeight > 1 ? GameCanvas.ActualHeight : ActualHeight;
        _engine.SetViewport(w, h);
    }

    private void GameCanvas_SizeChanged(object sender, SizeChangedEventArgs e) => SyncViewport();

    private void GameCanvas_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        if (_latestState != "Playing")
        {
            return;
        }

        Point p = e.GetPosition(GameCanvas);
        Vector2D world = _engine.Camera.ScreenToWorld(new Vector2D(p.X, p.Y));
        _engine.EnqueueCommand(new EjectPropulsionCommand(world));
    }

    private void GameCanvas_MouseWheel(object sender, MouseWheelEventArgs e) =>
        ApplyWheel(e);

    private void Window_MouseWheel(object sender, MouseWheelEventArgs e) =>
        ApplyWheel(e);

    private void ApplyWheel(MouseWheelEventArgs e)
    {
        if (e.Handled)
        {
            return;
        }

        int notches = e.Delta > 0 ? 1 : -1;
        _engine.EnqueueCommand(new AdjustZoomCommand(notches));
        e.Handled = true;
    }

    private void Window_KeyDown(object sender, KeyEventArgs e)
    {
        switch (e.Key)
        {
            case Key.Space:
            case Key.Escape:
                if (_latestState is "Playing" or "Paused")
                {
                    _engine.EnqueueCommand(new TogglePauseCommand());
                    e.Handled = true;
                }
                break;

            case Key.R:
                _engine.EnqueueCommand(new RestartGameCommand());
                e.Handled = true;
                break;

            case Key.Enter:
                if (_latestState is "Menu" or "Victory" or "Defeat")
                {
                    _engine.EnqueueCommand(new StartGameCommand());
                    e.Handled = true;
                }
                break;
        }
    }

    private void StartButton_Click(object sender, RoutedEventArgs e) =>
        _engine.EnqueueCommand(new StartGameCommand());

    private void RestartButton_Click(object sender, RoutedEventArgs e) =>
        _engine.EnqueueCommand(new RestartGameCommand());

    private void UpdateOverlays(string state)
    {
        MenuOverlay.Visibility = state == "Menu" ? Visibility.Visible : Visibility.Collapsed;
        PauseOverlay.Visibility = state == "Paused" ? Visibility.Visible : Visibility.Collapsed;
        VictoryOverlay.Visibility = state == "Victory" ? Visibility.Visible : Visibility.Collapsed;
        DefeatOverlay.Visibility = state == "Defeat" ? Visibility.Visible : Visibility.Collapsed;
    }
}
