using ClosedXML.Excel;
using CTUScheduler.Core.Models.Academic.Curriculum.CourseData;
using CTUScheduler.Core.Models.Academic.Curriculum.Schedule;
using CTUScheduler.Core.Models.Shared;
using CTUScheduler.Infrastructure.Excel;
using FluentAssertions;
using Xunit;

namespace CTUScheduler.Tests.Infrastructure.Excel;

public class TimetableExcelBuilderTests
{
    [Fact]
    public async Task ExportTimetableToStreamAsync_WhenBlueprintIsValid_WritesValidWorkbookWithCourseAndScheduleContent()
    {
        var section = new CourseSection(
            IsCancelled: false,
            Key: 1,
            Code: "CT178",
            Group: "01",
            Lecturer: "Giảng viên A",
            LecturerEmail: "a@ctu.edu.vn",
            TotalStudents: 60,
            RemainingStudents: 10,
            ClassDays:
            [
                new ClassDay(2, "123-------", "201/C1")
            ]);

        var course = new Course(
            Code: "CT178",
            Name_VN: "Mạng máy tính",
            Credits: 3,
            TheorySessions: 30,
            PracticalSessions: 15,
            Sections: [section]);

        var profile = new ScheduleProfile
        {
            Name = "HK1",
            SavedCourseGroupKeys = new Dictionary<string, string>
            {
                ["CT178"] = "01"
            }
        };

        var blueprint = new ScheduleBlueprint([course], profile);
        var exporter = new ExcelExporterService();
        using var stream = new MemoryStream();

        var result = await exporter.ExportTimetableToStreamAsync(blueprint, stream);

        result.IsSuccess.Should().BeTrue();
        stream.Length.Should().BeGreaterThan(0);

        stream.Position = 0;
        using var workbook = new XLWorkbook(stream);
        var sheet = workbook.Worksheets.Should().ContainSingle().Subject;
        var cellValues = sheet.CellsUsed().Select(c => c.GetString()).ToList();

        cellValues.Should().Contain(v => v.Contains("CT178"));
        cellValues.Should().Contain(v => v.Contains("Mạng máy tính"));
        cellValues.Should().Contain(v => v.Contains("Giảng viên A"));
        cellValues.Should().Contain(v => v.Contains("201/C1"));
    }
}
