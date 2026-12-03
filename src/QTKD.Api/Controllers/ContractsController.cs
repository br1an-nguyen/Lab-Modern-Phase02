using Microsoft.AspNetCore.Mvc;
using QTKD.Api.DTOs;
using QTKD.Api.Services;

namespace QTKD.Api.Controllers;

[ApiController]
[Route("api/contracts")]
public sealed class ContractsController(IContractService service) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType<IReadOnlyList<ContractSummaryDto>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<ContractSummaryDto>>> GetAll(CancellationToken cancellationToken)
        => Ok(await service.GetContractsAsync(cancellationToken));

    // Do not use a :guid route constraint: malformed UUIDs should bind to a 400, not a 404.
    [HttpGet("{id}")]
    [ProducesResponseType<ContractDetailDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ContractDetailDto>> Get(Guid id, CancellationToken cancellationToken)
    {
        var contract = await service.GetContractAsync(id, cancellationToken);
        return contract is null
            ? Problem(statusCode: StatusCodes.Status404NotFound, title: "Contract not found.",
                detail: "No contract exists for the supplied id.")
            : Ok(contract);
    }

    [HttpPost]
    [ProducesResponseType<ContractDetailDto>(StatusCodes.Status201Created)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<ContractDetailDto>> Create(
        [FromBody] CreateContractRequest request,
        CancellationToken cancellationToken)
    {
        var result = await service.CreateContractAsync(request, cancellationToken);
        return result.IsSuccess
            ? CreatedAtAction(nameof(Get), new { id = result.Value!.Id }, result.Value)
            : result.ToProblemResult();
    }

    [HttpPut("{id:guid}")]
    [ProducesResponseType<ContractDetailDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<ContractDetailDto>> Update(
        Guid id,
        [FromBody] UpdateContractRequest request,
        CancellationToken cancellationToken)
    {
        var result = await service.UpdateContractAsync(id, request, cancellationToken);
        return result.IsSuccess ? Ok(result.Value) : result.ToProblemResult();
    }

    [HttpPost("{id:guid}/submit")]
    [ProducesResponseType<SubmitContractResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<SubmitContractResponse>> Submit(Guid id, CancellationToken cancellationToken)
    {
        var result = await service.SubmitContractAsync(id, cancellationToken);
        return result.IsSuccess ? Ok(result.Value) : result.ToProblemResult();
    }
}
