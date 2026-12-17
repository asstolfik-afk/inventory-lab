using Domain01.Contracts;
using Infrastructure02.Repository;
using Microsoft.AspNetCore.Mvc;

namespace Api03.Controllers;

[ApiController]
[Route("api/writeoffs")]
public sealed class WriteOffsController(WriteOffRepository repository) : ControllerBase
{
    [HttpGet]
    public Task<List<WriteOffDto>> GetAll(CancellationToken ct) => repository.GetAllAsync(ct);

    [HttpGet("{id:guid}")]
    public Task<WriteOffDto> Get(Guid id, CancellationToken ct) => repository.GetAsync(id, ct);

    [HttpPost("preview")]
    public Task<WriteOffPreviewDto> Preview(WriteOffInput input, [FromQuery] Guid? id, CancellationToken ct) =>
        repository.PreviewAsync(input, id, ct);

    [HttpPost]
    public async Task<ActionResult<WriteOffDto>> Create(WriteOffInput input, CancellationToken ct)
    {
        var row = await repository.CreateAsync(input, ct);
        return CreatedAtAction(nameof(Get), new { id = row.Id }, row);
    }

    [HttpPut("{id:guid}")]
    public Task<WriteOffDto> Update(Guid id, WriteOffInput input, CancellationToken ct) => repository.UpdateAsync(id, input, ct);

    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Delete(Guid id, CancellationToken ct)
    {
        await repository.DeleteAsync(id, ct);
        return NoContent();
    }
}
