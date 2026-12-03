using CTUScheduler.Presentation.Features.CrashReport.ViewModels;
using ReactiveUI.Avalonia;

namespace CTUScheduler.Desktop.UI.Views.Features.CrashReport;

public partial class CrashReportView : ReactiveUserControl<CrashReportViewModel>
{
    public CrashReportView()
    {
        InitializeComponent();
    }
}
