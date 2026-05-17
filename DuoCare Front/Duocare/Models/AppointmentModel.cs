namespace Duocare.Models;

public class AppointmentModel
{
    public int Id { get; set; }
    public DateTime Date { get; set; }

    public double Latitude { get; set; }
    public double Longitude { get; set; }

    public string Address { get; set; } = string.Empty;

    public string DisplayDate => Date.ToString("dddd, d MMMM HH:mm");
    public string LocationText => Address;
}
