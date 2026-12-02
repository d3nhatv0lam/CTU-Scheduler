using System;
using System.Reactive.Disposables.Fluent;
using System.Reactive.Linq;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Layout;
using CTUScheduler.Presentation.Features.Scheduling.ViewModels.Steps;
using CTUScheduler.Presentation.Shared.Behaviors;
using ReactiveUI;
using ReactiveUI.Avalonia;

namespace CTUScheduler.Mobile.UI.Views.Features.Scheduling.Steps;

public partial class TimetableSchedulerView : ReactiveUserControl<TimetableSchedulerViewModel>
{
    private bool? _isCompactLayout;
    private bool _isGenerating;
    private bool _hasNoResults;
    private int _totalPages;

    public TimetableSchedulerView()
    {
        InitializeComponent();

        LayoutRoot.SizeChanged += OnLayoutRootSizeChanged;
        AvoidanceFilterControl.ApplyRequested += OnAvoidanceApplyRequested;

        this.WhenActivated(disposables =>
        {
            UpdateRepeaterLayout();

            this.WhenAnyValue(x => x.ViewModel)
                .Select(vm => vm is null ? Observable.Return(false) : vm.GenerateTimeTableCommand.IsExecuting)
                .Switch()
                .ObserveOn(RxSchedulers.MainThreadScheduler)
                .Subscribe(isGenerating =>
                {
                    _isGenerating = isGenerating;
                    UpdateContentVisibility();
                })
                .DisposeWith(disposables);

            this.WhenAnyValue(x => x.ViewModel)
                .Select(vm => vm is null
                    ? Observable.Return((false, 0))
                    : vm.WhenAnyValue(
                        v => v.HasNoResults,
                        v => v.PaginationTimeTableViewModel.TotalPages))
                .Switch()
                .ObserveOn(RxSchedulers.MainThreadScheduler)
                .Subscribe(state =>
                {
                    _hasNoResults = state.Item1;
                    _totalPages = state.Item2;
                    UpdateContentVisibility();
                })
                .DisposeWith(disposables);
        });
    }

    private void OnLayoutRootSizeChanged(object? sender, SizeChangedEventArgs e)
    {
        UpdateRepeaterLayout();
    }

    private void UpdateRepeaterLayout()
    {
        double width = LayoutRoot.Bounds.Width;
        if (width <= 0d)
        {
            width = TopLevel.GetTopLevel(this)?.ClientSize.Width ?? 412d;
        }

        bool isCompact = WindowSizeClassHelper.GetSizeClass(width) == WindowSizeClass.Compact;
        if (_isCompactLayout == isCompact)
            return;

        _isCompactLayout = isCompact;

        if (isCompact)
        {
            TimetablesRepeater.Layout = new StackLayout
            {
                Orientation = Orientation.Vertical,
                Spacing = 12d
            };
        }
        else
        {
            TimetablesRepeater.Layout = new UniformGridLayout
            {
                Orientation = Orientation.Horizontal,
                MaximumRowsOrColumns = 2,
                ItemsStretch = UniformGridLayoutItemsStretch.Fill,
                MinRowSpacing = 12d,
                MinColumnSpacing = 12d
            };
        }
    }

    private void UpdateContentVisibility()
    {
        GeneratingOverlay.IsVisible = _isGenerating;
        EmptyResultsPanel.IsVisible = !_isGenerating && _hasNoResults;
        ResultsScrollViewer.IsVisible = !_isGenerating && !_hasNoResults && _totalPages > 0;
        InitialReadyPanel.IsVisible = !_isGenerating && !_hasNoResults && _totalPages == 0;
    }

    private void OnOpenAvoidanceSheetClick(object? sender, RoutedEventArgs e)
    {
        AvoidanceSheet.Open();
    }

    private void OnOpenCoursesConfigSheetClick(object? sender, RoutedEventArgs e)
    {
        CoursesConfigSheet.Open();
    }

    private void OnAvoidanceApplyRequested(object? sender, EventArgs e)
    {
        AvoidanceSheet.Close();
    }
}
