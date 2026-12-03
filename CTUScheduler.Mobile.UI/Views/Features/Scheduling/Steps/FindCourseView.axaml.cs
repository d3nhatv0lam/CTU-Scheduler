using System;
using System.Collections.Specialized;
using System.Linq;
using System.Reactive.Disposables;
using System.Reactive.Disposables.Fluent;
using System.Reactive.Linq;
using System.Windows.Input;
using Avalonia.Input;
using Avalonia.Interactivity;
using CTUScheduler.Presentation.Features.Scheduling.Models.Context;
using CTUScheduler.Presentation.Features.Scheduling.ViewModels.Steps;
using ReactiveUI;
using ReactiveUI.Avalonia;

namespace CTUScheduler.Mobile.UI.Views.Features.Scheduling.Steps;

public partial class FindCourseView : ReactiveUserControl<FindCourseViewModel>
{
    public FindCourseView()
    {
        InitializeComponent();

        CourseKeyInput.KeyDown += OnCourseKeyInputKeyDown;

        this.WhenActivated(disposables =>
        {
            this.WhenAnyValue(x => x.ViewModel)
                .Select(vm => vm is null ? Observable.Return(false) : vm.SearchCommand.IsExecuting)
                .Switch()
                .ObserveOn(RxSchedulers.MainThreadScheduler)
                .Subscribe(isSearching => SearchLoadingBar.IsVisible = isSearching)
                .DisposeWith(disposables);

            this.WhenAnyValue(x => x.ViewModel)
                .Select(vm => vm is null
                    ? Observable.Return(false)
                    : vm.WhenAnyValue(v => v.SearchedCourse, v => v.FilteredCourseSections)
                        .Select(tuple => tuple.Item1 is not null && (tuple.Item2 is null || tuple.Item2.Count == 0)))
                .Switch()
                .ObserveOn(RxSchedulers.MainThreadScheduler)
                .Subscribe(isEmpty => EmptyFilteredCard.IsVisible = isEmpty)
                .DisposeWith(disposables);

            ObserveCartSummary(disposables);
        });
    }

    private void ObserveCartSummary(CompositeDisposable disposables)
    {
        var vmDisposables = new CompositeDisposable().DisposeWith(disposables);
        var sectionDisposables = new CompositeDisposable().DisposeWith(disposables);

        void ReattachSections(FindCourseViewModel vm)
        {
            sectionDisposables.Clear();
            UpdateCartSummaryText(vm);

            foreach (var course in vm.Courses)
            {
                if (course.Sections is INotifyCollectionChanged sectionsChanged)
                {
                    NotifyCollectionChangedEventHandler handler = (_, _) => UpdateCartSummaryText(vm);
                    sectionsChanged.CollectionChanged += handler;
                    sectionDisposables.Add(Disposable.Create(
                        (sectionsChanged, handler),
                        static state => state.sectionsChanged.CollectionChanged -= state.handler));
                }
            }
        }

        void RebindCartNotifications(FindCourseViewModel? vm)
        {
            vmDisposables.Clear();
            sectionDisposables.Clear();
            UpdateCartSummaryText(vm);

            if (vm is null)
                return;

            ReattachSections(vm);

            if (vm.Courses is INotifyCollectionChanged coursesChanged)
            {
                NotifyCollectionChangedEventHandler handler = (_, _) => ReattachSections(vm);
                coursesChanged.CollectionChanged += handler;
                vmDisposables.Add(Disposable.Create(
                    (coursesChanged, handler),
                    static state => state.coursesChanged.CollectionChanged -= state.handler));
            }
        }

        this.WhenAnyValue(x => x.ViewModel)
            .ObserveOn(RxSchedulers.MainThreadScheduler)
            .Subscribe(RebindCartNotifications)
            .DisposeWith(disposables);
    }

    private void UpdateCartSummaryText(FindCourseViewModel? vm)
    {
        if (vm is null || vm.Courses.Count == 0)
        {
            CartSummaryText.Text = "Chưa có học phần nào";
            return;
        }

        int courseCount = vm.Courses.Count;
        int sectionCount = vm.Courses.Sum(static c => c.Sections.Count);
        int totalCredits = vm.Courses.Sum(static c => c.CoreCourse.Credits);
        CartSummaryText.Text = $"{courseCount} môn • {sectionCount} nhóm • {totalCredits} tín chỉ";
    }

    private void OnCourseKeyInputKeyDown(object? sender, KeyEventArgs e)
    {
        if (e.Key != Key.Enter)
            return;

        if (ViewModel is { } vm && ((ICommand)vm.SearchCommand).CanExecute(null))
        {
            vm.IsOpenQuickSelectPopup = false;
            vm.SearchCommand.Execute().Subscribe();
            e.Handled = true;
        }
    }

    private void OnClearCourseKeyClick(object? sender, RoutedEventArgs e)
    {
        if (ViewModel is { } vm)
        {
            vm.TxtInputCourseKey = string.Empty;
        }

        CourseKeyInput.Focus();
    }

    private void OnShowAllSectionsClick(object? sender, RoutedEventArgs e)
    {
        if (ViewModel is { } vm)
        {
            vm.ShowOnlyAvailableSections = false;
        }
    }

    private void OnOpenCartSheetClick(object? sender, RoutedEventArgs e)
    {
        CartSheet.Open();
    }
}
