using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Duocare.Services;
using Microsoft.Maui.Controls;

namespace Duocare.ViewModels;

public partial class ResetPasswordViewModel : ObservableObject
{
    [ObservableProperty]
    private string email;

    private readonly ApiServices _api = new ApiServices();

    [RelayCommand]
    private async Task SendResetEmailAsync()
    {
        if (string.IsNullOrWhiteSpace(Email))
        {
            await Application.Current.MainPage.DisplayAlert("Error", "Introduce tu correo.", "OK");
            return;
        }

        try
        {
            // METODO CORRECTO
            await _api.ForgotPasswordAsync(Email);

            await Application.Current.MainPage.DisplayAlert(
                "Correo enviado",
                "Si el correo existe, recibirás un enlace para restablecer tu contraseña.",
                "OK"
            );

            await Shell.Current.GoToAsync("//LoginPage");
        }
        catch (Exception ex)
        {
            await Application.Current.MainPage.DisplayAlert("Error", ex.Message, "OK");
        }
    }
}
