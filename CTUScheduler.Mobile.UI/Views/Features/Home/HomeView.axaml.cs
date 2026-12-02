using System;
using System.Collections.Specialized;
using System.Linq;
using System.Reactive.Disposables;
using System.Reactive.Disposables.Fluent;
using System.Reactive.Linq;
using System.Reactive.Threading.Tasks;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using CTUScheduler.Core.Models.Academic.Curriculum.Registration;
using CTUScheduler.Presentation.Features.Home.ViewModels;
using CTUScheduler.Presentation.Services.Navigation;
using CTUScheduler.Presentation.Shared;
using CTUScheduler.Presentation.Shared.Controls.Timeline;
using Microsoft.Extensions.DependencyInjection;
using ReactiveUI;
using ReactiveUI.Avalonia;

namespace CTUScheduler.Mobile.UI.Views.Features.Home;

public partial class HomeView : ReactiveUserControl<HomeViewModel>
{
    public HomeView()
    {
        InitializeComponent();

        this.WhenActivated(disposables =>
        {
            if (ViewModel is not { } vm)
                return;

            vm.WhenAnyValue(x => x.RegistrationInfo)
                .ObserveOn(RxSchedulers.MainThreadScheduler)
                .Subscribe(UpdateRegistrationInfoDisplay)
                .DisposeWith(disposables);

            Observable.CombineLatest(
                    vm.WhenAnyValue(x => x.PlannedCourses),
                    vm.WhenAnyValue(x => x.IsLoadingPlannedCourses),
                    vm.WhenAnyValue(x => x.RegistrationInfo),
                    (courses, isLoading, regInfo) => (courses, isLoading, regInfo))
                .ObserveOn(RxSchedulers.MainThreadScheduler)
                .Subscribe(state =>
                {
                    int count = state.courses?.Count ?? 0;
                    string semesterSuffix = string.IsNullOrWhiteSpace(state.regInfo?.Semester)
                        ? string.Empty
                        : $" • HK {state.regInfo.Semester}";
                    CoursesSubtitleText.Text = state.courses is null
                        ? "Danh sách môn dự kiến trong kế hoạch học tập"
                        : $"{count} học phần{semesterSuffix}";

                    PlannedCoursesEmptyState.IsVisible =
                        !state.isLoading && state.courses is { Count: 0 };
                })
                .DisposeWith(disposables);

            UpdateTimelineStates(vm);
            NotifyCollectionChangedEventHandler nodesChanged = (_, _) => UpdateTimelineStates(vm);
            vm.TimelineViewModel.Nodes.CollectionChanged += nodesChanged;
            Disposable.Create(
                    (nodes: vm.TimelineViewModel.Nodes, handler: nodesChanged),
                    static state => state.nodes.CollectionChanged -= state.handler)
                .DisposeWith(disposables);

            vm.WhenAnyValue(x => x.IsLoadingRegistrationInfo)
                .ObserveOn(RxSchedulers.MainThreadScheduler)
                .Subscribe(_ => UpdateTimelineStates(vm))
                .DisposeWith(disposables);

            vm.SyncSessionCommand
                .ObserveOn(RxSchedulers.MainThreadScheduler)
                .Subscribe(result =>
                {
                    if (!result.IsSuccess)
                    {
                        string? firstError = result.Errors.FirstOrDefault()?.FormattedMessage;
                        if (!string.IsNullOrWhiteSpace(firstError))
                        {
                            RegistrationErrorText.Text = firstError;
                        }
                    }
                    else
                    {
                        RegistrationErrorText.Text = UiText.FetchFailed;
                    }
                })
                .DisposeWith(disposables);

            vm.LoadPlannedCoursesCommand
                .ObserveOn(RxSchedulers.MainThreadScheduler)
                .Subscribe(result =>
                {
                    PlannedCoursesErrorText.Text = !result.IsSuccess && result.Errors.FirstOrDefault()?.FormattedMessage is { } msg
                        ? msg
                        : "Không lấy được danh sách học phần theo KHHT.";
                })
                .DisposeWith(disposables);

            vm.LoadTuitionFeeCommand
                .ObserveOn(RxSchedulers.MainThreadScheduler)
                .Subscribe(result =>
                {
                    TuitionErrorText.Text = !result.IsSuccess && result.Errors.FirstOrDefault()?.FormattedMessage is { } msg
                        ? msg
                        : "Không lấy được thông tin học phí.";
                })
                .DisposeWith(disposables);
        });
    }

