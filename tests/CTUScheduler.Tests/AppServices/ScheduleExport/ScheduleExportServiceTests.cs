using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using CTUScheduler.AppServices.Abstractions;
using CTUScheduler.AppServices.Services.ScheduleExport;
using CTUScheduler.AppServices.Services.UserSessionService;
using CTUScheduler.Core.Interfaces;
using CTUScheduler.Core.Models.Academic.Curriculum.CourseData;
using CTUScheduler.Core.Models.Academic.Curriculum.Schedule;
using CTUScheduler.Core.Models.Shared;
using CTUScheduler.Core.Models.Shared.Results;
using FluentAssertions;
using NSubstitute;
using Xunit;

namespace CTUScheduler.Tests.AppServices.ScheduleExport;

public class ScheduleExportServiceTests
{
    private readonly IExcelExporterService _excelExporter = Substitute.For<IExcelExporterService>();
    private readonly IWorkspaceStore _workspaceStore = Substitute.For<IWorkspaceStore>();
    private readonly IFileExportService _fileExportService = Substitute.For<IFileExportService>();

    private static ScheduleBlueprint CreateValidBlueprint()
    {
        var section = new CourseSection(false, 1, "CT101", "01", "GV A", "a@ctu.edu.vn", 60, 10, []);
        var course = new Course("CT101", "Lập trình căn bản", 3, 30, 0, [section]);
        var profile = new ScheduleProfile
        {
            Name = "HK1",
            SavedCourseGroupKeys = new Dictionary<string, string> { ["CT101"] = "01" }
        };
        return new ScheduleBlueprint([course], profile);
    }

    [Fact]
    public void FileExportDescriptor_NormalizesExtensionAndInvalidCharacters()
    {
        var json = FileExportDescriptor.Json("  TKB:2026/HK2  ");
        json.SuggestedFileName.Should().EndWith(".json");
        json.SuggestedFileName.Should().NotContain("/");
        json.MimeType.Should().Be(FileExportDescriptor.JsonMimeType);
        json.Extension.Should().Be(".json");

        var excel = FileExportDescriptor.Excel("LichHoc.XLSX");
        excel.SuggestedFileName.Should().Be("LichHoc.XLSX");
        excel.MimeType.Should().Be(FileExportDescriptor.ExcelMimeType);

        var fallback = FileExportDescriptor.Png("   ");
        fallback.SuggestedFileName.Should().Be("CTU_Scheduler_Export.png");
        fallback.MimeType.Should().Be(FileExportDescriptor.PngMimeType);
    }

    [Fact]
    public async Task ExportTimetableExcelAsync_WhenBlueprintInconsistent_ReturnsFailedWithoutCallingExport()
    {
        var section = new CourseSection(false, 1, "CT101", "01", "GV A", "a@ctu.edu.vn", 60, 10, []);
        var course = new Course("CT101", "Lập trình căn bản", 3, 30, 0, [section]);
        var profile = new ScheduleProfile
        {
            Name = "HK1",
            SavedCourseGroupKeys = new Dictionary<string, string> { ["CT999"] = "99" }
        };
        var inconsistent = new ScheduleBlueprint([course], profile);

        var service = new ScheduleExportService(_excelExporter, _workspaceStore, _fileExportService);
        var result = await service.ExportTimetableExcelAsync(inconsistent, "Lịch 1");

        result.IsFailed.Should().BeTrue();
        await _fileExportService.DidNotReceiveWithAnyArgs().ExportAsync(default!, default!, default, default);
    }

