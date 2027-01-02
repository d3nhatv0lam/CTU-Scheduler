using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using CTUScheduler.AppServices.Abstractions;
using CTUScheduler.AppServices.Services.UserSessionService;
using CTUScheduler.Core.Exceptions;
using CTUScheduler.Core.Models.Academic.Curriculum.CourseData;
using CTUScheduler.Core.Models.Shared.Results;
using CTUScheduler.Presentation.Features.Scheduling.Models.Context;
using Microsoft.Extensions.Logging;

namespace CTUScheduler.Presentation.Features.Scheduling.Models;

/// <summary>
/// Nạp các môn trong kế hoạch học tập vào màn xếp lịch và ghi lại môn nào không lấy được.
/// </summary>
public class PlannedCourseLoader(
    ICourseCatalogService courseCatalogService,
    ICourseRegistrationService courseRegistrationService,
    IPlannedCourseStore plannedCourseStore,
    ILogger<PlannedCourseLoader> logger)
{
    /// <exception cref="BatchFetchAbortedException">Phiên hết hạn, hoặc không tải được kế hoạch học tập</exception>
    public async Task LoadAsync(SchedulingWizardContext context, CancellationToken cancellationToken = default)
    {
        // Vào thẳng màn xếp lịch ngay khi mở app thì kế hoạch có thể chưa được tải
        if (plannedCourseStore.Current is null) await RefreshPlanAsync(cancellationToken);

        await LoadCoursesAsync(context, BuildLookup(plannedCourseStore.Current ?? []), [], cancellationToken);
    }

    /// <summary>
    /// Tải lại kế hoạch học tập và số chỗ. Các môn trong kế hoạch trở về mặc định, môn tự thêm được giữ nguyên.
    /// </summary>
    /// <exception cref="BatchFetchAbortedException">Phiên hết hạn, hoặc không tải được kế hoạch học tập</exception>
    public async Task ReloadAsync(SchedulingWizardContext context, CancellationToken cancellationToken = default)
    {
        var previous = BuildLookup(plannedCourseStore.Current ?? []);
        await RefreshPlanAsync(cancellationToken);
        var planned = BuildLookup(plannedCourseStore.Current ?? []);

        await LoadCoursesAsync(context, planned, previous.Keys.Where(x => !planned.ContainsKey(x)).ToList(),
            cancellationToken);

        // Còn môn giữ số chỗ cũ thì không được ghi là vừa cập nhật
        if (context.MissingCourseCodes.Count == 0 &&
            context.CourseBlueprints.Items.All(x => planned.ContainsKey(x.CoreCourse.Code)))
        {
            context.SeatsUpdatedAt = DateTimeOffset.Now;
        }
    }

    private async Task RefreshPlanAsync(CancellationToken cancellationToken)
    {
        var result = await courseRegistrationService.RefreshPlannedCourseAsync(cancellationToken);
        if (!result.IsSuccess)
        {
            throw new BatchFetchAbortedException(
                result.FirstErrorMessage ?? "Không thể tải kế hoạch học tập.", result.Exception, result.Kind);
        }
    }

    /// <summary>Chỉ tải lại các môn lần trước không lấy được</summary>
    /// <exception cref="BatchFetchAbortedException">Phiên hết hạn</exception>
    public Task RetryMissingAsync(SchedulingWizardContext context, CancellationToken cancellationToken = default)
    {
        var missing = context.MissingCourseCodes.ToHashSet(StringComparer.OrdinalIgnoreCase);
        var planned = BuildLookup(plannedCourseStore.Current ?? [])
            .Where(x => missing.Contains(x.Key))
            .ToDictionary(StringComparer.OrdinalIgnoreCase);

        return LoadCoursesAsync(context, planned, [], cancellationToken);
    }

    private async Task LoadCoursesAsync(
        SchedulingWizardContext context,
        Dictionary<string, PlannedCourse> plannedByCode,
        IReadOnlyList<string> droppedCodes,
        CancellationToken cancellationToken)
    {
        context.LoadedCourseCount = 0;
        context.TotalCourseCount = plannedByCode.Count;
        if (plannedByCode.Count == 0)
        {
            context.ReplacePlannedCourses([], droppedCodes);
            context.MissingCourseCodes = [];
            return;
        }

        var received = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var blueprints = new List<CourseBlueprint>();
        var fallbackCodes = new List<string>();
        var emptyCodes = new List<string>();

        try
        {
            await foreach (var course in courseCatalogService.FetchCoursesBatchAsync(
                               plannedByCode.Keys,
                               cancellationToken: cancellationToken))
            {
                var code = course.Code?.Trim();
                if (string.IsNullOrEmpty(code) ||
                    !plannedByCode.TryGetValue(code, out var plannedCourse) ||
                    !received.Add(code))
                {
                    continue;
                }

                context.LoadedCourseCount = received.Count;

                var match = PlannedCourseSectionMatcher.Match(course, plannedCourse);
                if (match.Sections.Count == 0)
                {
                    emptyCodes.Add(code);
                    continue;
                }

                if (match.IsFallback) fallbackCodes.Add(code);
                blueprints.Add(new CourseBlueprint(course, match.Sections)
                {
                    RegisteredGroup = plannedCourse.IsRegistered && !match.IsFallback ? match.Sections[0].Group : null
                });
            }
        }
        catch (BatchFetchAbortedException ex) when (ex.Kind != OperationFailureReason.Unauthorized)
        {
            // Một môn lỗi không được làm mất các môn đã tải xong
            logger.LogWarning(ex, "Course batch aborted after {Received}/{Total} courses",
                received.Count, plannedByCode.Count);
        }

        context.ReplacePlannedCourses(blueprints, [.. droppedCodes, .. emptyCodes]);
        context.MissingCourseCodes = plannedByCode.Keys.Where(code => !received.Contains(code)).ToList();
        // Tải lại môn thiếu không làm mới số chỗ của các môn đã có, nên giữ giờ của lượt đầu
        if (received.Count > 0) context.SeatsUpdatedAt ??= DateTimeOffset.Now;

        if (emptyCodes.Count > 0)
        {
            context.AddLoadWarning($"{string.Join(", ", emptyCodes)} chưa có nhóm nào trong học kỳ này.");
        }

        if (fallbackCodes.Count > 0)
        {
            logger.LogWarning("Could not match registered sections for courses {CourseCodes}", fallbackCodes);
            context.AddLoadWarning(
                $"Không tìm thấy nhóm đã đăng ký cho {string.Join(", ", fallbackCodes)}, đã nạp các nhóm khác để bạn chọn lại.");
        }
    }

    private static Dictionary<string, PlannedCourse> BuildLookup(IReadOnlyList<PlannedCourse> plannedCourses)
    {
        var lookup = new Dictionary<string, PlannedCourse>(StringComparer.OrdinalIgnoreCase);

        foreach (var course in plannedCourses)
        {
            if (string.IsNullOrWhiteSpace(course.Code) ||
                PlannedCourseSectionMatcher.IsAdvisoryCourse(course.Code))
            {
                continue;
            }

            var key = course.Code.Trim();
            if (!lookup.TryGetValue(key, out var existing) || (!existing.IsRegistered && course.IsRegistered))
            {
                lookup[key] = course;
            }
        }

        return lookup;
    }
}
