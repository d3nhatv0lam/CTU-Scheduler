using System;
using System.Threading;
using Avalonia;
using Avalonia.Animation;
using Avalonia.Controls;
using Avalonia.Controls.Metadata;
using Avalonia.Controls.Primitives;
using Avalonia.Controls.Shapes;
using Avalonia.Styling;
using Avalonia.Threading;
using ReactiveUI;

namespace CTUScheduler.Presentation.Shared.Controls;

/// <summary>
/// A reusable <see cref="Button"/> with built-in loading indicator and post-action cooldown countdown.
/// Automatically observes <see cref="IReactiveCommand.IsExecuting"/> when bound to a ReactiveCommand,
/// or uses <see cref="IsLoading"/> for standard <see cref="System.Windows.Input.ICommand"/> implementations.
/// </summary>
[PseudoClasses(PseudoClassLoading, PseudoClassCooldown)]
[TemplatePart(PartCooldownArcName, typeof(Arc))]
public class CooldownButton : Button
{
    private const string PseudoClassLoading = ":loading";
    private const string PseudoClassCooldown = ":cooldown";
    private const string PartCooldownArcName = "PART_CooldownArc";

    public static readonly StyledProperty<bool> IsLoadingProperty =
        AvaloniaProperty.Register<CooldownButton, bool>(nameof(IsLoading));

    public static readonly StyledProperty<TimeSpan> CooldownDurationProperty =
        AvaloniaProperty.Register<CooldownButton, TimeSpan>(
            nameof(CooldownDuration),
            defaultValue: TimeSpan.FromSeconds(5));

    public static readonly DirectProperty<CooldownButton, bool> IsCoolingDownProperty =
        AvaloniaProperty.RegisterDirect<CooldownButton, bool>(
            nameof(IsCoolingDown),
            o => o.IsCoolingDown);

    public static readonly DirectProperty<CooldownButton, int> RemainingSecondsProperty =
        AvaloniaProperty.RegisterDirect<CooldownButton, int>(
            nameof(RemainingSeconds),
            o => o.RemainingSeconds);

    private Arc? _cooldownArc;
    private DispatcherTimer? _cooldownTimer;
    private CancellationTokenSource? _ringAnimationCts;
    private IDisposable? _commandExecutingSubscription;
    private DateTimeOffset _cooldownEndTime;
    private bool _isCommandExecuting;
    private bool _pendingCooldown;
    private bool _isCoolingDown;
    private int _remainingSeconds;

    public bool IsLoading
    {
        get => GetValue(IsLoadingProperty);
        set => SetValue(IsLoadingProperty, value);
    }

    public TimeSpan CooldownDuration
    {
        get => GetValue(CooldownDurationProperty);
        set => SetValue(CooldownDurationProperty, value);
    }

    public bool IsCoolingDown
    {
        get => _isCoolingDown;
        private set => SetAndRaise(IsCoolingDownProperty, ref _isCoolingDown, value);
    }

    public int RemainingSeconds
    {
        get => _remainingSeconds;
        private set => SetAndRaise(RemainingSecondsProperty, ref _remainingSeconds, value);
    }

    private bool EffectiveIsLoading => IsLoading || _isCommandExecuting;

    protected override void OnApplyTemplate(TemplateAppliedEventArgs e)
    {
        base.OnApplyTemplate(e);
        _cooldownArc = e.NameScope.Find<Arc>(PartCooldownArcName);
        UpdatePseudoClasses();
    }

    protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnAttachedToVisualTree(e);
        SubscribeToCommandExecution();
    }

    protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnDetachedFromVisualTree(e);
        StopCooldown();
        DisposeCommandSubscription();
    }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);

        if (change.Property == CommandProperty)
        {
            SubscribeToCommandExecution();
        }
        else if (change.Property == IsLoadingProperty)
        {
            HandleLoadingStateChanged(wasLoading: change.GetOldValue<bool>() || _isCommandExecuting);
        }
    }

    protected override void OnClick()
    {
        if (EffectiveIsLoading || IsCoolingDown)
            return;

        bool hasCooldown = CooldownDuration > TimeSpan.Zero;
        if (hasCooldown)
            _pendingCooldown = true;

        base.OnClick();

        // Synchronous commands never transition EffectiveIsLoading to true, so start cooldown immediately.
        if (_pendingCooldown && !EffectiveIsLoading)
        {
            _pendingCooldown = false;
            StartCooldown();
        }
    }

    private void SubscribeToCommandExecution()
    {
        DisposeCommandSubscription();

        if (Command is IReactiveCommand reactiveCommand)
        {
            _commandExecutingSubscription = reactiveCommand.IsExecuting.Subscribe(isExecuting =>
            {
                bool wasLoading = EffectiveIsLoading;
                _isCommandExecuting = isExecuting;
                HandleLoadingStateChanged(wasLoading);
            });
        }
        else
        {
            bool wasLoading = EffectiveIsLoading;
            _isCommandExecuting = false;
            HandleLoadingStateChanged(wasLoading);
        }
    }

    private void DisposeCommandSubscription()
    {
        _commandExecutingSubscription?.Dispose();
        _commandExecutingSubscription = null;
    }

    private void HandleLoadingStateChanged(bool wasLoading)
    {
        bool isNowLoading = EffectiveIsLoading;
        UpdatePseudoClasses();

        if (wasLoading && !isNowLoading && _pendingCooldown)
        {
            _pendingCooldown = false;
            StartCooldown();
        }
    }

    private void StartCooldown()
    {
        if (CooldownDuration <= TimeSpan.Zero)
            return;

        StopCooldown();

        _cooldownEndTime = DateTimeOffset.UtcNow + CooldownDuration;
        IsCoolingDown = true;
        RemainingSeconds = Math.Max(1, (int)Math.Ceiling(CooldownDuration.TotalSeconds));
        UpdatePseudoClasses();

        StartRingAnimation(CooldownDuration);

        _cooldownTimer = new DispatcherTimer
        {
            Interval = TimeSpan.FromMilliseconds(250)
        };
        _cooldownTimer.Tick += OnCooldownTimerTick;
        _cooldownTimer.Start();
    }

    private void OnCooldownTimerTick(object? sender, EventArgs e)
    {
        var remaining = _cooldownEndTime - DateTimeOffset.UtcNow;
        if (remaining <= TimeSpan.Zero)
        {
            StopCooldown();
            return;
        }

        RemainingSeconds = Math.Max(1, (int)Math.Ceiling(remaining.TotalSeconds));
    }

    private void StartRingAnimation(TimeSpan duration)
    {
        if (_cooldownArc is null)
            return;

        _ringAnimationCts?.Cancel();
        _ringAnimationCts?.Dispose();
        _ringAnimationCts = new CancellationTokenSource();

        _cooldownArc.SweepAngle = 360d;

        var animation = new Animation
        {
            Duration = duration,
            FillMode = FillMode.Forward,
            Children =
            {
                new KeyFrame
                {
                    Cue = new Cue(0d),
                    Setters = { new Setter(Arc.SweepAngleProperty, 360d) }
                },
                new KeyFrame
                {
                    Cue = new Cue(1d),
                    Setters = { new Setter(Arc.SweepAngleProperty, 0d) }
                }
            }
        };

        _ = animation.RunAsync(_cooldownArc, _ringAnimationCts.Token);
    }

    private void StopCooldown()
    {
        if (_cooldownTimer is not null)
        {
            _cooldownTimer.Stop();
            _cooldownTimer.Tick -= OnCooldownTimerTick;
            _cooldownTimer = null;
        }

        if (_ringAnimationCts is not null)
        {
            _ringAnimationCts.Cancel();
            _ringAnimationCts.Dispose();
            _ringAnimationCts = null;
        }

        IsCoolingDown = false;
        RemainingSeconds = 0;
        UpdatePseudoClasses();
    }

    private void UpdatePseudoClasses()
    {
        PseudoClasses.Set(PseudoClassLoading, EffectiveIsLoading);
        PseudoClasses.Set(PseudoClassCooldown, !EffectiveIsLoading && IsCoolingDown);
    }
}
