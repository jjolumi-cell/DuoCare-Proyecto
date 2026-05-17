using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.Maui.Storage;
using System.Collections.ObjectModel;
using System.Text.Json;
using Duocare.Models;
using System.Collections.Generic;

namespace Duocare.ViewModels;

public partial class FichaListViewModel : ObservableObject
{
    [ObservableProperty]
    private ObservableCollection<FichaModel> fichas = new();

    public IRelayCommand<FichaModel> EliminarFichaCommand { get; }

    public IRelayCommand<FichaModel> EditarFichaCommand { get; }

    public FichaListViewModel()
    {
        EliminarFichaCommand = new RelayCommand<FichaModel>(EliminarFicha);
        EditarFichaCommand = new RelayCommand<FichaModel>(EditarFicha);
    }

    public void CargarFichas()
    {
        var email = Preferences.Get("CurrentUserEmail", "");
        var json = Preferences.Get($"Fichas_{email}", "[]");

        var lista = JsonSerializer.Deserialize<List<FichaModel>>(json)
                    ?? new List<FichaModel>();

        Fichas = new ObservableCollection<FichaModel>(lista);
    }

    private void EliminarFicha(FichaModel ficha)
    {
        if (ficha == null) return;

        Fichas.Remove(ficha);

        var email = Preferences.Get("CurrentUserEmail", "");
        Preferences.Set($"Fichas_{email}", JsonSerializer.Serialize(Fichas));
    }

    private async void EditarFicha(FichaModel ficha)
    {
        if (ficha == null) return;

        // Guardar ficha en edición
        Preferences.Set("FichaEnEdicion", JsonSerializer.Serialize(ficha));
        Preferences.Set("FichaEnEdicionId", ficha.Id);

        //  TIPOS EN ESPAÑOL 
        if (ficha.Tipo == "Niño")
            await Shell.Current.GoToAsync("//ChildFormPage");

        else if (ficha.Tipo == "Mascota")
            await Shell.Current.GoToAsync("//PetFormPage");

        else if (ficha.Tipo == "Ambos")
            await Shell.Current.GoToAsync("//CombinedFormPage");
    }
}
