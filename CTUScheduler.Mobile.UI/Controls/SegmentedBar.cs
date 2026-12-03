using System;
using System.Collections;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Metadata;
using Avalonia.Controls.Primitives;
using Avalonia.Controls.Templates;

namespace CTUScheduler.Mobile.UI.Controls;

[TemplatePart("PART_SegmentList", typeof(ListBox))]
[PseudoClasses(":equal", ":android", ":ios")]
public class SegmentedBar : TemplatedControl
{
    public static readonly StyledProperty<IEnumerable?> ItemsSourceProperty =
        AvaloniaProperty.Register<SegmentedBar, IEnumerable?>(nameof(ItemsSource));

    public static readonly StyledProperty<object?> SelectedItemProperty =
        AvaloniaProperty.Register<SegmentedBar, object?>(
            nameof(SelectedItem),
            defaultBindingMode: Avalonia.Data.BindingMode.TwoWay);

    public static readonly StyledProperty<int> SelectedIndexProperty =
        AvaloniaProperty.Register<SegmentedBar, int>(
            nameof(SelectedIndex),
            -1,
            defaultBindingMode: Avalonia.Data.BindingMode.TwoWay);

    public static readonly StyledProperty<IDataTemplate?> ItemTemplateProperty =
        AvaloniaProperty.Register<SegmentedBar, IDataTemplate?>(nameof(ItemTemplate));

    public static readonly StyledProperty<bool> UseEqualSegmentsProperty =
        AvaloniaProperty.Register<SegmentedBar, bool>(nameof(UseEqualSegments), false);

    private ListBox? _segmentList;
    private bool _isSyncing;

    public IEnumerable? ItemsSource
    {
        get => GetValue(ItemsSourceProperty);
        set => SetValue(ItemsSourceProperty, value);
    }

    public object? SelectedItem
    {
        get => GetValue(SelectedItemProperty);
        set => SetValue(SelectedItemProperty, value);
    }

    public int SelectedIndex
    {
        get => GetValue(SelectedIndexProperty);
        set => SetValue(SelectedIndexProperty, value);
    }

    public IDataTemplate? ItemTemplate
    {
        get => GetValue(ItemTemplateProperty);
        set => SetValue(ItemTemplateProperty, value);
    }

    public bool UseEqualSegments
    {
        get => GetValue(UseEqualSegmentsProperty);
        set => SetValue(UseEqualSegmentsProperty, value);
    }

    public SegmentedBar()
    {
        PseudoClasses.Set(":android", OperatingSystem.IsAndroid());
        PseudoClasses.Set(":ios", OperatingSystem.IsIOS());
        PseudoClasses.Set(":equal", UseEqualSegments);
    }

    protected override void OnApplyTemplate(TemplateAppliedEventArgs e)
    {
        if (_segmentList is not null)
        {
            _segmentList.SelectionChanged -= OnSegmentListSelectionChanged;
            _segmentList = null;
        }

        base.OnApplyTemplate(e);

        _segmentList = e.NameScope.Find<ListBox>("PART_SegmentList");
        if (_segmentList is not null)
        {
            _segmentList.SelectionChanged += OnSegmentListSelectionChanged;
        }

        PseudoClasses.Set(":equal", UseEqualSegments);
        SyncFromIndexOrItem(preferIndex: SelectedIndex >= 0);
    }

    protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnAttachedToVisualTree(e);
        PseudoClasses.Set(":equal", UseEqualSegments);
        SyncFromIndexOrItem(preferIndex: SelectedIndex >= 0);
    }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);

        if (_isSyncing)
            return;

        if (change.Property == UseEqualSegmentsProperty)
        {
            PseudoClasses.Set(":equal", UseEqualSegments);
        }
        else if (change.Property == SelectedIndexProperty)
        {
            SyncFromIndexOrItem(preferIndex: true);
        }
        else if (change.Property == SelectedItemProperty)
        {
            SyncFromIndexOrItem(preferIndex: false);
        }
        else if (change.Property == ItemsSourceProperty)
        {
            SyncFromIndexOrItem(preferIndex: SelectedIndex >= 0);
        }
    }

    private void OnSegmentListSelectionChanged(object? sender, SelectionChangedEventArgs e)
    {
        if (_isSyncing || _segmentList is null || e.AddedItems.Count == 0)
            return;

        _isSyncing = true;
        try
        {
            SetCurrentValue(SelectedIndexProperty, _segmentList.SelectedIndex);
            SetCurrentValue(SelectedItemProperty, _segmentList.SelectedItem);
        }
        finally
        {
            _isSyncing = false;
        }
    }

    private void SyncFromIndexOrItem(bool preferIndex)
    {
        if (_isSyncing)
            return;

        _isSyncing = true;
        try
        {
            IEnumerable? items = ItemsSource;
            if (items is not null)
            {
                if (preferIndex)
                {
                    object? resolved = TryGetItemAt(items, SelectedIndex);
                    if (resolved is not null || SelectedIndex < 0)
                    {
                        SetCurrentValue(SelectedItemProperty, resolved);
                    }
                }
                else
                {
                    int index = IndexOfItem(items, SelectedItem);
                    SetCurrentValue(SelectedIndexProperty, index);
                }
            }

            if (_segmentList is not null)
            {
                if (_segmentList.SelectedIndex != SelectedIndex)
                {
                    _segmentList.SelectedIndex = SelectedIndex;
                }
            }
        }
        finally
        {
            _isSyncing = false;
        }
    }

    private static object? TryGetItemAt(IEnumerable items, int index)
    {
        if (index < 0)
            return null;

        if (items is IList list)
            return index < list.Count ? list[index] : null;

        int i = 0;
        foreach (object? item in items)
        {
            if (i == index)
                return item;
            i++;
        }

        return null;
    }

    private static int IndexOfItem(IEnumerable items, object? target)
    {
        if (target is null)
            return -1;

        int i = 0;
        foreach (object? item in items)
        {
            if (Equals(item, target))
                return i;
            i++;
        }

        return -1;
    }
}
