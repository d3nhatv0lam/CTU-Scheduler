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
    public void BuildWorkbook_ShouldSetFixedColumnWidthsForLecturerTable()
    {
        // Arrange
        var section = new CourseSection(
            IsCancelled: false,
            Key: 1,
            Code: "CT178",
            Group: "01",
            Lecturer: "Giảng viên A",
            LecturerEmail: "a@ctu.edu.vn",
            TotalStudents: 60,
            RemainingStudents: 10,
            ClassDays: new[]
            {
                new ClassDay(2, "123-------", "201/C1")
            });

        var course = new Course(
            Code: "CT178",
            Name_VN: "Mạng máy tính",
            Credits: 3,
            TheorySessions: 30,
            PracticalSessions: 15,
            Sections: new[] { section });

        var profile = new ScheduleProfile
        {
            Name = "HK1",
            SavedCourseGroupKeys = new Dictionary<string, string>
            {
                ["CT178"] = "01"
            }
        };

        var blueprint = new ScheduleBlueprint(new[] { course }, profile);

        // Act
        using var workbook = TimetableExcelBuilder.BuildWorkbook(blueprint);

        // Assert
        var sheet = workbook.Worksheets.Single();
        sheet.Column(1).Width.Should().Be(14);
        for (int col = 2; col <= 8; col++)
        {
            sheet.Column(col).Width.Should().Be(20);
        }

        sheet.Column(10).Width.Should().Be(28);
        sheet.Column(11).Width.Should().Be(10);
        sheet.Column(12).Width.Should().Be(24);
        sheet.Column(13).Width.Should().Be(12);
    }

    [Fact]
    public async Task ExportTimetableToStreamAsync_WhenBlueprintIsValid_WritesWorkbookBytes()
    {
        // Arrange
        var section = new CourseSection(
            IsCancelled: false,
            Key: 1,
            Code: "CT101",
            Group: "01",
            Lecturer: "Giảng viên B",
            LecturerEmail: "b@ctu.edu.vn",
            TotalStudents: 50,
            RemainingStudents: 5,
            ClassDays: Array.Empty<ClassDay>());

        var course = new Course(
            Code: "CT101",
            Name_VN: "Lập trình căn bản",
            Credits: 3,
            TheorySessions: 30,
            PracticalSessions: 15,
            Sections: new[] { section });

        var profile = new ScheduleProfile
        {
            Name = "HK1",
            SavedCourseGroupKeys = new Dictionary<string, string>
            {
                ["CT101"] = "01"
            }
        };

        var blueprint = new ScheduleBlueprint(new[] { course }, profile);
        var exporter = new ExcelExporterService();
        using var stream = new MemoryStream();

        // Act
        var result = await exporter.ExportTimetableToStreamAsync(blueprint, stream);

        // Assert
        result.IsSuccess.Should().BeTrue();
        stream.Length.Should().BeGreaterThan(0);
    }
}
