using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using DynamicData;
using ReactiveUI;
using ReactiveUI.SourceGenerators;

namespace CTUScheduler.Presentation.Features.Scheduling.Models.Context;

public partial class SchedulingWizardContext : ReactiveObject, IDisposable
{
    private readonly IDisposable _cleanUpTrigger;
    private readonly CancellationTokenSource _closed = new();
    private readonly List<string> _loadWarnings = [];
    private readonly HashSet<string> _plannedCodes = new(StringComparer.OrdinalIgnoreCase);

    [Reactive] private int _loadedCourseCount;
    [Reactive] private int _totalCourseCount;
    [Reactive] private DateTimeOffset? _seatsUpdatedAt;

    /// <summary>Mã các môn đã yêu cầu nhưng không lấy được, có thể thử tải lại</summary>
    [Reactive] private IReadOnlyList<string> _missingCourseCodes = [];

    public SourceList<CourseBlueprint> CourseBlueprints { get; } = new();
    public IReadOnlyList<string> LoadWarnings => _loadWarnings;

    /// <summary>Danh sách môn hoặc nhóm đã khác với lúc nạp từ kế hoạch</summary>
    public bool HasCourseEdits =>
        CourseBlueprints.Items.Any(x => x.IsEdited) ||
        !_plannedCodes.SetEquals(CourseBlueprints.Items.Select(x => x.CoreCourse.Code));

    /// <summary>Đưa các môn vừa tải vào danh sách, thay bản cũ của chính các môn đó và giữ nguyên môn khác</summary>
    public void ReplacePlannedCourses(IReadOnlyList<CourseBlueprint> loaded, IEnumerable<string> droppedCodes)
    {
        _plannedCodes.ExceptWith(droppedCodes);
        var replaced = loaded.Select(x => x.CoreCourse.Code).Concat(droppedCodes)
            .ToHashSet(StringComparer.OrdinalIgnoreCase);
        _plannedCodes.UnionWith(loaded.Select(x => x.CoreCourse.Code));

        CourseBlueprints.Edit(list =>
        {
            list.RemoveMany(list.Where(x => replaced.Contains(x.CoreCourse.Code)).ToList());
            list.AddRange(loaded);
        });
    }

    public void AddLoadWarning(string message)
    {
        if (!string.IsNullOrWhiteSpace(message))
        {
            _loadWarnings.Add(message);
        }
    }

    public void ClearLoadWarnings()
    {
        _loadWarnings.Clear();
    }

    public SchedulingWizardContext()
    {
        _cleanUpTrigger = CourseBlueprints.Connect()
            .DisposeMany()
            .Subscribe();
    }

    /// <summary>
    /// Chạy một lượt tải và dừng nó khi màn hình đóng. Đóng rồi thì không còn ai nhận lỗi, để lọt ra sẽ làm app văng.
    /// </summary>
    public async Task RunUntilClosedAsync(Func<CancellationToken, Task> load)
    {
        try
        {
            await load(_closed.Token);
        }
        catch (Exception) when (_closed.IsCancellationRequested)
        {
        }
    }

    public void Dispose()
    {
        _closed.Cancel();
        foreach (var item in CourseBlueprints.Items)
        {
            item.Dispose();
        }
        _cleanUpTrigger.Dispose();
        CourseBlueprints.Dispose();
    }
}
