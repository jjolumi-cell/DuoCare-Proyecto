using Microsoft.Maui.Controls;
using Microsoft.Maui.Storage;

namespace Duocare.Views;

public partial class FichaPage : ContentPage
{
    public FichaPage()
    {
        InitializeComponent();
    }

    protected override void OnAppearing()
    {
        base.OnAppearing();

        var email = Preferences.Get("CurrentUserEmail", "");
        var tipo = Preferences.Get($"FichaTipo_{email}", "");

        // Ocultar todo
        ChildSection.IsVisible = false;
        PetSection.IsVisible = false;

        // ============================
        // FICHA DE NIÑO
        // ============================
        if (tipo == "Child")
        {
            ChildSection.IsVisible = true;

            ChildNameLabel.Text = Preferences.Get($"ChildNombre_{email}", "—");
            ChildAgeLabel.Text = Preferences.Get($"ChildEdad_{email}", "—");
            ChildAllergiesLabel.Text = Preferences.Get($"ChildAlergias_{email}", "—");
            ChildConditionsLabel.Text = Preferences.Get($"ChildCondiciones_{email}", "—");
            ChildMedicationLabel.Text = Preferences.Get($"ChildMedicacion_{email}", "—");
        }

        // ============================
        // FICHA DE MASCOTA
        // ============================
        else if (tipo == "Pet")
        {
            PetSection.IsVisible = true;

            PetNameLabel.Text = Preferences.Get($"PetNombre_{email}", "—");
            PetSpeciesLabel.Text = Preferences.Get($"PetEspecie_{email}", "—");
            PetBreedLabel.Text = Preferences.Get($"PetRaza_{email}", "—");
            PetAgeLabel.Text = Preferences.Get($"PetEdad_{email}", "—");
            PetAllergiesLabel.Text = Preferences.Get($"PetAlergias_{email}", "—");
            PetMedicationLabel.Text = Preferences.Get($"PetMedicacion_{email}", "—");
        }
    }
}
