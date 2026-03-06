using System.Text.Json.Serialization;

namespace ERP.Pizzeria.Api.Models;

public class RecetaIngrediente
{
    public int Id { get; set; }

    public int RecetaId { get; set; }

    [JsonIgnore]
    public Receta? Receta { get; set; }

    public int IngredienteId { get; set; }
    public Ingrediente? Ingrediente { get; set; }

    public decimal Cantidad { get; set; }
}