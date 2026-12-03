using System;
using System.Reactive.Disposables;
using System.Reactive.Disposables.Fluent;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using CTUScheduler.Mobile.UI.Controls;
using CTUScheduler.Mobile.UI.ViewModels;
using CTUScheduler.Presentation.Features.TimetableRefactor.Models;
using CTUScheduler.Presentation.Features.TimetableRefactor.ViewModels;
using ReactiveUI;
using ReactiveUI.Avalonia;

namespace CTUScheduler.Mobile.UI.Views.Features.TimetableRefactor;

public partial class TimetableView : ReactiveUserControl<TimetableViewModel>
{
    private const string DayAgendaModeClass = "day-agenda-mode";
    private const string NarrowClass = "narrow";
    private const string PreviewClass = "preview";
    private const string ExportRenderClass = "export-render";
    private const double NarrowThresholdWidth = 420d;

    public TimetableView()
    {
        InitializeComponent();

        ViewModeSegmentedBar.ItemsSource = new[] { "Lưới tuần", "Theo ngày" };
        ViewModeSegmentedBar.SelectedIndex = 0;
        SizeChanged += (_, e) => UpdateNarrowClass(e.NewSize.Width);

        this.WhenActivated(disposables =>
        {
            UpdateNarrowClass(Bounds.Width);
            var agendaSubscription = new SerialDisposable().DisposeWith(disposables);

            Disposable.Create(() => DayAgendaRoot.DataContext = null)
                .DisposeWith(disposables);

            ViewModeSegmentedBar.GetObservable(SegmentedBar.SelectedIndexProperty)
                .Subscribe(index => Classes.Set(DayAgendaModeClass, index == 1))
                .DisposeWith(disposables);

            this.WhenAnyValue(x => x.ViewModel)
                .Subscribe(vm =>
                {
                    if (vm is null || Classes.Contains(PreviewClass) || Classes.Contains(ExportRenderClass))
                    {
                        agendaSubscription.Disposable = null;
                        DayAgendaRoot.DataContext = null;
                        return;
                    }

                    var agenda = new MobileDayAgendaViewModel(vm);
                    agendaSubscription.Disposable = agenda;
                    DayAgendaRoot.DataContext = agenda;
                })
                .DisposeWith(disposables);
        });
    }

    private void UpdateNarrowClass(double width)
    {
        double resolvedWidth = width > 0d
            ? width
            : (TopLevel.GetTopLevel(this)?.ClientSize.Width ?? 412d);
        Classes.Set(NarrowClass, resolvedWidth < NarrowThresholdWidth);
    }

    private void OnWeeklyCellTapped(object? sender, TappedEventArgs e)
    {
        if (Classes.Contains(PreviewClass) || Classes.Contains(ExportRenderClass))
            return;

        if ((sender as StyledElement)?.DataContext is not ScheduleCellUi cell)
            return;

        string dayLabel = cell.AttendingDay switch
        {
            2 => "Thứ 2",
            3 => "Thứ 3",
            4 => "Thứ 4",
            5 => "Thứ 5",
            6 => "Thứ 6",
            7 => "Thứ 7",
            8 or 1 => "Chủ nhật",
            _ => $"Thứ {cell.AttendingDay}"
        };

        string periodRange = TimetableDisplayConverters.FormatPeriodRange.Convert(cell, typeof(string), null, System.Globalization.CultureInfo.CurrentUICulture) as string ?? string.Empty;
        string timeRange = TimetableDisplayConverters.FormatTimeRange.Convert(cell, typeof(string), null, System.Globalization.CultureInfo.CurrentUICulture) as string ?? string.Empty;

        DetailCourseCodeText.Text = cell.Shared.CourseCode;
        DetailCourseNameText.Text = cell.Shared.CourseName_VN;
        DetailScheduleText.Text = string.IsNullOrWhiteSpace(timeRange)
            ? $"{dayLabel} · {periodRange}"
            : $"{dayLabel} · {periodRange} ({timeRange})";
        DetailRoomText.Text = cell.Room;
        DetailGroupCreditsText.Text = $"Nhóm {cell.Shared.Group} · {cell.Shared.Credits} TC";
        DetailLecturerText.Text = cell.Shared.Lecturer;
        DetailSlotsText.Text = cell.Shared.RemainingConcatTotalStudents;

        CellDetailSheet.Open();
    }
}
