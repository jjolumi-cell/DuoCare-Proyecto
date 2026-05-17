using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Duocare.Services;
using Duocare.Views;
using Microsoft.Maui.Controls;
using Microsoft.Maui.Storage;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Text.Json;
using Duocare.Models;

namespace Duocare.ViewModels;

public partial class PetFormViewModel : ObservableObject
{
    [ObservableProperty] private string petName;
    [ObservableProperty] private string species;
    [ObservableProperty] private string breed;
    [ObservableProperty] private string age;
    [ObservableProperty] private string allergies;
    [ObservableProperty] private string medication;

    public ObservableCollection<string> SpeciesList { get; } = new()
    {
        "Perro","Gato","Conejo","Hámster","Pájaro","Tortuga","Pez","Hurón","Caballo","Otro"
    };

    public ObservableCollection<string> Breeds { get; } = new();

    private readonly Dictionary<string, List<string>> _breedsBySpecies = new()
    {
        { "Perro", new() { "Labrador","Pastor Alemán","Bulldog","Chihuahua","Golden Retriever","Pug","Beagle","Dálmata","Border Collie" } },
        { "Gato", new() { "Persa","Siamés","Maine Coon","Bengalí","Sphynx","British Shorthair","Ragdoll" } },
        { "Conejo", new() { "Enano","Belier","Rex","Gigante de Flandes" } },
        { "Hámster", new() { "Sirio","Ruso","Roborowski","Chino" } },
        { "Pájaro", new() { "Periquito","Canario","Agapornis","Cacatúa" } },
        { "Pez", new() { "Betta","Goldfish","Guppy","Molly","Tetra" } },
        { "Tortuga", new() { "Rusa","Mora","Orejas Rojas","Mediterránea" } },
        { "Hurón", new() { "Standard","Angora" } },
        { "Caballo", new() { "Árabe","Pura Sangre","Andaluz","Frisón" } },
        { "Otro", new() { "Especie no listada" } }
    };

    public IRelayCommand SaveCommand { get; }
    public IRelayCommand AddPetCommand { get; }
    public IRelayCommand RemovePetCommand { get; }

    private readonly ApiServices _api = new ApiServices();

    public PetFormViewModel()
    {
        SaveCommand = new RelayCommand(OnSave);
        AddPetCommand = new RelayCommand(OnAddPet);
        RemovePetCommand = new RelayCommand(OnRemovePet);

        Species = "Perro";
        LoadBreeds("Perro");
    }

    partial void OnSpeciesChanged(string value)
    {
        if (!string.IsNullOrWhiteSpace(value))
        {
            LoadBreeds(value);
            Breed = null;
        }
    }

    private void LoadBreeds(string species)
    {
        Breeds.Clear();
        if (_breedsBySpecies.TryGetValue(species, out var list))
            foreach (var b in list) Breeds.Add(b);
    }

    private async void OnSave()
    {
        try
        {
            if (string.IsNullOrWhiteSpace(PetName))
            {
                await Application.Current.MainPage.DisplayAlert("Error", "Introduce el nombre de la mascota.", "OK");
                return;
            }

            var medicalData =
                $"Especie: {Species ?? ""}\n" +
                $"Raza: {Breed ?? ""}\n" +
                $"Edad: {Age ?? ""}\n" +
                $"Alergias: {Allergies ?? ""}";

            var extraDataObj = new
            {
                species = Species ?? "",
                breed = Breed ?? "",
                age = Age ?? "",
                allergies = Allergies ?? ""
            };

            var extraDataJson = JsonSerializer.Serialize(extraDataObj);

            var dto = new RecordCreateRequest(
                Name: PetName.Trim(),
                Type: "Mascota",   
                Medication: Medication ?? "",
                MedicalData: medicalData,
                Notes: "",
                ExtraDataJson: extraDataJson
            );

            await _api.CreateRecordAsync(dto);

            // GUARDAR N LA LISTA DE FICHAS 
            var email = Preferences.Get("CurrentUserEmail", "");

            // 1. Cargar lista existente
            var json = Preferences.Get($"Fichas_{email}", "[]");
            var lista = JsonSerializer.Deserialize<List<FichaModel>>(json) ?? new List<FichaModel>();

            // 2. Crear ficha nueva (manteniendo ID si es edición)
            var ficha = new FichaModel
            {
                Id = Preferences.Get("FichaEnEdicionId", Guid.NewGuid().ToString()),
                Tipo = "Mascota",   
                Datos = new Dictionary<string, string>
                {
                    { "Nombre", PetName },
                    { "Especie", Species },
                    { "Raza", Breed },
                    { "Edad", Age },
                    { "Alergias", Allergies },
                    { "Medicación", Medication }
                }
            };

            // EDICIÓN REAL (REEMPLAZAR, NO DUPLICAR) 
            var editId = Preferences.Get("FichaEnEdicionId", null);

            if (editId != null)
            {
                var index = lista.FindIndex(f => f.Id == editId);

                if (index != -1)
                {
                    lista[index] = ficha; // reemplazar
                }

                Preferences.Remove("FichaEnEdicion");
                Preferences.Remove("FichaEnEdicionId");
            }
            else
            {
                lista.Add(ficha); // nueva ficha
            }

            // 4. Guardar lista actualizada
            Preferences.Set($"Fichas_{email}", JsonSerializer.Serialize(lista));

            Preferences.Set("ProfileCompleted", true);

            await Application.Current.MainPage.DisplayAlert("Guardado", "Ficha de mascota guardada correctamente", "OK");

            await Shell.Current.GoToAsync("//DashboardPage");
        }
        catch (Exception ex)
        {
            await Application.Current.MainPage.DisplayAlert("Error", ex.Message, "OK");
        }
    }

    private void OnAddPet()
    {
        PetName = string.Empty;
        Species = "Perro";
        LoadBreeds("Perro");
        Breed = null;
        Age = string.Empty;
        Allergies = string.Empty;
        Medication = string.Empty;
    }

    private async void OnRemovePet()
    {
        if (Shell.Current != null)
            await Shell.Current.GoToAsync("..");
    }
}
