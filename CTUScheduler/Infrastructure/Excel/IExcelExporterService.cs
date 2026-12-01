using System.Collections.Generic;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using CTUScheduler.Core.Models.Shared;
using CTUScheduler.Core.Models.Shared.Results;

namespace CTUScheduler.Infrastructure.Excel;

public interface IExcelExporterService
{
    Task<OperationResult<string>> ExportTimetableAsync(ScheduleBlueprint blueprint, string filePath);
    Task<OperationResult<string>> ExportTimetablesAsync(IEnumerable<(ScheduleBlueprint Blueprint, string SheetName)> timetables, string filePath);
    Task<OperationResult> ExportTimetableToStreamAsync(ScheduleBlueprint blueprint, Stream outputStream, CancellationToken ct = default);
    Task<OperationResult> ExportTimetablesToStreamAsync(IEnumerable<(ScheduleBlueprint Blueprint, string SheetName)> timetables, Stream outputStream, CancellationToken ct = default);
}