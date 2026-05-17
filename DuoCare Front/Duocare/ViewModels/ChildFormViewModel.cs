using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Duocare.Services;
using Duocare.Views;
using Microsoft.Maui.Controls;
using Microsoft.Maui.Storage;
using System;
using System.Collections.ObjectModel;
using System.Text.Json;
using System.Collections.Generic;
using Duocare.Models;

namespace Duocare.ViewModels;

public partial class ChildFormViewModel : ObservableObject
{
    [ObservableProperty] private string childName;
    [ObservableProperty] private string age;
    [ObservableProperty] private string allergies;
    [ObservableProperty] private string conditions;
    [ObservableProperty] private string medication;

    public ObservableCollection<string> AgeList { get; } = new()
    {
        "0 años","1 año","2 años","3 años","4 años","5 años",
        "6 años","7 años","8 años","9 años","10 años",
        "11 años","12 años","13 años","14 años","15 años","16 años"
    };

    public IRelayCommand SaveCommand { get; }
    public IRelayCommand AddChildCommand { get; }
    public IRelayCommand RemoveChildCommand { get; }

    private readonly ApiServices _api = new ApiServices();

    public ChildFormViewModel()
    {
        SaveCommand = new RelayCommand(OnSave);
        AddChildCommand = new RelayCommand(OnAddChild);
        RemoveChildCommand = new RelayCommand(OnRemoveChild);

        Age = "0 años";
    }

    private async void OnSave()
    {
        try
        {
            if (string.IsNullOrWhiteSpace(ChildName))
            {
                await Application.Current.MainPage.DisplayAlert("Error", "Introduce el nombre del niño.", "OK");
                return;
            }

            var medicalData =
                $"Edad: {Age ?? ""}\n" +
                $"Alergias: {Allergies ?? ""}\n" +
                $"Condiciones: {Conditions ?? ""}";

            var extraDataJson = JsonSerializer.Serialize(new
            {
                age = Age ?? "",
                allergies = Allergies ?? "",
                conditions = Conditions ?? ""
            });

            var dto = new RecordCreateRequest(
                Name: ChildName.Trim(),
                Type: "Niño",   
                Medication: Medication ?? "",
                MedicalData: medicalData,
                Notes: "",
                ExtraDataJson: extraDataJson
            );

            await _api.CreateRecordAsync(dto);

            //  GUARDAR EN LA LISTA DE FICHAS 
            var email = Preferences.Get("CurrentUserEmail", "");

            // 1. Cargar lista existente
            var json = Preferences.Get($"Fichas_{email}", "[]");
            var lista = JsonSerializer.Deserialize<List<FichaModel>>(json) ?? new List<FichaModel>();

            // 2. Crear ficha nueva (manteniendo ID si es edición)
            var ficha = new FichaModel
            {
                Id = Preferences.Get("FichaEnEdicionId", Guid.NewGuid().ToString()),
                Tipo = "Niño",   
                Datos = new Dictionary<string, string>
                {
                    { "Nombre", ChildName },
                    { "Edad", Age },
                    { "Alergias", Allergies },
                    { "Condiciones", Conditions },
                    { "Medicación", Medication }
                }
            };

            // EDICION REAL (REEMPLAZAR, NO DUPLICAR) 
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

            // Marca de perfil completado
            Preferences.Set("ProfileCompleted", true);

            await Application.Current.MainPage.DisplayAlert("Guardado", "Ficha del niño guardada correctamente", "OK");

            await Shell.Current.GoToAsync("//DashboardPage");
        }
        catch (Exception ex)
        {
            await Application.Current.MainPage.DisplayAlert("Error", ex.Message, "OK");
        }
    }

    private async void OnAddChild()
    {
        if (Shell.Current != null)
            await Shell.Current.GoToAsync(nameof(ChildFormPage));
    }

    private async void OnRemoveChild()
    {
        if (Shell.Current != null)
            await Shell.Current.GoToAsync("..");
    }
}
