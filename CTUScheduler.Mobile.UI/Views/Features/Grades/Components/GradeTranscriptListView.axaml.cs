using Avalonia.Controls;
using Avalonia.Data.Converters;
using Avalonia.Interactivity;
using CTUScheduler.Core.Models.Academic.Grades;
using CTUScheduler.Presentation.Features.Grades.ViewModels.Components;
using ReactiveUI.Avalonia;

namespace CTUScheduler.Mobile.UI.Views.Features.Grades.Components;

public partial class GradeTranscriptListView : ReactiveUserControl<GradeTranscriptListViewModel>
{
    public static readonly FuncValueConverter<GradeLetter, string> GradeLetterToFourPointConverter =
        new(letter => letter switch
        {
            GradeLetter.A => "4.0",
            GradeLetter.BPlus => "3.5",
            GradeLetter.B => "3.0",
            GradeLetter.CPlus => "2.5",
            GradeLetter.C => "2.0",
            GradeLetter.DPlus => "1.5",
            GradeLetter.D => "1.0",
            GradeLetter.F => "0.0",
            _ => "--"
        });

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

    public GradeTranscriptListView()
    {
        InitializeComponent();
    }

    private void OnClearSearchClick(object? sender, RoutedEventArgs e)
    {
        if (ViewModel is not null)
        {
            ViewModel.SearchText = string.Empty;
        }
    }

    private void OnResetFiltersClick(object? sender, RoutedEventArgs e)
    {
        if (ViewModel is not null)
        {
            ViewModel.SearchText = string.Empty;
            ViewModel.SelectedSemester = SemesterFilterOption.All;
        }
    }

    private void OnOpenSemesterSheetClick(object? sender, RoutedEventArgs e)
    {
        SemesterPickerSheet.Open();
    }

    private void OnSelectSemesterOptionClick(object? sender, RoutedEventArgs e)
    {
        if (sender is Control { DataContext: SemesterFilterOption option } && ViewModel is not null)
        {
            ViewModel.SelectedSemester = option;
        }

        SemesterPickerSheet.Close();
    }
}
