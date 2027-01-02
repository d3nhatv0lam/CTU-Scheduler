using System.Collections.Generic;
using System.Linq;
using CTUScheduler.Core.Algorithms.Pruning;
using CTUScheduler.Core.Models.Shared;
using CTUScheduler.Core.Models.Timetable;
using CTUScheduler.Core.Validators;

namespace CTUScheduler.Core.Algorithms;

/// <summary>Tìm lý do dễ hiểu nhất khi không có thời khóa biểu nào hợp lệ.</summary>
public static class NoTimetableExplainer
{
    /// <param name="courseSets">Mỗi phần tử là các lựa chọn của một môn chính và các môn thay thế cho nó</param>
    /// <param name="maxCredits">Giới hạn tín chỉ, null nếu không giới hạn</param>
    /// <param name="avoidanceSlots">Các buổi cần tránh</param>
    public static NoTimetableReason Explain(
        IReadOnlyList<IReadOnlyList<SectionChoice>> courseSets,
        int? maxCredits,
        IReadOnlyList<AvoidanceSlot> avoidanceSlots)
    {
        var sets = courseSets.Where(x => x.Count > 0).ToList();
        if (sets.Count == 0) return new NoTimetableReason(NoTimetableReasonKind.NoCourses, []);

        var minimumCredits = sets.Sum(set => set.Min(x => x.Course.Credits));
        if (minimumCredits > maxCredits)
            return new NoTimetableReason(NoTimetableReasonKind.TooManyCredits, [], minimumCredits);

        var avoidRule = new AvoidTimePruningRule(avoidanceSlots);
        var remaining = sets.Select(set => set.Where(x => avoidRule.CanContinue([], x)).ToList()).ToList();

        var blocked = remaining.FindIndex(x => x.Count == 0);
        if (blocked >= 0)
            return new NoTimetableReason(NoTimetableReasonKind.BlockedByAvoidance, [sets[blocked][0].Course]);

        return FindOverlappingPair(sets, NoTimetableReasonKind.AlwaysOverlapping)
               ?? FindOverlappingPair(remaining, NoTimetableReasonKind.OverlappingAfterAvoidance)
               ?? new NoTimetableReason(NoTimetableReasonKind.Unknown, []);
    }

    private static NoTimetableReason? FindOverlappingPair(
        IReadOnlyList<IReadOnlyList<SectionChoice>> sets, NoTimetableReasonKind kind)
    {
        for (var i = 0; i < sets.Count; i++)
        {
            for (var j = i + 1; j < sets.Count; j++)
            {
                if (sets[i].All(x => sets[j].All(y => ScheduleValidator.IsOverlapTimeTable(x.Section, y.Section))))
                    return new NoTimetableReason(kind, [sets[i][0].Course, sets[j][0].Course]);
            }
        }

        return null;
    }
}
