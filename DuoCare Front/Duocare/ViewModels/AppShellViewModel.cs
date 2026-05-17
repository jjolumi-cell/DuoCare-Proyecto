using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Duocare.Views;
using Microsoft.Maui.Controls;
using Microsoft.Maui.Storage;
using System.IO;
using CommunityToolkit.Mvvm.Messaging;
using Duocare.Messages;
using System.Threading.Tasks;
using System;

namespace Duocare.ViewModels;

public partial class AppShellViewModel : ObservableObject
{
    [ObservableProperty] private string userName;
    [ObservableProperty] private ImageSource userPhoto;

    public IRelayCommand GoToDashboardCommand { get; }
    public IRelayCommand GoToAboutCommand { get; }
    public IRelayCommand GoToSettingsCommand { get; }
    public IRelayCommand LogoutCommand { get; }
    public IRelayCommand OpenFichaCommand { get; }

    public AppShellViewModel()
    {
        var email = Preferences.Get("CurrentUserEmail", "").Trim().ToLowerInvariant();
        var storedUserName = Preferences.Get("UserName", "").Trim();

        UserName = !string.IsNullOrWhiteSpace(storedUserName)
            ? FormatName(storedUserName)
            : "Usuario";

        var photoPath = !string.IsNullOrWhiteSpace(email)
            ? Preferences.Get($"UserPhoto_{email}", "")
            : "";

        UserPhoto = (!string.IsNullOrWhiteSpace(photoPath) && File.Exists(photoPath))
            ? ImageSource.FromFile(photoPath)
            : "default_avatar.png";

        GoToDashboardCommand = new RelayCommand(OnGoToDashboard);
        GoToAboutCommand = new RelayCommand(OnGoToAbout);
        GoToSettingsCommand = new RelayCommand(OnGoToSettings);
        LogoutCommand = new RelayCommand(OnLogout);
        OpenFichaCommand = new RelayCommand(OpenFicha);

        WeakReferenceMessenger.Default.Register<UserPhotoChangedMessage>(this, (_, m) =>
        {
            UserPhoto = (!string.IsNullOrWhiteSpace(m.Value) && File.Exists(m.Value))
                ? ImageSource.FromFile(m.Value)
                : "default_avatar.png";
        });

        WeakReferenceMessenger.Default.Register<UserNameChangedMessage>(this, (_, m) =>
        {
            if (!string.IsNullOrWhiteSpace(m.Value))
                UserName = FormatName(m.Value);
        });
    }

    private async void OpenFicha()
    {
        var email = Preferences.Get("CurrentUserEmail", "");
        var ficha = Preferences.Get($"FichaCompletada_{email}", false);

        if (!ficha)
            await Shell.Current.GoToAsync("//ChooseFormPage");
        else
            await Shell.Current.GoToAsync("//FichaPage");
    }

    private async void OnGoToDashboard() =>
        await Shell.Current.GoToAsync("//DashboardPage");

    private async void OnGoToAbout() =>
        await Shell.Current.GoToAsync("//AboutPage");

    private async void OnGoToSettings() =>
        await Shell.Current.GoToAsync("///SettingsPage");

    private async void OnLogout()
    {
        Preferences.Remove("CurrentUserEmail");
        Preferences.Remove("AuthToken");
        Preferences.Remove("UserName");

        Application.Current.MainPage = new NavigationPage(new LoginPage());
        await Task.CompletedTask;
    }

    private string FormatName(string input)
    {
        if (string.IsNullOrWhiteSpace(input)) return "Usuario";

        input = input.Replace(".", " ")
                     .Replace("_", " ")
                     .Replace("-", " ");

        var words = input.Split(' ', StringSplitOptions.RemoveEmptyEntries);

        for (int i = 0; i < words.Length; i++)
            words[i] = char.ToUpper(words[i][0]) + words[i][1..].ToLower();

        return string.Join(" ", words);
    }
}
