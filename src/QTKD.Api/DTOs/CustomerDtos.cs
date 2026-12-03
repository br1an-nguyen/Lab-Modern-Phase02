using QTKD.Api.Domain;

namespace QTKD.Api.DTOs;

public sealed record CustomerDetailDto(
    Guid Id,
    string Code,
    string Name,
    string? TaxCode,
    string? Address,
    string? RepresentativeName,
    string? ContactInfo,
    CustomerStatus Status);

public sealed record CreateCustomerRequest(
    string Code,
    string Name,
    string? TaxCode,
    string? Address,
    string? RepresentativeName,
    string? ContactInfo);

public sealed record UpdateCustomerRequest(
    string Name,
    string? TaxCode,
    string? Address,
    string? RepresentativeName,
    string? ContactInfo,
    CustomerStatus? Status);