    [ActivatorUtilitiesConstructor]
    public HomeView(IBackNavigationCoordinator? backNavigationCoordinator = null) : this()
    {
        if (backNavigationCoordinator is not null)
        {
            CreditFeeSheet.BackNavigationCoordinator = backNavigationCoordinator;
            TimelineDetailSheet.BackNavigationCoordinator = backNavigationCoordinator;
        }
    }

    private void UpdateRegistrationInfoDisplay(RegistrationInformation? info)
    {
        if (info is null)
        {
            SemesterBadgeText.Text = "HK: ---";
            AcademicYearBadgeText.Text = $"NH: {UiText.Unknown}";
            MaxCreditsBadgeText.Text = $"Tối đa: {UiText.Unknown} TC";
            RegistrationInfoSummaryText.Text = UiText.FetchFailed;
            return;
        }

        string semester = info.Semester ?? "---";
        string startYear = info.AcademicYear?.ToString() ?? UiText.Unknown;
        string endYear = (info.AcademicYear ?? 0) != 0
            ? (info.AcademicYear + 1).ToString()!
            : UiText.Unknown;
        string maxCredits = info.MaxCreditPerSemester?.ToString() ?? UiText.Unknown;

        SemesterBadgeText.Text = $"Học kỳ {semester}";
        AcademicYearBadgeText.Text = $"Năm học {startYear}-{endYear}";
        MaxCreditsBadgeText.Text = $"Tối đa {maxCredits} TC";

        RegistrationInfoSummaryText.Text =
            $"Học kỳ: {semester}\nNăm học: {startYear}-{endYear}\nSố tín chỉ tối đa: {maxCredits}";
    }

    private void UpdateTimelineStates(HomeViewModel vm)
    {
        bool hasNodes = vm.TimelineViewModel.Nodes.Count > 0;
        TimelineHintText.IsVisible = hasNodes;
        TimelineEmptyState.IsVisible = !hasNodes && !vm.IsLoadingRegistrationInfo;
    }

    private async void OnRefreshRequested(object? sender, RefreshRequestedEventArgs e)
    {
        var deferral = e.GetDeferral();
        try
        {
            if (ViewModel is { } vm)
            {
                bool canExecute = await vm.SyncSessionCommand.CanExecute.FirstAsync();
                if (canExecute)
                {
                    await vm.SyncSessionCommand.Execute().ToTask();
                }
            }
        }
        catch (Exception)
        {
            // Failure states are handled by HomeViewModel and command result subscriptions.
        }
        finally
        {
            deferral.Complete();
        }
    }

    private void OnOpenCreditFeeSheetClick(object? sender, RoutedEventArgs e)
    {
        if (ViewModel?.TuitionFee is null)
            return;

        CreditFeeSheet.Open();
    }

    private void OnTimelineTapped(object? sender, TappedEventArgs e)
    {
        if ((e.Source as StyledElement)?.DataContext is not TimelineNodeViewModel node)
            return;

        TimelineSheetTitleText.Text = node.Title;
        TimelineSheetStateText.Text = node.State switch
        {
            TimelineState.Completed => "Đã hoàn thành",
            TimelineState.Active => "Đang diễn ra",
            TimelineState.Upcoming => "Sắp tới",
            _ => string.Empty
        };
        TimelineSheetStartText.Text = node.StartDate.ToString("dd/MM/yyyy HH:mm");
        TimelineSheetEndText.Text = node.EndDate.ToString("dd/MM/yyyy HH:mm");

        bool hasSubtitle = !string.IsNullOrWhiteSpace(node.Subtitle);
        TimelineSheetSubtitleText.Text = node.Subtitle;
        TimelineSheetSubtitleText.IsVisible = hasSubtitle;

        TimelineDetailSheet.Open();
    }
}
