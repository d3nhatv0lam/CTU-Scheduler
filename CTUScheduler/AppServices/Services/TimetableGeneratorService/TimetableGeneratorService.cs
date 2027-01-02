using System;
using System.Collections.Generic;
using System.Linq;
using System.Reactive.Disposables;
using System.Reactive.Linq;
using System.Threading;
using CTUScheduler.AppServices.Services.TimetableGeneratorService.Models;
using CTUScheduler.Core.Algorithms;
using CTUScheduler.Core.Algorithms.Pruning;
using CTUScheduler.Core.Extensions;
using CTUScheduler.Core.Interfaces;
using CTUScheduler.Core.Models.Shared;
using CTUScheduler.Core.Models.Timetable;
using Microsoft.Extensions.Logging;

namespace CTUScheduler.AppServices.Services.TimetableGeneratorService;

public class TimetableGeneratorService : ITimetableGeneratorService
{
    private readonly ILogger<TimetableGeneratorService> _logger;

    public TimetableGeneratorService(ILogger<TimetableGeneratorService> logger)
    {
        _logger = logger;
    }

    public IObservable<TimetableGenerationResult> Generate(IEnumerable<IReadOnlyList<SectionChoice>> sets,
        ScheduleGenerationOptions? options = null)
    {
        var opts = options ?? new ScheduleGenerationOptions();
        IPruningRule[] pruningArray = [new OverlapPruningRule(), .. opts.AdditionalPruningRules];
        IPostFilterRule[] postFilterArray = opts.AdditionalPostFilterRules.ToArray();
        IScheduleScorer[] scorers = opts.Scorers.ToArray();

        _logger.LogInformation("Bắt đầu tạo lịch. MaxResults: {Max}, Timeout: {Timeout}",
            opts.MaxResults, opts.Timeout);

        return Observable.Create<TimetableGenerationResult>(observer =>
        {
            using var linkedCts = CancellationTokenSource.CreateLinkedTokenSource(opts.CancellationToken);
            if (opts.Timeout.HasValue) linkedCts.CancelAfter(opts.Timeout.Value);
            var token = linkedCts.Token;

            var queue = new PriorityQueue<RawTimetableData, double>();
            int count = 0;
            int? max = opts.MaxResults;
            try
            {
                var orderedSetList = sets
                    .Where(s => s is not null && s.Count > 0)
                    .OrderBy(s => s.Count)
                    .ToList();

                _logger.LogDebug("Dữ liệu đầu vào: {Count} nhóm môn học.", orderedSetList.Count);

                var results = Combinatorics.CartesianProduct(
                    orderedSetList,
                    isValidCandidate: (path, candidate) => ValidateCandidate(path, candidate, pruningArray),
                    isValidFull: fullTimetable => ValidateFull(fullTimetable, postFilterArray),
                    token
                );

                foreach (var schedule in results)
                {
                    count++;
                    var rawTimetable = new RawTimetableData(schedule)
                    {
                        Score = CalculateScore(schedule, scorers)
                    };

                    if (max.HasValue && queue.Count >= max)
                    {
                        if (queue.TryPeek(out _, out var priority)
                            && priority > rawTimetable.Score) continue;

                        queue.Dequeue();
                    }

                    queue.Enqueue(rawTimetable, rawTimetable.Score);
                }

                // CartesianProduct kết thúc êm khi bị dừng chứ không ném exception
                bool isPartial = token.IsCancellationRequested;
                _logger.LogInformation(
                    "Kết thúc tạo lịch. Dừng sớm: {IsPartial}, tìm thấy: {Count}, giữ lại {QueueCount} kết quả tốt nhất",
                    isPartial,
                    count,
                    queue.Count);

                observer.OnNext(new TimetableGenerationResult(queue.ToReverseOrderList(), isPartial));
                observer.OnCompleted();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lỗi không xác định trong quá trình tạo lịch.");
                observer.OnError(ex);
            }

            return Disposable.Empty;
        });
    }

    private static bool ValidateCandidate(
        ReadOnlySpan<SectionChoice> path,
        SectionChoice candidate,
        IPruningRule[] rules)
    {
        for (int i = 0; i < rules.Length; i++)
        {
            if (!rules[i].CanContinue(path, candidate)) return false;
        }

        return true;
    }

    private static bool ValidateFull(
        ReadOnlySpan<SectionChoice> fullTimetable,
        IPostFilterRule[] filters)
    {
        for (int i = 0; i < filters.Length; i++)
        {
            if (!filters[i].IsSatisfied(fullTimetable)) return false;
        }

        return true;
    }

    private static double CalculateScore(IReadOnlyList<SectionChoice> schedule, IScheduleScorer[] scorers)
    {
        var totalScore = 0D;
        var totalWeight = 0D;

        foreach (var score in scorers)
        {
            totalWeight += score.Weight;
            totalScore += score.CalculateScore(schedule) * score.Weight;
        }

        return totalWeight > 0 ? Math.Clamp(totalScore / totalWeight, 0D, 1D) : 0D;
    }
}