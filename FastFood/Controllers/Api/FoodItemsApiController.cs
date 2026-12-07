using FastFood.Services;
using FastFoodMVC.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace FastFood.Controllers.Api;

[ApiController, Route("api/fooditems")]
public sealed class FoodItemsApiController(IFoodCatalogService catalog) : ControllerBase
{
    [HttpGet, AllowAnonymous]
    public async Task<ActionResult<IEnumerable<FoodItem>>> Get(CancellationToken cancellationToken) =>
        Ok(await catalog.GetAllAsync(availableOnly: !User.IsInRole("Admin"), cancellationToken));

    [HttpGet("{id:int}"), AllowAnonymous]
    public async Task<ActionResult<FoodItem>> Get(int id, CancellationToken cancellationToken) =>
        await catalog.GetByIdAsync(id, cancellationToken) is { } item && (item.IsAvailable || User.IsInRole("Admin"))
            ? Ok(item)
            : NotFound();

    [HttpPost, Authorize(Roles = "Admin")]
    public async Task<ActionResult<FoodItem>> Post([FromBody] FoodItem item, CancellationToken cancellationToken)
    {
        item.Id = 0;
        await catalog.AddAsync(item, cancellationToken);
        return CreatedAtAction(nameof(Get), new { id = item.Id }, item);
    }

    [HttpPut("{id:int}"), Authorize(Roles = "Admin")]
    public async Task<IActionResult> Put(int id, [FromBody] FoodItem item, CancellationToken cancellationToken)
    {
        if (id != item.Id) return BadRequest(new { error = "Id в адреса и тялото трябва да съвпадат." });
        return await catalog.UpdateAsync(item, cancellationToken) ? NoContent() : NotFound();
    }

    [HttpDelete("{id:int}"), Authorize(Roles = "Admin")]
    public async Task<IActionResult> Delete(int id, CancellationToken cancellationToken) =>
        await catalog.DeleteAsync(id, cancellationToken) ? NoContent() : NotFound();
}
