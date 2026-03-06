namespace ERP.Pizzeria.Api.Models;

public class Pedido
{
    public int Id { get; set; }
    public DateTime Fecha { get; set; } = DateTime.UtcNow;

    public decimal Subtotal { get; set; }
    public decimal Descuento { get; set; }
    public decimal Total { get; set; }

    public string Estado { get; set; } = "Creado"; // Creado / Confirmado / Rechazado

    public List<PedidoDetalle> Detalles { get; set; } = new();
}