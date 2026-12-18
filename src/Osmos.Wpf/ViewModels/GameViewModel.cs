using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Windows.Input;
using Osmos.Core.Commands;
using Osmos.Core.Engine;
using Osmos.Core.Events;
using Osmos.Core.Stage;

namespace Osmos.Wpf.ViewModels;

/// <summary>
/// lec5 MVVM ViewModel: mirrors <see cref="HudUpdatedEvent"/> / game state for HUD bindings
/// and exposes <see cref="ICommand"/>s that enqueue existing Core game commands (no MVP Presenter).
/// </summary>
public sealed class GameViewModel : INotifyPropertyChanged
{
    /// <summary>
    /// Global hold-to-eject anti-spam interval (seconds). Hold only changes how often
    /// <see cref="EjectPropulsionCommand"/> is applied; α / momentum math stay in Core.
    /// </summary>
    public const double EjectCooldownSeconds = 0.12;

    private readonly GameEngine _engine;
    private string _stateName = "Menu";
    private string _hudSizeText = string.Empty;
    private string _hudProgressText = string.Empty;
    private string _hudZoomText = string.Empty;
    private double _zoomHintSeconds;
    private double _lastZoom = -1.0;

    public GameViewModel(GameEngine engine)
    {
        _engine = engine ?? throw new ArgumentNullException(nameof(engine));

        // Enter key → course-required F1O stage; Random/Big remains directly selectable.
        StartCommand = new RelayCommand(
            () => _engine.EnqueueCommand(new StartGameCommand(StageMode.F1O)),
            CanStart);

        StartF1OCommand = new RelayCommand(
            () => _engine.EnqueueCommand(new StartGameCommand(StageMode.F1O)),
            CanStart);

        StartRandomCommand = new RelayCommand(
            () => _engine.EnqueueCommand(new StartGameCommand(StageMode.Random)),
            CanStart);

        RestartCommand = new RelayCommand(
            () => _engine.EnqueueCommand(new RestartGameCommand()));

        ResumeCommand = new RelayCommand(
            () => _engine.EnqueueCommand(new TogglePauseCommand()),
            () => StateName == "Paused");

        ReturnToMenuCommand = new RelayCommand(
            () => _engine.EnqueueCommand(new ReturnToMenuCommand()),
            () => StateName != "Menu");

        _engine.EventBus.Subscribe<HudUpdatedEvent>(OnHudUpdated);
    }

    public event PropertyChangedEventHandler? PropertyChanged;

    public GameEngine Engine => _engine;

    public ICommand StartCommand { get; }

    public ICommand StartF1OCommand { get; }

    public ICommand StartRandomCommand { get; }

    public ICommand RestartCommand { get; }

    public ICommand ResumeCommand { get; }

    public ICommand ReturnToMenuCommand { get; }

    private bool CanStart() => StateName is "Menu" or "Victory" or "Defeat";

    public string StateName
    {
        get => _stateName;
        private set
        {
            if (SetField(ref _stateName, value))
            {
                ((RelayCommand)StartCommand).RaiseCanExecuteChanged();
                ((RelayCommand)StartF1OCommand).RaiseCanExecuteChanged();
                ((RelayCommand)StartRandomCommand).RaiseCanExecuteChanged();
                ((RelayCommand)ResumeCommand).RaiseCanExecuteChanged();
                ((RelayCommand)ReturnToMenuCommand).RaiseCanExecuteChanged();
            }
        }
    }

    public string HudSizeText
    {
        get => _hudSizeText;
        private set => SetField(ref _hudSizeText, value);
    }

    public string HudProgressText
    {
        get => _hudProgressText;
        private set => SetField(ref _hudProgressText, value);
    }

    public string HudZoomText
    {
        get => _hudZoomText;
        private set => SetField(ref _hudZoomText, value);
    }

    public double HudZoomOpacity =>
        _zoomHintSeconds <= 0.0
            ? 0.0
            : System.Math.Clamp(_zoomHintSeconds / 1.4, 0.0, 0.75);

    public void TickZoomHint(double dt)
    {
        if (_zoomHintSeconds <= 0.0)
        {
            return;
        }

        _zoomHintSeconds -= dt;
        OnPropertyChanged(nameof(HudZoomOpacity));
    }

    private void OnHudUpdated(HudUpdatedEvent hud)
    {
        StateName = hud.StateName;

        bool showHud = hud.StateName is "Playing" or "Paused";
        if (showHud)
        {
            HudSizeText = $"{hud.PlayerRadius:F0} / {hud.VictoryRadius:F0}";
            HudProgressText = $"{hud.Progress * 100.0:F0}%";
        }
        else
        {
            HudSizeText = string.Empty;
            HudProgressText = string.Empty;
        }

        if (_lastZoom < 0.0)
        {
            _lastZoom = hud.Zoom;
        }
        else if (System.Math.Abs(hud.Zoom - _lastZoom) > 1e-6)
        {
            _lastZoom = hud.Zoom;
            _zoomHintSeconds = 1.4;
            HudZoomText = $"zoom {hud.Zoom:F2}";
            OnPropertyChanged(nameof(HudZoomOpacity));
        }
    }

    private bool SetField<T>(ref T field, T value, [CallerMemberName] string? name = null)
    {
        if (EqualityComparer<T>.Default.Equals(field, value))
        {
            return false;
        }

        field = value;
        OnPropertyChanged(name);
        return true;
    }

    private void OnPropertyChanged([CallerMemberName] string? name = null) =>
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
}
