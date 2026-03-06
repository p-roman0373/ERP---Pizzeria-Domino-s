namespace ERP.Pizzeria.Api.Models;

public class MovimientoInventario
{
    public int Id { get; set; }
    public DateTime Fecha { get; set; } = DateTime.UtcNow;

    public int IngredienteId { get; set; }
    public Ingrediente? Ingrediente { get; set; }

    public decimal Cantidad { get; set; } // negativa si es consumo
    public string Tipo { get; set; } = "CONSUMO"; // CONSUMO / AJUSTE / COMPRA
    public string Referencia { get; set; } = string.Empty; // ej: "Pedido #5"
}