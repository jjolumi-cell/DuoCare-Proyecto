using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Duocare.Views;
using Microsoft.Maui.Storage;

namespace Duocare.ViewModels;

public partial class SettingsViewModel : ObservableObject
{
    [ObservableProperty]
    private bool notificationsEnabled;

    public SettingsViewModel()
    {
        var email = Preferences.Get("CurrentUserEmail", "").Trim().ToLowerInvariant();
        var notifKey = $"UserNotifications_{email}";
        NotificationsEnabled = Preferences.Get(notifKey, true);
    }

    partial void OnNotificationsEnabledChanged(bool value)
    {
        var email = Preferences.Get("CurrentUserEmail", "").Trim().ToLowerInvariant();
        var notifKey = $"UserNotifications_{email}";
        Preferences.Set(notifKey, value);
    }

    // NAVEGACIO ABSOLUTA
    [RelayCommand]
    private async Task ChangePassword()
        => await Shell.Current.GoToAsync("///ChangePasswordPage");

    [RelayCommand]
    private async Task ChangeName()
        => await Shell.Current.GoToAsync("///ChangeNamePage");

    [RelayCommand]
    private async Task ChangeProfilePhoto()
        => await Shell.Current.GoToAsync("///ChangePhotoPage");
}