    [Fact]
    public async Task ExportTimetableExcelAsync_UsesSaveAsModeAndNormalizedExcelDescriptor()
    {
        FileExportDescriptor? capturedDescriptor = null;
        FileExportMode? capturedMode = null;

        _excelExporter.ExportTimetableToStreamAsync(Arg.Any<ScheduleBlueprint>(), Arg.Any<Stream>(), Arg.Any<CancellationToken>())
            .Returns(OperationResult.Success());
        _fileExportService.ExportAsync(
                Arg.Do<FileExportDescriptor>(d => capturedDescriptor = d),
                Arg.Any<Func<Stream, Task>>(),
                Arg.Do<FileExportMode>(m => capturedMode = m),
                Arg.Any<CancellationToken>())
            .Returns(async call =>
            {
                var writer = call.Arg<Func<Stream, Task>>();
                using var ms = new MemoryStream();
                await writer(ms);
                return OperationResult<string>.Success("saved.xlsx");
            });

        var service = new ScheduleExportService(_excelExporter, _workspaceStore, _fileExportService);
        var result = await service.ExportTimetableExcelAsync(CreateValidBlueprint(), "   ");

        result.IsSuccess.Should().BeTrue();
        capturedMode.Should().Be(FileExportMode.SaveAs);
        capturedDescriptor.Should().NotBeNull();
        capturedDescriptor!.SuggestedFileName.Should().StartWith("TKB_").And.EndWith(".xlsx");
        capturedDescriptor.MimeType.Should().Be(FileExportDescriptor.ExcelMimeType);
    }

    [Fact]
    public async Task ExportTimetablesExcelAsync_WhenEmpty_ReturnsFailed()
    {
        var service = new ScheduleExportService(_excelExporter, _workspaceStore, _fileExportService);
        var result = await service.ExportTimetablesExcelAsync([]);

        result.IsFailed.Should().BeTrue();
        await _fileExportService.DidNotReceiveWithAnyArgs().ExportAsync(default!, default!, default, default);
    }

    [Fact]
    public async Task ExportTimetablesExcelAsync_NormalizesBlankSheetNames()
    {
        List<(ScheduleBlueprint Blueprint, string SheetName)>? capturedSheets = null;

        _excelExporter.ExportTimetablesToStreamAsync(
                Arg.Do<IEnumerable<(ScheduleBlueprint Blueprint, string SheetName)>>(items => capturedSheets = [.. items]),
                Arg.Any<Stream>(),
                Arg.Any<CancellationToken>())
            .Returns(OperationResult.Success());

        _fileExportService.ExportAsync(
                Arg.Any<FileExportDescriptor>(),
                Arg.Any<Func<Stream, Task>>(),
                Arg.Any<FileExportMode>(),
                Arg.Any<CancellationToken>())
            .Returns(async call =>
            {
                using var ms = new MemoryStream();
                await call.Arg<Func<Stream, Task>>()(ms);
                return OperationResult<string>.Success("multi.xlsx");
            });

        var service = new ScheduleExportService(_excelExporter, _workspaceStore, _fileExportService);
        var bp = CreateValidBlueprint();
        var result = await service.ExportTimetablesExcelAsync([(bp, " "), (bp, "Phương án A")]);

        result.IsSuccess.Should().BeTrue();
        capturedSheets.Should().NotBeNull();
        capturedSheets!.Select(x => x.SheetName).Should().Equal("TKB_1", "Phương án A");
    }

    [Fact]
    public async Task ExportWorkspaceJsonAsync_UsesSaveAsModeAndPreservesUserCancellation()
    {
        FileExportDescriptor? capturedDescriptor = null;
        FileExportMode? capturedMode = null;

        _fileExportService.ExportAsync(
                Arg.Do<FileExportDescriptor>(d => capturedDescriptor = d),
                Arg.Any<Func<Stream, Task>>(),
                Arg.Do<FileExportMode>(m => capturedMode = m),
                Arg.Any<CancellationToken>())
            .Returns(OperationResult<string>.Failed("Đã hủy", kind: OperationFailureReason.UserAction));

        var service = new ScheduleExportService(_excelExporter, _workspaceStore, _fileExportService);
        var result = await service.ExportWorkspaceJsonAsync();

        result.IsFailed.Should().BeTrue();
        result.Kind.Should().Be(OperationFailureReason.UserAction);
        capturedMode.Should().Be(FileExportMode.SaveAs);
        capturedDescriptor.Should().NotBeNull();
        capturedDescriptor!.SuggestedFileName.Should().StartWith("CTU_Scheduler_TKB_").And.EndWith(".json");
        capturedDescriptor.MimeType.Should().Be(FileExportDescriptor.JsonMimeType);
    }
}
