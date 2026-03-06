using ERP.Pizzeria.Api.Data;
using ERP.Pizzeria.Api.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace ERP.Pizzeria.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class RecetasController : ControllerBase
{
    private readonly ErpDbContext _db;

    public RecetasController(ErpDbContext db) => _db = db;

    // GET: /api/recetas
    [HttpGet]
    public async Task<ActionResult<List<Receta>>> GetAll()
    {
        var recetas = await _db.Recetas
            .Include(r => r.Ingredientes)
                .ThenInclude(ri => ri.Ingrediente)
            .AsNoTracking()
            .ToListAsync();

        return Ok(recetas);
    }

    // GET: /api/recetas/{id}
    [HttpGet("{id:int}")]
    public async Task<ActionResult<Receta>> GetById(int id)
    {
        var receta = await _db.Recetas
            .Include(r => r.Ingredientes)
                .ThenInclude(ri => ri.Ingrediente)
            .AsNoTracking()
            .FirstOrDefaultAsync(r => r.Id == id);

        if (receta is null) return NotFound("Receta no encontrada.");
        return Ok(receta);
    }

    // POST: /api/recetas
    // Body ejemplo:
    // {
    //   "nombrePizza": "Pepperoni",
    //   "ingredientes": [
    //     { "ingredienteId": 1, "cantidad": 200 },
    //     { "ingredienteId": 2, "cantidad": 50 }
    //   ]
    // }
    [HttpPost]
    public async Task<ActionResult<Receta>> Create([FromBody] RecetaCreateDto dto)
    {
        if (string.IsNullOrWhiteSpace(dto.NombrePizza))
            return BadRequest("NombrePizza es obligatorio.");

        if (dto.Ingredientes is null || dto.Ingredientes.Count == 0)
            return BadRequest("Debe asociar al menos un ingrediente.");

        // Validar duplicados
        if (dto.Ingredientes.Select(i => i.IngredienteId).Distinct().Count() != dto.Ingredientes.Count)
            return BadRequest("No repitas ingredientes en la receta.");

        // Validar cantidades
        if (dto.Ingredientes.Any(i => i.Cantidad <= 0))
            return BadRequest("Las cantidades de ingredientes deben ser mayores a 0.");

        // Validar que existan los ingredientes
        var ids = dto.Ingredientes.Select(i => i.IngredienteId).ToList();
        var existentes = await _db.Ingredientes
            .Where(x => ids.Contains(x.Id))
            .Select(x => x.Id)
            .ToListAsync();

        var faltantes = ids.Except(existentes).ToList();
        if (faltantes.Count > 0)
            return BadRequest($"Ingredientes no existen: {string.Join(", ", faltantes)}");

        var receta = new Receta
        {
            NombrePizza = dto.NombrePizza,
            Ingredientes = dto.Ingredientes.Select(i => new RecetaIngrediente
            {
                IngredienteId = i.IngredienteId,
                Cantidad = i.Cantidad
            }).ToList()
        };

        _db.Recetas.Add(receta);
        await _db.SaveChangesAsync();

        return CreatedAtAction(nameof(GetById), new { id = receta.Id }, receta);
    }

    // PUT: /api/recetas/{id}
    [HttpPut("{id:int}")]
    public async Task<IActionResult> Update(int id, [FromBody] RecetaCreateDto dto)
    {
        var receta = await _db.Recetas
            .Include(r => r.Ingredientes)
            .FirstOrDefaultAsync(r => r.Id == id);

        if (receta is null) return NotFound("Receta no encontrada.");

        if (string.IsNullOrWhiteSpace(dto.NombrePizza))
            return BadRequest("NombrePizza es obligatorio.");

        if (dto.Ingredientes is null || dto.Ingredientes.Count == 0)
            return BadRequest("Debe asociar al menos un ingrediente.");

        if (dto.Ingredientes.Select(i => i.IngredienteId).Distinct().Count() != dto.Ingredientes.Count)
            return BadRequest("No repitas ingredientes en la receta.");

        if (dto.Ingredientes.Any(i => i.Cantidad <= 0))
            return BadRequest("Las cantidades de ingredientes deben ser mayores a 0.");

        // Validar ingredientes existentes
        var ids = dto.Ingredientes.Select(i => i.IngredienteId).ToList();
        var existentes = await _db.Ingredientes
            .Where(x => ids.Contains(x.Id))
            .Select(x => x.Id)
            .ToListAsync();

        var faltantes = ids.Except(existentes).ToList();
        if (faltantes.Count > 0)
            return BadRequest($"Ingredientes no existen: {string.Join(", ", faltantes)}");

        receta.NombrePizza = dto.NombrePizza;

        // Reemplazar lista (simple y claro para la U)
        receta.Ingredientes.Clear();
        foreach (var item in dto.Ingredientes)
        {
            receta.Ingredientes.Add(new RecetaIngrediente
            {
                IngredienteId = item.IngredienteId,
                Cantidad = item.Cantidad
            });
        }

        await _db.SaveChangesAsync();
        return NoContent();
    }

    // DELETE: /api/recetas/{id}
    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id)
    {
        var receta = await _db.Recetas.FindAsync(id);
        if (receta is null) return NotFound("Receta no encontrada.");

        _db.Recetas.Remove(receta);
        await _db.SaveChangesAsync();
        return NoContent();
    }
}

// DTOs (van en este mismo archivo para ir rápido, luego si quieres los movemos a una carpeta DTOs)
public class RecetaCreateDto
{
    public string NombrePizza { get; set; } = string.Empty;
    public List<RecetaIngredienteDto> Ingredientes { get; set; } = new();
}

public class RecetaIngredienteDto
{
    public int IngredienteId { get; set; }
    public decimal Cantidad { get; set; }
}