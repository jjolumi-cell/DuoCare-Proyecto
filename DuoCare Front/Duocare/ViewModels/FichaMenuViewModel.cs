using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Duocare.Views;
using Microsoft.Maui.Controls;
using Microsoft.Maui.Storage;
using System.Collections.Generic;
using System.Text.Json;

namespace Duocare.ViewModels;

public partial class FichaMenuViewModel : ObservableObject
{
    public IRelayCommand CrearFichaCommand { get; }
    public IRelayCommand VerFichaCommand { get; }

    public FichaMenuViewModel()
    {
        CrearFichaCommand = new RelayCommand(OnCrearFicha);
        VerFichaCommand = new RelayCommand(OnVerFicha);
    }

    private async void OnCrearFicha()
    {
        // RUTA ABSOLUTA FUNCIONA SIEMPRE DESDE FLYOUT
        await Shell.Current.GoToAsync($"//{nameof(ChooseFormPage)}");
    }

    private async void OnVerFicha()
    {
        var email = Preferences.Get("CurrentUserEmail", "");

        var json = Preferences.Get($"Fichas_{email}", "[]");

        if (string.IsNullOrWhiteSpace(json) || json == "[]")
        {
            await Application.Current.MainPage.DisplayAlert(
                "Sin fichas",
                "Aún no has creado ninguna ficha.",
                "OK");
            return;
        }

        // UTA ABSOLUTA OBLIGA A SHELL A NAVEGAR
        await Shell.Current.GoToAsync($"//{nameof(FichaListPage)}");
    }
}
