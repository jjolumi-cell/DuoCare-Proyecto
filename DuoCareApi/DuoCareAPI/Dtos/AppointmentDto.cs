namespace DuoCareAPI.Dtos
{
    public class AppointmentDto
    {
        public string ReceiverId { get; set; } = string.Empty;
        public DateTime Date { get; set; }
        public double Latitude { get; set; }
        public double Longitude { get; set; }

        // Calle / dirección completa desde el frontend
        public string Address { get; set; } = string.Empty;

        // NUEVO (opcional): "Entrega" o "Devolucion"
        public string? Kind { get; set; }
    }
}