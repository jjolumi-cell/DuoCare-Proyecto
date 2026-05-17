namespace DuoCareAPI.Dtos
{
    public class AppointmentPairResponseDto
    {
        public AppointmentResponseDto First { get; set; } = new();
        public AppointmentResponseDto Return { get; set; } = new();
    }
}