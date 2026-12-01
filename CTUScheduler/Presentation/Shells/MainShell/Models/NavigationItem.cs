using System;
using Material.Icons;

namespace CTUScheduler.Presentation.Shells.MainShell.Models;

public sealed record NavigationItem(
    string Title,
    MaterialIconKind Kind,
    Type ViewModelType);