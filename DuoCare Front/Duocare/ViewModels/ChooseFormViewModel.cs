using CommunityToolkit.Mvvm.Input;
using Microsoft.Maui.Storage;

namespace Duocare.ViewModels;

public partial class ChooseFormViewModel
{
    public IRelayCommand OpenChildFormCommand { get; }
    public IRelayCommand OpenPetFormCommand { get; }
    public IRelayCommand OpenCombinedFormCommand { get; }

    public ChooseFormViewModel()
    {
        OpenChildFormCommand = new RelayCommand(OpenChildForm);
        OpenPetFormCommand = new RelayCommand(OpenPetForm);
        OpenCombinedFormCommand = new RelayCommand(OpenCombinedForm);
    }

    private async void OpenChildForm()
    {
        var email = Preferences.Get("CurrentUserEmail", "");
        Preferences.Set($"FichaTipo_{email}", "Niño");   
        await Shell.Current.GoToAsync("//ChildFormPage");
    }

    private async void OpenPetForm()
    {
        var email = Preferences.Get("CurrentUserEmail", "");
        Preferences.Set($"FichaTipo_{email}", "Mascota");  
        await Shell.Current.GoToAsync("//PetFormPage");
    }

    private async void OpenCombinedForm()
    {
        var email = Preferences.Get("CurrentUserEmail", "");
        Preferences.Set($"FichaTipo_{email}", "Ambos");   
        await Shell.Current.GoToAsync("//CombinedFormPage");
    }
}
