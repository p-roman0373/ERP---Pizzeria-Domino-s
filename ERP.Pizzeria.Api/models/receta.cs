namespace ERP.Pizzeria.Api.Models;

public class Receta
{
    public int Id { get; set; }
    public string NombrePizza { get; set; } = string.Empty;

    public List<RecetaIngrediente> Ingredientes { get; set; } = new();
}
