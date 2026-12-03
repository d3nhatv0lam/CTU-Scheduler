using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.Linq;
using System.Reactive.Disposables;
using System.Reactive.Disposables.Fluent;
using System.Reactive.Linq;
using CTUScheduler.Presentation.Features.TimetableRefactor.Models;
using CTUScheduler.Presentation.Features.TimetableRefactor.ViewModels;
using ReactiveUI;

namespace CTUScheduler.Mobile.UI.ViewModels;

public sealed class DayAgendaOption : ReactiveObject
{
    private bool _hasClasses;

    public int AttendingDay { get; }
    public string ShortLabel { get; }
    public string FullLabel { get; }

    public bool HasClasses
    {
        get => _hasClasses;
        internal set => this.RaiseAndSetIfChanged(ref _hasClasses, value);
    }

    public DayAgendaOption(int attendingDay, string shortLabel, string fullLabel)
    {
        AttendingDay = attendingDay;
        ShortLabel = shortLabel;
        FullLabel = fullLabel;
    }
}

public sealed class MobileDayAgendaViewModel : ReactiveObject, IDisposable
{
    private const int SundayAttendingDay = 8;
    private const int LegacySundayAttendingDay = 1;

    private readonly IReadOnlyList<DayAgendaOption> _dayOptions;
    private readonly CompositeDisposable _disposables = new();
    private readonly TimetableViewModel _timetableViewModel;
    private readonly ObservableCollection<ScheduleCellUi> _dayCells = new();
    private DayAgendaOption _selectedDay;
    private bool _hasDayCells;
    private int _dayCellsCount;
    private bool _hasUnscheduledCourses;
    private bool _isDisposed;

    public IReadOnlyList<DayAgendaOption> DayOptions => _dayOptions;

    public DayAgendaOption SelectedDay
    {
        get => _selectedDay;
        set
        {
            if (value is null)
                return;

            this.RaiseAndSetIfChanged(ref _selectedDay, value);
        }
    }

    public ReadOnlyObservableCollection<ScheduleCellUi> DayCells { get; }

    public bool HasDayCells
    {
        get => _hasDayCells;
        private set => this.RaiseAndSetIfChanged(ref _hasDayCells, value);
    }

    public int DayCellsCount
    {
        get => _dayCellsCount;
        private set => this.RaiseAndSetIfChanged(ref _dayCellsCount, value);
    }

    public ReadOnlyObservableCollection<ScheduleGroupCellShared> UnscheduledCourses =>
        _timetableViewModel.UnscheduledCourses;

    public bool HasUnscheduledCourses
    {
        get => _hasUnscheduledCourses;
        private set => this.RaiseAndSetIfChanged(ref _hasUnscheduledCourses, value);
    }

    public MobileDayAgendaViewModel(TimetableViewModel timetableViewModel)
    {
        _timetableViewModel = timetableViewModel ?? throw new ArgumentNullException(nameof(timetableViewModel));
        _dayOptions =
        [
            new(2, "T2", "Thứ 2"),
            new(3, "T3", "Thứ 3"),
            new(4, "T4", "Thứ 4"),
            new(5, "T5", "Thứ 5"),
            new(6, "T6", "Thứ 6"),
            new(7, "T7", "Thứ 7"),
            new(SundayAttendingDay, "CN", "Chủ nhật")
        ];

        DayCells = new ReadOnlyObservableCollection<ScheduleCellUi>(_dayCells);

        int todayAttendingDay = MapDayOfWeekToAttendingDay(DateTime.Now.DayOfWeek);
        _selectedDay = _dayOptions.FirstOrDefault(d => d.AttendingDay == todayAttendingDay) ?? _dayOptions[0];

        var scheduleCellsChanged = Observable.FromEventPattern<NotifyCollectionChangedEventHandler, NotifyCollectionChangedEventArgs>(
            handler => ((INotifyCollectionChanged)_timetableViewModel.ScheduleCells).CollectionChanged += handler,
            handler => ((INotifyCollectionChanged)_timetableViewModel.ScheduleCells).CollectionChanged -= handler);

        var unscheduledChanged = Observable.FromEventPattern<NotifyCollectionChangedEventHandler, NotifyCollectionChangedEventArgs>(
            handler => ((INotifyCollectionChanged)_timetableViewModel.UnscheduledCourses).CollectionChanged += handler,
            handler => ((INotifyCollectionChanged)_timetableViewModel.UnscheduledCourses).CollectionChanged -= handler);

        this.WhenAnyValue(x => x.SelectedDay)
            .Skip(1)
            .Subscribe(_ => RefreshDayCells())
            .DisposeWith(_disposables);

        scheduleCellsChanged
            .Subscribe(_ =>
            {
                RefreshDayIndicators();
                RefreshDayCells();
            })
            .DisposeWith(_disposables);

        unscheduledChanged
            .Subscribe(_ => RefreshUnscheduledState())
            .DisposeWith(_disposables);

        RefreshDayIndicators();
        RefreshDayCells();
        RefreshUnscheduledState();
    }

    public void Dispose()
    {
        if (_isDisposed)
            return;

        _isDisposed = true;
        _disposables.Dispose();
    }

    private void RefreshDayIndicators()
    {
        foreach (DayAgendaOption option in _dayOptions)
        {
            option.HasClasses = _timetableViewModel.ScheduleCells.Any(cell =>
                MatchesDay(cell.AttendingDay, option.AttendingDay));
        }
    }

    private void RefreshDayCells()
    {
        int targetDay = _selectedDay.AttendingDay;
        List<ScheduleCellUi> filtered = _timetableViewModel.ScheduleCells
            .Where(cell => MatchesDay(cell.AttendingDay, targetDay))
            .OrderBy(cell => cell.StartPeriod)
            .ThenBy(cell => cell.NumberOfPeriods)
            .ThenBy(cell => cell.Shared.CourseCode, StringComparer.OrdinalIgnoreCase)
            .ToList();

        _dayCells.Clear();
        foreach (ScheduleCellUi cell in filtered)
        {
            _dayCells.Add(cell);
        }

        DayCellsCount = _dayCells.Count;
        HasDayCells = _dayCells.Count > 0;
    }

    private void RefreshUnscheduledState()
    {
        HasUnscheduledCourses = _timetableViewModel.UnscheduledCourses.Count > 0;
    }

    private static bool MatchesDay(int cellAttendingDay, int selectedAttendingDay)
    {
        if (selectedAttendingDay == SundayAttendingDay)
        {
            return cellAttendingDay is SundayAttendingDay or LegacySundayAttendingDay;
        }

        return cellAttendingDay == selectedAttendingDay;
    }

    private static int MapDayOfWeekToAttendingDay(DayOfWeek dayOfWeek) => dayOfWeek switch
    {
        DayOfWeek.Monday => 2,
        DayOfWeek.Tuesday => 3,
        DayOfWeek.Wednesday => 4,
        DayOfWeek.Thursday => 5,
        DayOfWeek.Friday => 6,
        DayOfWeek.Saturday => 7,
        DayOfWeek.Sunday => SundayAttendingDay,
        _ => 2
    };
}
