using Inventory.Application.Dtos;
using Inventory.Application.Services;
using Inventory.Domain.Entities;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Inventory.Api.Controllers
{
    [ApiController]
    [Route("api/suppliers")]
    [Authorize]
    [Produces("application/json")]
    public class SuppliersController(ISupplierService suppliers) : ControllerBase
    {
        /// <summary>Obtiene información de un proveedor.</summary>
        [HttpGet("{id:int}")]
        [ProducesResponseType(typeof(SupplierDto), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
        public async Task<ActionResult<SupplierDto>> Get(int id, CancellationToken ct) =>
            Ok(await suppliers.GetAsync(id, ct));

        /// <summary>Lista de proveedores (para llenar combos en el formulario de productos).</summary>
        [HttpGet]
        [ProducesResponseType(typeof(IReadOnlyList<SupplierDto>), StatusCodes.Status200OK)]
        public async Task<ActionResult<IReadOnlyList<SupplierDto>>> List(CancellationToken ct) =>
            Ok(await suppliers.ListAsync(ct));

        /// <summary>Crea un proveedor. Solo Admin.</summary>
        [HttpPost]
        [Authorize(Policy = "AdminOnly")]
        [ProducesResponseType(typeof(SupplierDto), StatusCodes.Status201Created)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
        public async Task<ActionResult<SupplierDto>> Create(SaveSupplierRequest request, CancellationToken ct)
        {
            var created = await suppliers.CreateAsync(request, ct);
            return CreatedAtAction(nameof(Get), new { id = created.Id }, created);
        }
    }

}
