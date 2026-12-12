using QTKD.Api.Domain;

namespace QTKD.Api.DTOs;

public sealed record ContractSummaryDto(
    Guid Id,
    string ContractNo,
    Guid CustomerId,
    DateOnly? StartDate,
    DateOnly? EndDate,
    ContractStatus Status);

public sealed record CreateAttachmentRequest(
    string FileName,
    string StorageKey);

public sealed record CreateContractRequest(
    string ContractNo,
    Guid CustomerId,
    DateOnly? StartDate,
    DateOnly? EndDate,
    decimal? Value,
    string? PaymentTerms,
    string? ServiceTerms);

public sealed record UpdateContractRequest(
    DateOnly? StartDate,
    DateOnly? EndDate,
    decimal? Value,
    string? PaymentTerms,
    string? ServiceTerms,
    IReadOnlyList<CreateAttachmentRequest>? Attachments,
    ContractStatus? Status = null);

public sealed record SubmitContractResponse(
    Guid ContractId,
    string ContractNo,
    ContractStatus PreviousStatus,
    ContractStatus CurrentStatus,
    bool AlreadySubmitted,
    string Message);
