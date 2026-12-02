using Avalonia.Controls;
using Avalonia.Data.Converters;
using Avalonia.Interactivity;
using Avalonia.Media;
using CTUScheduler.Core.Models.Academic.Grades;
using CTUScheduler.Presentation.Features.Grades.Helpers;
using CTUScheduler.Presentation.Features.Grades.ViewModels.Components;
using ReactiveUI.Avalonia;

namespace CTUScheduler.Mobile.UI.Views.Features.Grades.Components;

public partial class GradeChartsView : ReactiveUserControl<GradeChartsViewModel>
{
    public static readonly FuncValueConverter<string?, IBrush?> HexToBrushConverter =
        new(hex =>
        {
            if (string.IsNullOrWhiteSpace(hex))
                return Brushes.Gray;

            return Color.TryParse(hex, out Color color)
                ? new SolidColorBrush(color)
                : Brushes.Gray;
        });

    public static readonly FuncValueConverter<GradeLetter, string> GradeLetterToLabelConverter =
        new(letter => letter.ToDisplayLabel());

    public static readonly FuncValueConverter<bool, string> DistributionModeLabelConverter =
        new(byCredits => byCredits ? "Theo tín chỉ" : "Theo số môn");

    public static readonly FuncMultiValueConverter<object?, bool> IsSameOptionConverter =
        new(values =>
        {
            using var enumerator = values.GetEnumerator();
            if (!enumerator.MoveNext())
                return false;
            object? first = enumerator.Current;
            if (!enumerator.MoveNext())
                return false;
            object? second = enumerator.Current;
            return first is not null && Equals(first, second);
        });

    public GradeChartsView()
    {
        InitializeComponent();
    }

    private void OnSelectAllSemestersClick(object? sender, RoutedEventArgs e)
    {
        if (ViewModel is not null)
            ViewModel.IsMobileRecentRangeOnly = false;
    }

    private void OnSelectRecentSemestersClick(object? sender, RoutedEventArgs e)
    {
        if (ViewModel is not null)
            ViewModel.IsMobileRecentRangeOnly = true;
    }

    private void OnShowAllCourseScoresClick(object? sender, RoutedEventArgs e)
    {
        if (ViewModel is not null)
            ViewModel.IsMobileCourseListExpanded = true;
    }

    private void OnOpenCourseFilterSheetClick(object? sender, RoutedEventArgs e)
    {
        CourseFilterSheet.Open();
    }

    private void OnSelectCourseFilterOptionClick(object? sender, RoutedEventArgs e)
    {
        if (sender is Control { DataContext: SemesterFilterOption option } && ViewModel is not null)
        {
            ViewModel.SelectedCourseFilter = option;
        }

        CourseFilterSheet.Close();
    }
}
