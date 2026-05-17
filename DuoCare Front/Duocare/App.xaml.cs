
using Duocare.Views;

namespace Duocare;

public partial class App : Application
{
    public App()
    {
        InitializeComponent();

        // La app SIEMPRE empieza en LoginPage
        MainPage = new NavigationPage(new LoginPage());
    }
}
