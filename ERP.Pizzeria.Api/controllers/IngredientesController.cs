using ERP.Pizzeria.Api.Data;
using ERP.Pizzeria.Api.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace ERP.Pizzeria.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class IngredientesController : ControllerBase
{
    private readonly ErpDbContext _db;

    public IngredientesController(ErpDbContext db) => _db = db;

    [HttpGet]
    public async Task<ActionResult<List<Ingrediente>>> GetAll()
        => Ok(await _db.Ingredientes.AsNoTracking().ToListAsync());

    [HttpGet("{id:int}")]
    public async Task<ActionResult<Ingrediente>> GetById(int id)
    {
        var ing = await _db.Ingredientes.FindAsync(id);
        if (ing is null) return NotFound("Ingrediente no encontrado.");
        return Ok(ing);
    }

    [HttpPost]
    public async Task<ActionResult<Ingrediente>> Create([FromBody] Ingrediente ingrediente)
    {
        if (string.IsNullOrWhiteSpace(ingrediente.Nombre))
            return BadRequest("Nombre es obligatorio.");

        if (string.IsNullOrWhiteSpace(ingrediente.Unidad))
            return BadRequest("Unidad es obligatoria.");

        if (ingrediente.Cantidad < 0)
            return BadRequest("Cantidad no puede ser negativa.");

        _db.Ingredientes.Add(ingrediente);
        await _db.SaveChangesAsync();

        return CreatedAtAction(nameof(GetById), new { id = ingrediente.Id }, ingrediente);
    }

    [HttpPut("{id:int}")]
    public async Task<IActionResult> Update(int id, [FromBody] Ingrediente update)
    {
        var ing = await _db.Ingredientes.FindAsync(id);
        if (ing is null) return NotFound("Ingrediente no encontrado.");

        if (string.IsNullOrWhiteSpace(update.Nombre))
            return BadRequest("Nombre es obligatorio.");

        if (string.IsNullOrWhiteSpace(update.Unidad))
            return BadRequest("Unidad es obligatoria.");

        if (update.Cantidad < 0)
            return BadRequest("Cantidad no puede ser negativa.");

        ing.Nombre = update.Nombre;
        ing.Unidad = update.Unidad;
        ing.Cantidad = update.Cantidad;

        await _db.SaveChangesAsync();
        return NoContent();
    }

    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id)
    {
        var ing = await _db.Ingredientes.FindAsync(id);
        if (ing is null) return NotFound("Ingrediente no encontrado.");

        _db.Ingredientes.Remove(ing);
        await _db.SaveChangesAsync();

        return NoContent();
    }
}
