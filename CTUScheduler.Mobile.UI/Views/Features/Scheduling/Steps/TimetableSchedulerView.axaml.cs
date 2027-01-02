using System;
using System.Linq;
using System.Reactive.Disposables.Fluent;
using System.Reactive.Linq;
using Avalonia.Controls;
using Avalonia.Data.Converters;
using Avalonia.Interactivity;
using Avalonia.Layout;
using CTUScheduler.Presentation.Features.Scheduling.Models;
using CTUScheduler.Presentation.Features.Scheduling.ViewModels.Components;
using CTUScheduler.Presentation.Features.Scheduling.ViewModels.Steps;
using CTUScheduler.Presentation.Shared.Behaviors;
using ReactiveUI;
using ReactiveUI.Avalonia;

namespace CTUScheduler.Mobile.UI.Views.Features.Scheduling.Steps;

public partial class TimetableSchedulerView : ReactiveUserControl<TimetableSchedulerViewModel>
{
    public static readonly FuncMultiValueConverter<object?, bool> IsSamePresetConverter =
        new(values =>
        {
            using var enumerator = values.GetEnumerator();
            if (!enumerator.MoveNext())
                return false;
            object? first = enumerator.Current;
            if (!enumerator.MoveNext())
                return false;
            object? second = enumerator.Current;
            return first is not null && Equals(first, second);
        });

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
                    ? Observable.Return((false, 0, string.Empty))
                    : vm.WhenAnyValue(
                        v => v.HasNoResults,
                        v => v.PaginationTimeTableViewModel.TotalPages,
                        v => v.CoursesSummary))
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
        double topLevelWidth = TopLevel.GetTopLevel(this)?.ClientSize.Width ?? 0d;
        double width = topLevelWidth > 0d
            ? topLevelWidth
            : (LayoutRoot.Bounds.Width > 0d ? LayoutRoot.Bounds.Width : 412d);

        bool isCompact = WindowSizeClassHelper.GetSizeClass(width) == WindowSizeClass.Compact;
        if (_isCompactLayout == isCompact)
            return;

        _isCompactLayout = isCompact;

        if (isCompact)
        {
            TimetablesRepeater.Layout = new StackLayout
            {
                Orientation = Orientation.Vertical,
                Spacing = 10d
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
        bool hasTimetables = !_hasNoResults && _totalPages > 0;
        bool hasCourses = ViewModel?.SchedulingCourseCoordinatorVM.SchedulingCourses.Count > 0;
        bool isReady = !_isGenerating && !hasTimetables && (!_hasNoResults || !hasCourses);

        GeneratingOverlay.IsVisible = _isGenerating && !hasTimetables;
        RegeneratingBar.IsVisible = _isGenerating && hasTimetables;
        ResultsScrollViewer.IsVisible = hasTimetables;
        EmptyResultsPanel.IsVisible = !_isGenerating && _hasNoResults && hasCourses;
        IncludeFullButton.IsVisible = ViewModel?.SchedulingCourseCoordinatorVM.SchedulingCourses
            .Any(x => x.SkippedFullSectionCount > 0) ?? false;
        InitialReadyPanel.IsVisible = isReady;
        ReadyTitle.Text = hasCourses ? "Chưa có lịch nào" : "Chưa có môn nào để xếp";
        ReadyAddCourseButton.IsVisible = !hasCourses;
        ReadyGenerateButton.IsVisible = hasCourses;
    }

    private void OnOpenPresetSheetClick(object? sender, RoutedEventArgs e)
    {
        PresetSheet.Open();
    }

    private void OnSelectPresetClick(object? sender, RoutedEventArgs e)
    {
        if (sender is Control { DataContext: SchedulingPreset preset } && ViewModel is not null)
        {
            ViewModel.SelectedPreset = preset;
        }

        PresetSheet.Close();
    }

    private void OnOpenAvoidanceSheetClick(object? sender, RoutedEventArgs e)
    {
        AvoidanceSheet.Open();
    }

    private void OnOpenCoursesSheetClick(object? sender, RoutedEventArgs e)
    {
        CoursesSheet.Open();
    }

    private void OnOpenCourseClick(object? sender, RoutedEventArgs e)
    {
        if (sender is Control { DataContext: SchedulingCourseViewModel course })
            OpenSections(course);
    }

    private void OnEditNoResultsCourseClick(object? sender, RoutedEventArgs e)
    {
        if (ViewModel?.NoResultsCourse is { } course)
            OpenSections(course);
    }

    private void OpenSections(SchedulingCourseViewModel course)
    {
        SectionsSheet.Title = $"{course.Item.Code} - {course.Item.Name_VN}";
        SectionsSheet.SheetDataContext = course;
        SectionsSheet.Open();
    }

    private void OnReplacementSelectionChanged(object? sender, SelectionChangedEventArgs e)
    {
        if (sender is Control { DataContext: SchedulingCourseViewModel course } &&
            e.AddedItems is [SchedulingCourseViewModel replacement])
        {
            course.SelectedReplacement = replacement;
        }
    }

    private void OnRemoveCourseClick(object? sender, RoutedEventArgs e)
    {
        if (sender is not Control { DataContext: SchedulingCourseViewModel course })
            return;

        SectionsSheet.Close();
        ViewModel?.RemoveCourseCommand.Execute(course).Subscribe();
    }

    private void OnFinishEditingClick(object? sender, RoutedEventArgs e)
    {
        SectionsSheet.Close();
        CoursesSheet.Close();
    }

    private void OnAddCourseClick(object? sender, RoutedEventArgs e)
    {
        ViewModel?.AddCourseCommand.Execute().Subscribe();
        CoursesSheet.Close();
    }

    // Đang sửa thì chưa xếp lại, đóng hết bảng mới xếp một lần
    private void OnEditingSheetChanged(object? sender, EventArgs e)
    {
        if (ViewModel is not null)
            ViewModel.IsEditingCourses = CoursesSheet.IsOpen || SectionsSheet.IsOpen;
    }

    private void OnAvoidanceApplyRequested(object? sender, EventArgs e)
    {
        AvoidanceSheet.Close();
    }
}
