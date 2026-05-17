using Duocare.ViewModels;
using Mapsui;
using Mapsui.Projections;
using Mapsui.Tiling;
using Mapsui.UI.Maui;
using Microsoft.Maui.Devices.Sensors;

namespace Duocare.Views;

public partial class SetupReturnPage : ContentPage
{
    private Pin? _currentPin;

    public SetupReturnPage()
    {
        InitializeComponent();

        Map.Map?.Layers.Add(OpenStreetMap.CreateTileLayer());

        Map.Info += async (_, e) =>
        {
            if (e.WorldPosition == null || Map.Map == null)
                return;

            var lonLat = SphericalMercator.ToLonLat(e.WorldPosition.X, e.WorldPosition.Y);

            if (_currentPin != null)
            {
                Map.Pins.Remove(_currentPin);
                _currentPin = null;
            }

            _currentPin = new Pin(Map)
            {
                Position = new Position(lonLat.lat, lonLat.lon),
                Label = "Devolución",
                Address = "Buscando dirección…",
                Type = PinType.Pin,
                Scale = 1.0f
            };

            Map.Pins.Add(_currentPin);
            _currentPin.ShowCallout();

            if (BindingContext is SetupReturnViewModel vm)
            {
                await vm.SetSelectedLocationAsync(lonLat.lat, lonLat.lon);

                _currentPin.Address = vm.SelectedLocationText;
                _currentPin.ShowCallout();
            }
        };

        _ = CenterOnUserAsync();
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();

        if (BindingContext is SetupReturnViewModel vm)
            await vm.LoadAsync();
    }

    private async Task CenterOnUserAsync()
    {
        try
        {
            var loc = await Geolocation.Default.GetLastKnownLocationAsync();
            loc ??= await Geolocation.Default.GetLocationAsync();
            if (loc == null) return;

            var sm = SphericalMercator.FromLonLat(loc.Longitude, loc.Latitude);

            Map.Map?.Navigator?.CenterOnAndZoomTo(
                new MPoint(sm.x, sm.y),
                50);
        }
        catch
        {
            // puede fallar si no hay permisos o en emulador
        }
    }
}