using Domain01.Contracts;
using Infrastructure02.Repository;
using Microsoft.AspNetCore.Mvc;

namespace Api03.Controllers;

[ApiController]
[Route("api/ingredients")]
public sealed class IngredientsController(IngredientRepository repository) : ControllerBase
{
    [HttpGet]
    public Task<List<IngredientDto>> GetAll(CancellationToken ct) => repository.GetAllAsync(ct);

    [HttpGet("{id:guid}")]
    public Task<IngredientDto> Get(Guid id, CancellationToken ct) => repository.GetAsync(id, ct);

    [HttpPost]
    public async Task<ActionResult<IngredientDto>> Create(IngredientInput input, CancellationToken ct)
    {
        var row = await repository.CreateAsync(input, ct);
        return CreatedAtAction(nameof(Get), new { id = row.Id }, row);
    }

    [HttpPut("{id:guid}")]
    public Task<IngredientDto> Update(Guid id, IngredientInput input, CancellationToken ct) => repository.UpdateAsync(id, input, ct);

    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Delete(Guid id, CancellationToken ct)
    {
        await repository.DeleteAsync(id, ct);
        return NoContent();
    }
}
