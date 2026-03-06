using ERP.Pizzeria.Api.Data;
using ERP.Pizzeria.Api.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace ERP.Pizzeria.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class PedidosController : ControllerBase
{
    private readonly ErpDbContext _db;

    public PedidosController(ErpDbContext db) => _db = db;

    // GET /api/pedidos
    [HttpGet]
    public async Task<ActionResult<List<object>>> GetAll()
    {
        var pedidos = await _db.Pedidos
            .Include(p => p.Detalles)
                .ThenInclude(d => d.Receta)
            .AsNoTracking()
            .OrderByDescending(p => p.Id)
            .Select(p => new
            {
                p.Id,
                p.Fecha,
                p.Estado,
                p.Subtotal,
                p.Descuento,
                p.Total,
                Detalles = p.Detalles.Select(d => new
                {
                    d.RecetaId,
                    RecetaNombre = d.Receta!.NombrePizza,
                    d.Cantidad,
                    d.PrecioUnitario,
                    d.TotalLinea
                }).ToList()
            })
            .ToListAsync();

        return Ok(pedidos);
    }

    // POST /api/pedidos  (HU3: registrar pedido)
    // Body ejemplo:
    // {
    //   "descuento": 5000,
    //   "detalles": [
    //     { "recetaId": 1, "cantidad": 2, "precioUnitario": 18000 },
    //     { "recetaId": 2, "cantidad": 1, "precioUnitario": 20000 }
    //   ]
    // }
    [HttpPost]
    public async Task<ActionResult<object>> Create([FromBody] PedidoCreateDto dto)
    {
        if (dto.Detalles is null || dto.Detalles.Count == 0)
            return BadRequest("Debe incluir al menos un producto (receta) en el pedido.");

        if (dto.Detalles.Any(d => d.Cantidad <= 0))
            return BadRequest("La cantidad por producto debe ser mayor a 0.");

        if (dto.Detalles.Any(d => d.PrecioUnitario < 0))
            return BadRequest("El precio unitario no puede ser negativo.");

        if (dto.Descuento < 0)
            return BadRequest("El descuento no puede ser negativo.");

        // Validar que existan las recetas
        var recetaIds = dto.Detalles.Select(d => d.RecetaId).Distinct().ToList();
        var recetasExistentes = await _db.Recetas
            .Where(r => recetaIds.Contains(r.Id))
            .Select(r => r.Id)
            .ToListAsync();

        var faltantes = recetaIds.Except(recetasExistentes).ToList();
        if (faltantes.Count > 0)
            return BadRequest($"Recetas no existen: {string.Join(", ", faltantes)}");

        // Calcular totales
        var detalles = dto.Detalles.Select(d => new PedidoDetalle
        {
            RecetaId = d.RecetaId,
            Cantidad = d.Cantidad,
            PrecioUnitario = d.PrecioUnitario,
            TotalLinea = d.Cantidad * d.PrecioUnitario
        }).ToList();

        var subtotal = detalles.Sum(x => x.TotalLinea);
        var descuentoAplicado = Math.Min(dto.Descuento, subtotal);
        var total = subtotal - descuentoAplicado;

        var pedido = new Pedido
        {
            Estado = "Creado",
            Subtotal = subtotal,
            Descuento = descuentoAplicado,
            Total = total,
            Detalles = detalles
        };

        _db.Pedidos.Add(pedido);
        await _db.SaveChangesAsync();

        return CreatedAtAction(nameof(GetById), new { id = pedido.Id }, new
        {
            pedido.Id,
            pedido.Estado,
            pedido.Subtotal,
            pedido.Descuento,
            pedido.Total
        });
    }

    // GET /api/pedidos/{id}
    [HttpGet("{id:int}")]
    public async Task<ActionResult<object>> GetById(int id)
    {
        var pedido = await _db.Pedidos
            .Include(p => p.Detalles)
                .ThenInclude(d => d.Receta)
            .AsNoTracking()
            .Where(p => p.Id == id)
            .Select(p => new
            {
                p.Id,
                p.Fecha,
                p.Estado,
                p.Subtotal,
                p.Descuento,
                p.Total,
                Detalles = p.Detalles.Select(d => new
                {
                    d.RecetaId,
                    RecetaNombre = d.Receta!.NombrePizza,
                    d.Cantidad,
                    d.PrecioUnitario,
                    d.TotalLinea
                }).ToList()
            })
            .FirstOrDefaultAsync();

        if (pedido is null) return NotFound("Pedido no encontrado.");
        return Ok(pedido);
    }

    // POST /api/pedidos/{id}/confirmar  (HU4: validar stock, descontar, registrar movimiento)
    [HttpPost("{id:int}/confirmar")]
    public async Task<ActionResult<object>> Confirmar(int id)
    {
        var pedido = await _db.Pedidos
            .Include(p => p.Detalles)
            .FirstOrDefaultAsync(p => p.Id == id);

        if (pedido is null) return NotFound("Pedido no encontrado.");

        if (pedido.Estado == "Confirmado")
            return BadRequest("El pedido ya fue confirmado.");

        // Cargar recetas con sus ingredientes
        var recetaIds = pedido.Detalles.Select(d => d.RecetaId).Distinct().ToList();

        var recetas = await _db.Recetas
            .Include(r => r.Ingredientes)
            .Where(r => recetaIds.Contains(r.Id))
            .ToListAsync();

        // Calcular consumo total de ingredientes: ingredienteId -> cantidad a consumir
        var consumo = new Dictionary<int, decimal>();

        foreach (var detalle in pedido.Detalles)
        {
            var receta = recetas.First(r => r.Id == detalle.RecetaId);

            foreach (var ri in receta.Ingredientes)
            {
                var cantidadConsumir = ri.Cantidad * detalle.Cantidad; // por cantidad de pizzas
                if (consumo.ContainsKey(ri.IngredienteId))
                    consumo[ri.IngredienteId] += cantidadConsumir;
                else
                    consumo[ri.IngredienteId] = cantidadConsumir;
            }
        }

        // Traer ingredientes de BD
        var ingredienteIds = consumo.Keys.ToList();
        var ingredientes = await _db.Ingredientes
            .Where(i => ingredienteIds.Contains(i.Id))
            .ToListAsync();

        // Validar stock
        var sinStock = new List<string>();

        foreach (var kv in consumo)
        {
            var ingrediente = ingredientes.First(i => i.Id == kv.Key);
            var requerido = kv.Value;

            if (ingrediente.Cantidad < requerido)
            {
                sinStock.Add($"{ingrediente.Nombre} (hay {ingrediente.Cantidad} {ingrediente.Unidad}, requiere {requerido} {ingrediente.Unidad})");
            }
        }

        if (sinStock.Count > 0)
        {
            pedido.Estado = "Rechazado";
            await _db.SaveChangesAsync();

            return BadRequest(new
            {
                mensaje = "No hay stock suficiente para confirmar el pedido.",
                faltantes = sinStock
            });
        }

        // Descontar inventario + registrar movimiento
        foreach (var kv in consumo)
        {
            var ingrediente = ingredientes.First(i => i.Id == kv.Key);
            var requerido = kv.Value;

            ingrediente.Cantidad -= requerido;

            _db.MovimientosInventario.Add(new MovimientoInventario
            {
                IngredienteId = ingrediente.Id,
                Cantidad = -requerido,
                Tipo = "CONSUMO",
                Referencia = $"Pedido #{pedido.Id}"
            });
        }

        pedido.Estado = "Confirmado";
        await _db.SaveChangesAsync();

        return Ok(new
        {
            mensaje = "Pedido confirmado y stock descontado correctamente.",
            pedidoId = pedido.Id
        });
    }
}

// DTOs
public class PedidoCreateDto
{
    public decimal Descuento { get; set; }
    public List<PedidoDetalleDto> Detalles { get; set; } = new();
}

public class PedidoDetalleDto
{
    public int RecetaId { get; set; }
    public int Cantidad { get; set; }
    public decimal PrecioUnitario { get; set; }
}