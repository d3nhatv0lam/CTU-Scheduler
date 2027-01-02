using System.Collections.Generic;
using CTUScheduler.Core.Models.Shared;

namespace CTUScheduler.AppServices.Services.TimetableGeneratorService.Models;

/// <param name="Timetables">Các lịch tốt nhất tìm được, điểm cao đứng trước</param>
/// <param name="IsPartial">True khi dừng sớm (hết giờ hoặc người dùng bấm dừng), có thể còn lịch tốt hơn</param>
public record TimetableGenerationResult(IReadOnlyList<RawTimetableData> Timetables, bool IsPartial);
