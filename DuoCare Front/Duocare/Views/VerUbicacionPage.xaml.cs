using Mapsui;
using Mapsui.Projections;
using Mapsui.Tiling;
using Mapsui.UI.Maui;
using Microsoft.Maui.Controls;

namespace Duocare.Views;

[QueryProperty(nameof(Latitude), "lat")]
[QueryProperty(nameof(Longitude), "lon")]
[QueryProperty(nameof(Address), "address")]
public partial class VerUbicacionPage : ContentPage
{
    public double Latitude { get; set; }
    public double Longitude { get; set; }
    public string Address { get; set; } = "";

    public VerUbicacionPage()
    {
        InitializeComponent();
    }

    protected override void OnAppearing()
    {
        base.OnAppearing();
        LoadMap();
    }

    private void LoadMap()
    {
        if (Map?.Map == null)
            return;

        //  Mostrar direccion
        AddressLabel.Text = Address;

        // Cargar OpenStreetMap
        Map.Map?.Layers.Clear();
        Map.Map?.Layers.Add(OpenStreetMap.CreateTileLayer());

        //Convertir lat/lon a coordenadas del mapa
        var sm = SphericalMercator.FromLonLat(Longitude, Latitude);
        var point = new MPoint(sm.x, sm.y);

        // Crear pin
        var pin = new Pin(Map)
        {
            Position = new Position(Latitude, Longitude),
            Label = "Ubicación",
            Address = Address,
            Type = PinType.Pin,
            Scale = 1.2f
        };

        Map.Pins.Clear();
        Map.Pins.Add(pin);
        pin.ShowCallout();

        // Centrar mapa
        Map.Map.Navigator.CenterOnAndZoomTo(point, 50);
    }
}
