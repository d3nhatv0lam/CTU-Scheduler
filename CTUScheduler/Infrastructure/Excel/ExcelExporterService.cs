using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using ClosedXML.Excel;
using CTUScheduler.Core.Interfaces;
using CTUScheduler.Core.Models.Shared;
using CTUScheduler.Core.Models.Shared.Results;

namespace CTUScheduler.Infrastructure.Excel;

public class ExcelExporterService : IExcelExporterService
{
    public async Task<OperationResult<string>> ExportTimetableAsync(ScheduleBlueprint blueprint, string filePath)
    {
        try
        {
            if (!blueprint.IsConsistent)
                return OperationResult<string>.Failed("Dữ liệu Thời khóa biểu không nhất quán.");

            using var wb = await Task.Run(() => TimetableExcelBuilder.BuildWorkbook(blueprint)).ConfigureAwait(false);
            await SaveWorkbookToFileAsync(wb, filePath, CancellationToken.None).ConfigureAwait(false);

            return OperationResult<string>.Success(filePath);
        }
        catch (Exception ex)
        {
            return OperationResult<string>.FromException(ex);
        }
    }

    public async Task<OperationResult<string>> ExportTimetablesAsync(IEnumerable<(ScheduleBlueprint Blueprint, string SheetName)> timetables, string filePath)
    {
        try
        {
            ArgumentNullException.ThrowIfNull(timetables);

            var selectedTimetables = timetables.ToList();
            if (selectedTimetables.Count == 0)
                return OperationResult<string>.Failed("Không có thời khóa biểu nào để xuất.");

            if (selectedTimetables.Any(t => !t.Blueprint.IsConsistent))
                return OperationResult<string>.Failed("Có thời khóa biểu không nhất quán, không thể xuất file.");

            using var wb = await Task.Run(() => TimetableExcelBuilder.BuildWorkbook(selectedTimetables)).ConfigureAwait(false);
            await SaveWorkbookToFileAsync(wb, filePath, CancellationToken.None).ConfigureAwait(false);

            return OperationResult<string>.Success(filePath);
        }
        catch (Exception ex)
        {
            return OperationResult<string>.FromException(ex);
        }
    }

    public async Task<OperationResult> ExportTimetableToStreamAsync(
        ScheduleBlueprint blueprint,
        Stream outputStream,
        CancellationToken ct = default)
    {
        try
        {
            ArgumentNullException.ThrowIfNull(outputStream);

            if (!blueprint.IsConsistent)
                return OperationResult.Failed("Dữ liệu Thời khóa biểu không nhất quán.");

            using var wb = await Task.Run(() => TimetableExcelBuilder.BuildWorkbook(blueprint), ct).ConfigureAwait(false);
            await Task.Run(() => wb.SaveAs(outputStream), ct).ConfigureAwait(false);

            return OperationResult.Success();
        }
        catch (Exception ex)
        {
            return OperationResult.FromException(ex);
        }
    }

    public async Task<OperationResult> ExportTimetablesToStreamAsync(
        IEnumerable<(ScheduleBlueprint Blueprint, string SheetName)> timetables,
        Stream outputStream,
        CancellationToken ct = default)
    {
        try
        {
            ArgumentNullException.ThrowIfNull(timetables);
            ArgumentNullException.ThrowIfNull(outputStream);

            var selectedTimetables = timetables.ToList();
            if (selectedTimetables.Count == 0)
                return OperationResult.Failed("Không có thời khóa biểu nào để xuất.");

            if (selectedTimetables.Any(t => !t.Blueprint.IsConsistent))
                return OperationResult.Failed("Có thời khóa biểu không nhất quán, không thể xuất file.");

            using var wb = await Task.Run(() => TimetableExcelBuilder.BuildWorkbook(selectedTimetables), ct).ConfigureAwait(false);
            await Task.Run(() => wb.SaveAs(outputStream), ct).ConfigureAwait(false);

            return OperationResult.Success();
        }
        catch (Exception ex)
        {
            return OperationResult.FromException(ex);
        }
    }

    private static async Task SaveWorkbookToFileAsync(XLWorkbook workbook, string filePath, CancellationToken ct)
    {
        var dir = Path.GetDirectoryName(filePath);
        if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir))
        {
            Directory.CreateDirectory(dir);
        }

        await Task.Run(() => workbook.SaveAs(filePath), ct).ConfigureAwait(false);
    }
}