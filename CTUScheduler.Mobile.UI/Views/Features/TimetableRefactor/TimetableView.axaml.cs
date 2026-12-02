using System;
using System.Reactive.Disposables;
using System.Reactive.Disposables.Fluent;
using Avalonia.Interactivity;
using CTUScheduler.Mobile.UI.ViewModels;
using CTUScheduler.Presentation.Features.TimetableRefactor.ViewModels;
using Material.Icons;
using ReactiveUI;
using ReactiveUI.Avalonia;

namespace CTUScheduler.Mobile.UI.Views.Features.TimetableRefactor;

public partial class TimetableView : ReactiveUserControl<TimetableViewModel>
{
    private const string WeeklyGridClass = "weekly-grid";
    private const string PreviewClass = "preview";
    private const string ExportRenderClass = "export-render";

    private bool _isWeeklyGridMode;

    public TimetableView()
    {
        InitializeComponent();

        this.WhenActivated(disposables =>
        {
            var agendaSubscription = new SerialDisposable().DisposeWith(disposables);

            Disposable.Create(() => DayAgendaRoot.DataContext = null)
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

    private void OnToggleGridModeClick(object? sender, RoutedEventArgs e)
    {
        _isWeeklyGridMode = !_isWeeklyGridMode;
        Classes.Set(WeeklyGridClass, _isWeeklyGridMode);

        if (_isWeeklyGridMode)
        {
            ModeStatusText.Text = "Lưới thời khóa biểu cả tuần";
            ToggleGridModeText.Text = "Xem theo ngày";
            ToggleGridModeIcon.Kind = MaterialIconKind.ViewAgendaOutline;
        }
        else
        {
            ModeStatusText.Text = "Lịch học theo ngày";
            ToggleGridModeText.Text = "Xem lưới cả tuần";
            ToggleGridModeIcon.Kind = MaterialIconKind.TableLarge;
        }
    }
}
