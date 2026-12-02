using System;
using System.Windows.Input;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Metadata;
using Avalonia.Controls.Primitives;

namespace CTUScheduler.Mobile.UI.Controls;

[PseudoClasses(":large-title", ":has-subtitle", ":show-back", ":android", ":ios")]
public class AdaptiveTopBar : TemplatedControl
{
    public static readonly StyledProperty<string?> TitleProperty =
        AvaloniaProperty.Register<AdaptiveTopBar, string?>(nameof(Title));

    public static readonly StyledProperty<string?> SubtitleProperty =
        AvaloniaProperty.Register<AdaptiveTopBar, string?>(nameof(Subtitle));

    public static readonly StyledProperty<bool> ShowBackButtonProperty =
        AvaloniaProperty.Register<AdaptiveTopBar, bool>(nameof(ShowBackButton));

    public static readonly StyledProperty<ICommand?> BackCommandProperty =
        AvaloniaProperty.Register<AdaptiveTopBar, ICommand?>(nameof(BackCommand));

    public static readonly StyledProperty<object?> BackCommandParameterProperty =
        AvaloniaProperty.Register<AdaptiveTopBar, object?>(nameof(BackCommandParameter));

    public static readonly StyledProperty<object?> LeadingContentProperty =
        AvaloniaProperty.Register<AdaptiveTopBar, object?>(nameof(LeadingContent));

    public static readonly StyledProperty<object?> TrailingContentProperty =
        AvaloniaProperty.Register<AdaptiveTopBar, object?>(nameof(TrailingContent));

    public static readonly StyledProperty<bool> IsLargeTitleProperty =
        AvaloniaProperty.Register<AdaptiveTopBar, bool>(nameof(IsLargeTitle));

    public static readonly StyledProperty<string> BackAutomationNameProperty =
        AvaloniaProperty.Register<AdaptiveTopBar, string>(nameof(BackAutomationName), "Quay lại");

    public string? Title
    {
        get => GetValue(TitleProperty);
        set => SetValue(TitleProperty, value);
    }

    public string? Subtitle
    {
        get => GetValue(SubtitleProperty);
        set => SetValue(SubtitleProperty, value);
    }

    public bool ShowBackButton
    {
        get => GetValue(ShowBackButtonProperty);
        set => SetValue(ShowBackButtonProperty, value);
    }

    public ICommand? BackCommand
    {
        get => GetValue(BackCommandProperty);
        set => SetValue(BackCommandProperty, value);
    }

    public object? BackCommandParameter
    {
        get => GetValue(BackCommandParameterProperty);
        set => SetValue(BackCommandParameterProperty, value);
    }

    public object? LeadingContent
    {
        get => GetValue(LeadingContentProperty);
        set => SetValue(LeadingContentProperty, value);
    }

    public object? TrailingContent
    {
        get => GetValue(TrailingContentProperty);
        set => SetValue(TrailingContentProperty, value);
    }

    public bool IsLargeTitle
    {
        get => GetValue(IsLargeTitleProperty);
        set => SetValue(IsLargeTitleProperty, value);
    }

    public string BackAutomationName
    {
        get => GetValue(BackAutomationNameProperty);
        set => SetValue(BackAutomationNameProperty, value);
    }

    public AdaptiveTopBar()
    {
        PseudoClasses.Set(":android", OperatingSystem.IsAndroid());
        PseudoClasses.Set(":ios", OperatingSystem.IsIOS());
        UpdatePseudoClasses();
    }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);

        if (change.Property == IsLargeTitleProperty ||
            change.Property == SubtitleProperty ||
            change.Property == ShowBackButtonProperty)
        {
            UpdatePseudoClasses();
        }
    }

    private void UpdatePseudoClasses()
    {
        PseudoClasses.Set(":large-title", IsLargeTitle);
        PseudoClasses.Set(":has-subtitle", !string.IsNullOrWhiteSpace(Subtitle));
        PseudoClasses.Set(":show-back", ShowBackButton);
    }
}
