using System.Text.Json.Serialization;

namespace ERP.Pizzeria.Api.Models;

public class PedidoDetalle
{
    public int Id { get; set; }

    public int PedidoId { get; set; }

    [JsonIgnore]
    public Pedido? Pedido { get; set; }

    public int RecetaId { get; set; }
    public Receta? Receta { get; set; }

    public int Cantidad { get; set; } // cuántas pizzas de esa receta
    public decimal PrecioUnitario { get; set; }
    public decimal TotalLinea { get; set; }
}