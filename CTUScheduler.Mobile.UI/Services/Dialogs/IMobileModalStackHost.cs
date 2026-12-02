using Avalonia.Controls;

namespace CTUScheduler.Mobile.UI.Services.Dialogs;

public interface IMobileModalStackHost
{
    void AttachHost(Panel hostPanel);
    void DetachHost(Panel hostPanel);
    bool TryClose(Control view);
    void ClearAll();
}
