using System.Collections.Generic;
using CTUScheduler.Core.Models.Academic.Curriculum.CourseData;

namespace CTUScheduler.Core.Models.Timetable;

public enum NoTimetableReasonKind
{
    /// <summary>Không xác định được, thường là kẹt từ ba môn trở lên</summary>
    Unknown,
    NoCourses,
    TooManyCredits,

    /// <summary>Bộ lọc tránh buổi loại hết các nhóm của một môn</summary>
    BlockedByAvoidance,

    /// <summary>Hai môn trùng giờ ở mọi cặp nhóm</summary>
    AlwaysOverlapping,

    /// <summary>Hai môn chỉ trùng giờ ở mọi cặp nhóm còn lại sau bộ lọc tránh buổi</summary>
    OverlappingAfterAvoidance
}

/// <param name="Kind">Loại lý do</param>
/// <param name="Courses">Các môn gây ra, không gồm môn thay thế của chúng</param>
/// <param name="MinimumCredits">Số tín chỉ ít nhất nếu học đủ các môn</param>
public sealed record NoTimetableReason(
    NoTimetableReasonKind Kind,
    IReadOnlyList<Course> Courses,
    int MinimumCredits = 0);
