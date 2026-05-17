using Duocare.ViewModels;

namespace Duocare.Views;

public partial class FichaListPage : ContentPage
{
    private readonly FichaListViewModel _vm;

    public FichaListPage()
    {
        InitializeComponent();
        _vm = new FichaListViewModel();
        BindingContext = _vm;
    }

    protected override void OnAppearing()
    {
        base.OnAppearing();
        _vm.CargarFichas();
    }
}
