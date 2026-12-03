using System;
using System.Collections.Generic;
using CTUScheduler.Presentation.Features.Contact.ViewModels;
using CTUScheduler.Presentation.Features.Grades.ViewModels;
using CTUScheduler.Presentation.Features.Home.ViewModels;
using CTUScheduler.Presentation.Features.TimetableManager.ViewModels;
using Material.Icons;

namespace CTUScheduler.Presentation.Shells.MainShell.Models;

public sealed class MainShellNavigationOptions
{
    public IReadOnlyList<NavigationItem> Items { get; }

    public MainShellNavigationOptions(IReadOnlyList<NavigationItem> items)
    {
        ArgumentNullException.ThrowIfNull(items);
        if (items.Count == 0)
            throw new ArgumentException("MainShellNavigationOptions requires at least one navigation item.", nameof(items));

        Items = items;
    }

    public static MainShellNavigationOptions CreateDesktopDefault() => new(
    [
        new NavigationItem("Trang chủ", MaterialIconKind.HomeOutline, typeof(HomeViewModel)),
        new NavigationItem("Học phần", MaterialIconKind.TableCog, typeof(TimetableManagerViewModel)),
        new NavigationItem("Kết quả học tập", MaterialIconKind.ChartBoxOutline, typeof(GradesViewModel)),
        new NavigationItem("Liên hệ", MaterialIconKind.EmailOutline, typeof(ContactViewModel))
    ]);

    public static MainShellNavigationOptions CreateMobileDefault() => new(
    [
        new NavigationItem("Tổng quan", MaterialIconKind.ViewDashboardOutline, typeof(HomeViewModel)),
        new NavigationItem("Lịch học", MaterialIconKind.CalendarClockOutline, typeof(TimetableManagerViewModel)),
        new NavigationItem("Điểm số", MaterialIconKind.ChartBoxOutline, typeof(GradesViewModel)),
        new NavigationItem("Thông tin", MaterialIconKind.InformationOutline, typeof(ContactViewModel))
    ]);
}
