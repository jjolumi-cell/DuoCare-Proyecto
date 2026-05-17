using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Duocare.Services;
using Duocare.Models;
using System.Collections.ObjectModel;
using System.Windows.Input;

namespace Duocare.ViewModels;

public partial class VerCitasViewModel : ObservableObject
{
    private readonly ApiServices _api;

    [ObservableProperty]
    private bool isBusy;

    public ObservableCollection<AppointmentModel> Appointments { get; } = new();

    public ICommand RefreshCommand { get; }
    public ICommand OpenMapCommand { get; }
    public ICommand DeleteCommand { get; }

    // NECESARIO PARA XAML
    public VerCitasViewModel() : this(new ApiServices())
    {
    }

    public VerCitasViewModel(ApiServices api)
    {
        _api = api;

        RefreshCommand = new Command(async () => await LoadAppointmentsAsync());
        OpenMapCommand = new Command<AppointmentModel>(async a => await OpenMapAsync(a));
        DeleteCommand = new Command<AppointmentModel>(async a => await DeleteAsync(a));
    }

    public async Task LoadAppointmentsAsync()
    {
        if (IsBusy) return;
        IsBusy = true;

        try
        {
            var result = await _api.GetMyAppointmentsAsync();

            Appointments.Clear();

            if (result.Data != null)
            {
                foreach (var a in result.Data)
                {
                    Appointments.Add(new AppointmentModel
                    {
                        Id = a.Id,
                        Date = a.Date,
                        Latitude = a.Latitude,
                        Longitude = a.Longitude,
                        Address = a.Address
                    });
                }
            }
        }
        finally
        {
            IsBusy = false;
        }
    }

    private async Task OpenMapAsync(AppointmentModel appt)
    {
        if (appt == null) return;

        await Shell.Current.GoToAsync(
            $"verubicacion?lat={appt.Latitude}&lon={appt.Longitude}&address={Uri.EscapeDataString(appt.Address)}");
    }

    private async Task DeleteAsync(AppointmentModel appt)
    {
        if (appt == null) return;

        var confirm = await App.Current.MainPage.DisplayAlert(
            "Eliminar cita",
            "¿Seguro que quieres eliminar esta cita?",
            "Sí",
            "No");

        if (!confirm) return;

        await _api.DeleteAppointmentAsync(appt.Id);
        Appointments.Remove(appt);


    }
}
