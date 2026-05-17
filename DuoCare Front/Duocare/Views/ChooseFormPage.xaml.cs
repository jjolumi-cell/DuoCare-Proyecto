using Duocare.ViewModels;

namespace Duocare.Views;

public partial class ChooseFormPage : ContentPage
{
    public ChooseFormPage()
    {
        InitializeComponent();
        BindingContext = new ChooseFormViewModel();
    }
}
