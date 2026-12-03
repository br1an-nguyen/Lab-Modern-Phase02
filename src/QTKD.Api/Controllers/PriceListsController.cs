using Microsoft.AspNetCore.Mvc;
using QTKD.Api.DTOs;
using QTKD.Api.Services;

namespace QTKD.Api.Controllers;

[ApiController]
[Route("api/pricelists")]
public sealed class PriceListsController(IPricingService service) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType<IReadOnlyList<PriceListDto>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<PriceListDto>>> GetAll(CancellationToken cancellationToken)
        => Ok(await service.GetPriceListsAsync(cancellationToken));

    [HttpGet("{id:guid}")]
    [ProducesResponseType<PriceListDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<PriceListDto>> GetById(Guid id, CancellationToken cancellationToken)
    {
        var result = await service.GetPriceListByIdAsync(id, cancellationToken);
        return result.IsSuccess ? Ok(result.Value) : result.ToProblemResult();
    }

    [HttpPost]
    [ProducesResponseType<PriceListDto>(StatusCodes.Status201Created)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<PriceListDto>> Create(
        [FromBody] CreatePriceListRequest request,
        CancellationToken cancellationToken)
    {
        var result = await service.CreatePriceListAsync(request, cancellationToken);
        return result.IsSuccess
            ? CreatedAtAction(nameof(GetById), new { id = result.Value!.Id }, result.Value)
            : result.ToProblemResult();
    }

    [HttpGet("{id:guid}/items")]
    [ProducesResponseType<IReadOnlyList<PriceItemDto>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<IReadOnlyList<PriceItemDto>>> GetItems(Guid id, CancellationToken cancellationToken)
    {
        var result = await service.GetPriceItemsAsync(id, cancellationToken);
        return result.IsSuccess ? Ok(result.Value) : result.ToProblemResult();
    }

    [HttpPost("{id:guid}/items")]
    [ProducesResponseType<PriceItemDto>(StatusCodes.Status201Created)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<PriceItemDto>> AddItem(
        Guid id,
        [FromBody] CreatePriceItemRequest request,
        CancellationToken cancellationToken)
    {
        var result = await service.AddPriceItemAsync(id, request, cancellationToken);
        return result.IsSuccess
            ? CreatedAtAction(nameof(GetItems), new { id }, result.Value)
            : result.ToProblemResult();
    }
}
