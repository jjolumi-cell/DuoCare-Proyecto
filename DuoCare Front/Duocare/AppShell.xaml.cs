using Duocare.ViewModels;
using Duocare.Views;
using Microsoft.Maui.ApplicationModel;
using Microsoft.Maui.Controls;
using Microsoft.Maui.Storage;

namespace Duocare;

public partial class AppShell : Shell
{
    private bool _redirectDone;

    public AppShell()
    {
        InitializeComponent();
        BindingContext = new AppShellViewModel();

        // AUTH
        Routing.RegisterRoute(nameof(LoginPage), typeof(LoginPage));
        Routing.RegisterRoute(nameof(RegisterPage), typeof(RegisterPage));
        Routing.RegisterRoute(nameof(ForgotPasswordPage), typeof(ForgotPasswordPage));
        Routing.RegisterRoute(nameof(ResetPasswordPage), typeof(ResetPasswordPage));
        Routing.RegisterRoute(nameof(ProfileSetupPage), typeof(ProfileSetupPage));
        Routing.RegisterRoute(nameof(DashboardPage), typeof(DashboardPage));

        // FORMULARIOS
        Routing.RegisterRoute(nameof(ChildFormPage), typeof(ChildFormPage));
        Routing.RegisterRoute(nameof(PetFormPage), typeof(PetFormPage));
        Routing.RegisterRoute(nameof(CombinedFormPage), typeof(CombinedFormPage));

        // FICHA
        Routing.RegisterRoute(nameof(FichaPage), typeof(FichaPage));
        Routing.RegisterRoute(nameof(FichaMenuPage), typeof(FichaMenuPage));
        Routing.RegisterRoute(nameof(FichaListPage), typeof(FichaListPage));

        // SELECCIÓN
        Routing.RegisterRoute(nameof(ChooseFormPage), typeof(ChooseFormPage));

        // EVENTOS
        Routing.RegisterRoute(nameof(EventDetailsPage), typeof(EventDetailsPage));
        Routing.RegisterRoute(nameof(CalendarEventPage), typeof(CalendarEventPage));

        // GENERALES
        Routing.RegisterRoute(nameof(AgreementsPage), typeof(AgreementsPage));
        Routing.RegisterRoute(nameof(CitasPage), typeof(CitasPage));
        Routing.RegisterRoute(nameof(AboutPage), typeof(AboutPage));

        // AJUSTES
        Routing.RegisterRoute(nameof(ChangePasswordPage), typeof(ChangePasswordPage));
        Routing.RegisterRoute(nameof(ChangeNamePage), typeof(ChangeNamePage));
        Routing.RegisterRoute(nameof(ChangePhotoPage), typeof(ChangePhotoPage));

        // CITAS
        Routing.RegisterRoute(nameof(AppointmentDetailsPage), typeof(AppointmentDetailsPage));
        Routing.RegisterRoute(nameof(VerCitasPage), typeof(VerCitasPage));
        Routing.RegisterRoute(nameof(VerUbicacionPage), typeof(VerUbicacionPage));

        // IMPORTANTE: NUEVA PAGINA PARA DEVOLUCION
        Routing.RegisterRoute(nameof(SetupReturnPage), typeof(SetupReturnPage));
        Routing.RegisterRoute("setupreturn", typeof(SetupReturnPage));

        // RUTA CORTA MAPA
        Routing.RegisterRoute("verubicacion", typeof(VerUbicacionPage));

        Navigated += OnFirstNavigated;
    }

    private void OnFirstNavigated(object? sender, ShellNavigatedEventArgs e)
    {
        if (_redirectDone)
            return;

        _redirectDone = true;

        MainThread.BeginInvokeOnMainThread(async () =>
        {
            await RedirectAsync();
        });
    }

    private async Task RedirectAsync()
    {
        var token = Preferences.Get("AuthToken", string.Empty);

        if (string.IsNullOrWhiteSpace(token))
        {
            await GoToAsync($"//{nameof(LoginPage)}");
            return;
        }

        var profileCompleted = Preferences.Get("ProfileCompleted", false);

        if (!profileCompleted)
        {
            await GoToAsync(nameof(ProfileSetupPage));
        }
        else
        {
            await GoToAsync($"//{nameof(DashboardPage)}");
        }
    }
}