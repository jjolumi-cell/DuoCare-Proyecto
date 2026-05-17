using Duocare.Models;
using Duocare.Services;

namespace Duocare.Views;

[QueryProperty(nameof(Appointment), "Appointment")]
public partial class AppointmentDetailsPage : ContentPage
{
    public AppointmentResponse Appointment { get; set; }

    public AppointmentDetailsPage()
    {
        InitializeComponent();
        BindingContext = this;
    }
}
