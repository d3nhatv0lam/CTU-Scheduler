using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using CTUScheduler.Core.Models.Shared;
using CTUScheduler.Core.Models.Shared.Results;

namespace CTUScheduler.AppServices.Services.ScheduleExport;

public interface IScheduleExportService
{
    Task<OperationResult<string>> ExportTimetableExcelAsync(
        ScheduleBlueprint blueprint,
        string? scheduleName = null,
        CancellationToken ct = default);

    Task<OperationResult<string>> ExportTimetablesExcelAsync(
        IReadOnlyList<(ScheduleBlueprint Blueprint, string? SheetName)> timetables,
        CancellationToken ct = default);

    Task<OperationResult<string>> ExportWorkspaceJsonAsync(CancellationToken ct = default);
}
