using Inventory.Application.Dtos;
using Inventory.Application.Services;
using Inventory.Application.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Inventory.Api.Controllers
{
    [ApiController]
    [Route("api/products")]
    [Authorize]
    [Produces("application/json")]
    public class ProductsController(IProductService products) : ControllerBase
    {
        /// <summary>Lista productos con búsqueda, filtro por proveedor, orden y paginación.</summary>
        [HttpGet]
        [ProducesResponseType(typeof(PagedResult<ProductDto>), StatusCodes.Status200OK)]
        public async Task<ActionResult<PagedResult<ProductDto>>> List([FromQuery] ProductQuery query, CancellationToken ct) =>
            Ok(await products.SearchAsync(query, ct));

        /// <summary>Obtiene un producto con todas sus ofertas (proveedor, lote, precio y stock).</summary>
        [HttpGet("{id:int}")]
        [ProducesResponseType(typeof(ProductDto), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
        public async Task<ActionResult<ProductDto>> Get(int id, CancellationToken ct) =>
            Ok(await products.GetAsync(id, ct));

        /// <summary>Crea un producto. Solo Admin.</summary>
        [HttpPost]
        [Authorize(Policy = "AdminOnly")]
        [ProducesResponseType(typeof(ProductDto), StatusCodes.Status201Created)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
        public async Task<ActionResult<ProductDto>> Create(SaveProductRequest request, CancellationToken ct)
        {
            var created = await products.CreateAsync(request, ct);
            return CreatedAtAction(nameof(Get), new { id = created.Id }, created);
        }

        /// <summary>Actualiza un producto y sincroniza sus ofertas. Solo Admin.</summary>
        [HttpPut("{id:int}")]
        [Authorize(Policy = "AdminOnly")]
        [ProducesResponseType(typeof(ProductDto), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
        public async Task<ActionResult<ProductDto>> Update(int id, SaveProductRequest request, CancellationToken ct) =>
            Ok(await products.UpdateAsync(id, request, ct));

        /// <summary>Elimina un producto y sus ofertas. Solo Admin.</summary>
        [HttpDelete("{id:int}")]
        [Authorize(Policy = "AdminOnly")]
        [ProducesResponseType(StatusCodes.Status204NoContent)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
        public async Task<IActionResult> Delete(int id, CancellationToken ct)
        {
            await products.DeleteAsync(id, ct);
            return NoContent();
        }
    }
}
