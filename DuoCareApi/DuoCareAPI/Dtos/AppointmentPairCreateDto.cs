namespace DuoCareAPI.Dtos
{
    public class AppointmentPairCreateDto
    {
        public string ReceiverId { get; set; } = string.Empty;
        public DateTime Date { get; set; }
        public double Latitude { get; set; }
        public double Longitude { get; set; }
        public string Address { get; set; } = string.Empty;

        public int ReturnAfterDays { get; set; } = 7;
    }
}