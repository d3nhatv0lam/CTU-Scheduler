using System.Threading.Tasks;
using CTUScheduler.Presentation.Features.CrashReport.ViewModels;

namespace CTUScheduler.Presentation.Services.CrashReport;

public interface ICrashReportPresenter
{
    Task ShowCrashAsync(CrashReportViewModel viewModel, bool isFatal);
}
