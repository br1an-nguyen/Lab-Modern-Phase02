using QTKD.Api.Domain;

namespace QTKD.Api.DTOs;

public sealed record PriceItemDto(
    Guid Id,
    Guid PriceListId,
    string ServiceCode,
    decimal UnitPrice);

public sealed record PriceListDto(
    Guid Id,
    string Name,
    Guid ContractId,
    DateOnly EffectiveDate,
    DateOnly EndDate,
    int Version,
    PriceListStatus Status,
    IReadOnlyList<PriceItemDto> Items);

public sealed record CreatePriceListRequest(
    string Name,
    Guid ContractId,
    DateOnly EffectiveDate,
    DateOnly EndDate,
    int? Version);

public sealed record CreatePriceItemRequest(
    string ServiceCode,
    decimal UnitPrice);
