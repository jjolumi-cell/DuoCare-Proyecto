using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Duocare.Services;
using Duocare.Views;
using Microsoft.Maui.Controls;
using Microsoft.Maui.Storage;
using System.IO;
using System;

namespace Duocare.ViewModels;

public partial class LoginViewModel : ObservableObject
{
    [ObservableProperty] private string email = string.Empty;
    [ObservableProperty] private string password = string.Empty;

    public IRelayCommand LoginCommand { get; }
    public IRelayCommand RegisterCommand { get; }
    public IRelayCommand ForgotPasswordCommand { get; }

    private readonly ApiServices _api = new ApiServices();

    public LoginViewModel()
    {
        LoginCommand = new RelayCommand(OnLogin);
        RegisterCommand = new RelayCommand(OnRegister);
        ForgotPasswordCommand = new RelayCommand(OnForgotPassword);
    }

    private async void OnLogin()
    {
        if (string.IsNullOrWhiteSpace(Email) || string.IsNullOrWhiteSpace(Password))
        {
            await Application.Current.MainPage.DisplayAlert(
                "Error", "Introduce email y contraseña", "OK");
            return;
        }

        try
        {
            var result = await _api.LoginAsync(
                new LoginRequest(Email.Trim(), Password)
            );

            var emailKey = result.Email.Trim().ToLowerInvariant();

            // ============================
            // GUARDAR DATOS DEL USUARIO
            // ============================
            Preferences.Set("CurrentUserEmail", emailKey);
            Preferences.Set("AuthToken", result.Token);

            Preferences.Set("UserName", result.FullName);
            Preferences.Set($"UserName_{emailKey}", result.FullName);

            Preferences.Set("ProfileCompleted", true);

            if (!string.IsNullOrWhiteSpace(result.ProfilePhotoBase64))
            {
                var photoPath = Path.Combine(
                    FileSystem.AppDataDirectory,
                    $"{emailKey}_profile.jpg"
                );

                File.WriteAllBytes(
                    photoPath,
                    Convert.FromBase64String(result.ProfilePhotoBase64)
                );

                Preferences.Set($"UserPhoto_{emailKey}", photoPath);
                Preferences.Set("CurrentUserPhotoPath", photoPath);
            }

            // ============================
            // SIEMPRE IR AL DASHBOARD
            // ============================
            Application.Current.MainPage = new AppShell();
            await Task.Delay(150);
            await Shell.Current.GoToAsync("//DashboardPage");
        }
        catch (Exception ex)
        {
            await Application.Current.MainPage.DisplayAlert(
                "Error", ex.Message, "OK");
        }
    }

    private async void OnRegister() =>
        await Application.Current.MainPage.Navigation.PushAsync(new RegisterPage());

    private async void OnForgotPassword() =>
        await Application.Current.MainPage.Navigation.PushAsync(new ForgotPasswordPage());
}
