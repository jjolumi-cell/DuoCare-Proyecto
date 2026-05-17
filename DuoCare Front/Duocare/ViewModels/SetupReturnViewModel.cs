using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Duocare.Services;
using System.Globalization;
using System.Net.Http;
using System.Net.Http.Json;
using System.Text.Json.Serialization;

namespace Duocare.ViewModels;

[QueryProperty(nameof(ReturnId), "returnId")]
[QueryProperty(nameof(OtherEmail), "otherEmail")]
[QueryProperty(nameof(MyEmail), "myEmail")]
public partial class SetupReturnViewModel : ObservableObject
{
    private readonly ApiServices _api = new();

    [ObservableProperty] private int returnId;
    [ObservableProperty] private string otherEmail = "";
    [ObservableProperty] private string myEmail = "";

    [ObservableProperty] private DateTime date = DateTime.Today.AddDays(7);
    [ObservableProperty] private TimeSpan time = new(18, 0, 0);

    [ObservableProperty] private string selectedLocationText = "Toca el mapa para elegir ubicación";
    [ObservableProperty] private bool hasSelectedLocation;

    public double? SelectedLat { get; private set; }
    public double? SelectedLon { get; private set; }

    private bool _loaded;

    public async Task LoadAsync()
    {
        if (_loaded) return;
        _loaded = true;

        if (ReturnId <= 0) return;

        try
        {
            var appt = await _api.GetAppointmentByIdAsync(ReturnId);

            Date = appt.Date.Date;
            Time = appt.Date.TimeOfDay;

            SelectedLat = appt.Latitude;
            SelectedLon = appt.Longitude;
            HasSelectedLocation = true;

            SelectedLocationText = string.IsNullOrWhiteSpace(appt.Address)
                ? "Toca el mapa para elegir ubicación"
                : appt.Address;
        }
        catch
        {
            // si falla, se queda con valores por defecto
        }
    }

    public async Task SetSelectedLocationAsync(double lat, double lon)
    {
        SelectedLat = lat;
        SelectedLon = lon;
        HasSelectedLocation = true;

        SelectedLocationText = "Buscando dirección…";

        try
        {
            using var http = new HttpClient();

            http.DefaultRequestHeaders.UserAgent.ParseAdd(
                "DuocareApp/1.0 (contact: prueba@duocare.app)"
            );

            var latStr = lat.ToString(CultureInfo.InvariantCulture);
            var lonStr = lon.ToString(CultureInfo.InvariantCulture);

            //  IMPORTANTE: aquí es & y no &amp;
            var url =
                $"https://nominatim.openstreetmap.org/reverse" +
                $"?lat={latStr}&lon={lonStr}&format=json&addressdetails=1";

            var resp = await http.GetAsync(url);

            if (!resp.IsSuccessStatusCode)
            {
                SelectedLocationText = $"Dirección no encontrada\n({lat:F5}, {lon:F5})";
                return;
            }

            var result = await resp.Content.ReadFromJsonAsync<NominatimResult>();

            SelectedLocationText = (result != null && !string.IsNullOrWhiteSpace(result.DisplayName))
                ? $"{result.DisplayName}\n({lat:F5}, {lon:F5})"
                : $"Dirección no encontrada\n({lat:F5}, {lon:F5})";
        }
        catch
        {
            SelectedLocationText = $"Dirección no encontrada\n({lat:F5}, {lon:F5})";
        }
    }

    [RelayCommand]
    private async Task Save()
    {
        if (ReturnId <= 0)
        {
            await Application.Current.MainPage.DisplayAlert("Error", "ReturnId inválido.", "OK");
            return;
        }

        if (!HasSelectedLocation || SelectedLat == null || SelectedLon == null)
        {
            await Application.Current.MainPage.DisplayAlert(
                "Falta ubicación",
                "Toca el mapa para seleccionar el lugar exacto.",
                "OK");
            return;
        }

        try
        {
            var when = Date.Date.Add(Time);
            var address = SelectedLocationText.Split('\n')[0];

            var updated = await _api.UpdateAppointmentAsync(
                ReturnId,
                new AppointmentUpdateRequest(
                    when,
                    SelectedLat.Value,
                    SelectedLon.Value,
                    address
                )
            );

            //  RECOMENDACION APLICADA (Por seguridad):
            // - Delay para evitar rate limit
            // - Enviar SOLO 1 correo por cita (solo al otro progenitor)
            if (!string.IsNullOrWhiteSpace(OtherEmail))
            {
                await Task.Delay(1000);
                await _api.SendAppointmentEmailAsync(OtherEmail, updated);
            }

            await Application.Current.MainPage.DisplayAlert(
                "OK",
                "Devolución guardada y correo enviado.",
                "OK");

            await Shell.Current.Navigation.PopToRootAsync();

            await Shell.Current.GoToAsync("//VerCitasPage");
        }
        catch (Exception ex)
        {
            await Application.Current.MainPage.DisplayAlert("Error", ex.Message, "OK");
        }
    }

    public class NominatimResult
    {
        [JsonPropertyName("display_name")]
        public string? DisplayName { get; set; }
    }
}