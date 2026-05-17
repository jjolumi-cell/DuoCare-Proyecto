using Duocare.ViewModels;

namespace Duocare.Views;

public partial class VerCitasPage : ContentPage
{
    private readonly VerCitasViewModel _vm;

    public VerCitasPage()
    {
        InitializeComponent();
        _vm = BindingContext as VerCitasViewModel;
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();

        if (_vm != null)
            await _vm.LoadAppointmentsAsync();
    }
}
