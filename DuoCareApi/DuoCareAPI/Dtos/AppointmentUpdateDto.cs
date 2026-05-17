namespace DuoCareAPI.Dtos
{
    public class AppointmentUpdateDto
    {
        public DateTime Date { get; set; }
        public double Latitude { get; set; }
        public double Longitude { get; set; }
        public string Address { get; set; } = string.Empty;
    }
}