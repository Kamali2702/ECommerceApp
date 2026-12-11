using ECommerceApp.Api.DTOs;
using ECommerceApp.Api.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ECommerceApp.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize(Roles = "Admin")]
public class InventoryController : ControllerBase
{
    private readonly IInventoryService _inventoryService;

    public InventoryController(IInventoryService inventoryService)
    {
        _inventoryService = inventoryService;
    }

    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<InventoryDto>>> GetAllInventory(
        CancellationToken cancellationToken)
    {
        var inventory = await _inventoryService.GetAllInventoryAsync(cancellationToken);
        return Ok(inventory);
    }

    [HttpGet("{productId:int}")]
    public async Task<ActionResult<InventoryDto>> GetInventoryByProductId(
        int productId,
        CancellationToken cancellationToken)
    {
        try
        {
            var inventory = await _inventoryService.GetInventoryByProductIdAsync(
                productId, cancellationToken);

            return inventory is null ? NotFound() : Ok(inventory);
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }

    [HttpPut("{productId:int}/adjust")]
    public async Task<ActionResult<InventoryDto>> AdjustStock(
        int productId,
        [FromBody] AdjustStockRequest request,
        CancellationToken cancellationToken)
    {
        try
        {
            var inventory = await _inventoryService.AdjustStockAsync(
                productId, request, cancellationToken);

            return Ok(inventory);
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(new { message = ex.Message });
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
        catch (InvalidOperationException ex)
        {
            return Conflict(new { message = ex.Message });
        }
    }
}
