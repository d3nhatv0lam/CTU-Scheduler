using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using CTUScheduler.AppServices.Abstractions;
using CTUScheduler.AppServices.Services.UserSessionService;
using CTUScheduler.Core.Interfaces;
using CTUScheduler.Core.Models.Shared;
using CTUScheduler.Core.Models.Shared.Results;

namespace CTUScheduler.AppServices.Services.ScheduleExport;

public sealed class ScheduleExportService : IScheduleExportService
{
    private readonly IExcelExporterService _excelExporterService;
    private readonly IWorkspaceStore _workspaceStore;
    private readonly IFileExportService _fileExportService;
    private readonly TimeProvider _timeProvider;

    public ScheduleExportService(
        IExcelExporterService excelExporterService,
        IWorkspaceStore workspaceStore,
        IFileExportService fileExportService,
        TimeProvider? timeProvider = null)
    {
        ArgumentNullException.ThrowIfNull(excelExporterService);
        ArgumentNullException.ThrowIfNull(workspaceStore);
        ArgumentNullException.ThrowIfNull(fileExportService);

        _excelExporterService = excelExporterService;
        _workspaceStore = workspaceStore;
        _fileExportService = fileExportService;
        _timeProvider = timeProvider ?? TimeProvider.System;
    }

    public Task<OperationResult<string>> ExportTimetableExcelAsync(
        ScheduleBlueprint blueprint,
        string? scheduleName = null,
        CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(blueprint);
        if (!blueprint.IsConsistent)
        {
            return Task.FromResult(OperationResult<string>.Failed("Dữ liệu thời khóa biểu không nhất quán."));
        }

        string safeName = string.IsNullOrWhiteSpace(scheduleName) ? "TKB" : scheduleName.Trim();
        string fileName = $"{safeName}_{FormatTimestamp()}.xlsx";
        var descriptor = FileExportDescriptor.Excel(fileName, "Xuất thời khóa biểu ra Excel");

        return _fileExportService.ExportAsync(
            descriptor,
            async stream =>
            {
                var result = await _excelExporterService.ExportTimetableToStreamAsync(blueprint, stream, ct);
                if (result.IsFailed)
                {
                    throw result.Exception ?? new InvalidOperationException(result.FormattedErrorMessage);
                }
            },
            FileExportMode.SaveAs,
            ct);
    }

    public Task<OperationResult<string>> ExportTimetablesExcelAsync(
        IReadOnlyList<(ScheduleBlueprint Blueprint, string? SheetName)> timetables,
        CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(timetables);
        if (timetables.Count == 0)
        {
            return Task.FromResult(OperationResult<string>.Failed("Chưa có thời khóa biểu nào được chọn để xuất."));
        }

        var normalized = timetables
            .Select((item, index) => (
                item.Blueprint,
                SheetName: string.IsNullOrWhiteSpace(item.SheetName) ? $"TKB_{index + 1}" : item.SheetName.Trim()))
            .ToList();

        string fileName = $"CTU_Scheduler_TKB_{FormatTimestamp()}.xlsx";
        var descriptor = FileExportDescriptor.Excel(fileName, "Xuất các thời khóa biểu ra Excel");

        return _fileExportService.ExportAsync(
            descriptor,
            async stream =>
            {
                var result = await _excelExporterService.ExportTimetablesToStreamAsync(normalized, stream, ct);
                if (result.IsFailed)
                {
                    throw result.Exception ?? new InvalidOperationException(result.FormattedErrorMessage);
                }
            },
            FileExportMode.SaveAs,
            ct);
    }

    public Task<OperationResult<string>> ExportWorkspaceJsonAsync(CancellationToken ct = default)
    {
        string fileName = $"CTU_Scheduler_TKB_{FormatTimestamp()}.json";
        var descriptor = FileExportDescriptor.Json(fileName, "Lưu dữ liệu thời khóa biểu");

        return _fileExportService.ExportAsync(
            descriptor,
            async stream =>
            {
                var result = await Task.Run(() => _workspaceStore.SaveAsync(stream), ct);
                if (result.IsFailed)
                {
                    throw result.Exception ?? new InvalidOperationException(result.FormattedErrorMessage);
                }
            },
            FileExportMode.SaveAs,
            ct);
    }

    private string FormatTimestamp() => _timeProvider.GetLocalNow().ToString("yyyyMMdd_HHmmss");
}
