namespace Duocare.Models;

public class FichaModel
{
    public string Id { get; set; } = Guid.NewGuid().ToString();

    public string Tipo { get; set; }
    public Dictionary<string, string> Datos { get; set; }
}
