using Microsoft.EntityFrameworkCore;
using QTKD.Api.Data;
using QTKD.Api.Domain;
using QTKD.Api.DTOs;

namespace QTKD.Api.Services;

public interface IPricingService
{
    Task<IReadOnlyList<PriceListDto>> GetPriceListsAsync(CancellationToken cancellationToken);
    Task<ServiceResult<PriceListDto>> GetPriceListByIdAsync(Guid id, CancellationToken cancellationToken);
    Task<ServiceResult<PriceListDto>> CreatePriceListAsync(CreatePriceListRequest request, CancellationToken cancellationToken);
    Task<ServiceResult<IReadOnlyList<PriceItemDto>>> GetPriceItemsAsync(Guid priceListId, CancellationToken cancellationToken);
    Task<ServiceResult<PriceItemDto>> AddPriceItemAsync(Guid priceListId, CreatePriceItemRequest request, CancellationToken cancellationToken);
}

public sealed class PricingService(QtkdDbContext db) : IPricingService
{
    public async Task<IReadOnlyList<PriceListDto>> GetPriceListsAsync(CancellationToken cancellationToken)
        => await db.PriceLists.AsNoTracking()
            .OrderByDescending(x => x.EffectiveDate)
            .Select(x => new PriceListDto(
                x.Id, x.Name, x.ContractId, x.EffectiveDate, x.EndDate, x.Version, x.Status,
                x.Items.OrderBy(i => i.ServiceCode)
                    .Select(i => new PriceItemDto(i.Id, i.PriceListId, i.ServiceCode, i.UnitPrice))
                    .ToList()))
            .ToListAsync(cancellationToken);

    public async Task<ServiceResult<PriceListDto>> GetPriceListByIdAsync(Guid id, CancellationToken cancellationToken)
    {
        var priceList = await db.PriceLists.AsNoTracking()
            .Where(x => x.Id == id)
            .Select(x => new PriceListDto(
                x.Id, x.Name, x.ContractId, x.EffectiveDate, x.EndDate, x.Version, x.Status,
                x.Items.OrderBy(i => i.ServiceCode)
                    .Select(i => new PriceItemDto(i.Id, i.PriceListId, i.ServiceCode, i.UnitPrice))
                    .ToList()))
            .SingleOrDefaultAsync(cancellationToken);

        return priceList is null
            ? ServiceResult<PriceListDto>.Fail(
                StatusCodes.Status404NotFound,
                "Không tìm thấy bảng giá",
                $"Không tìm thấy bảng giá với Id '{id}'.",
                "PRICELIST_NOT_FOUND")
            : ServiceResult<PriceListDto>.Ok(priceList);
    }

    public async Task<ServiceResult<PriceListDto>> CreatePriceListAsync(CreatePriceListRequest request, CancellationToken cancellationToken)
    {
        var name = request.Name?.Trim() ?? string.Empty;
        if (string.IsNullOrWhiteSpace(name))
        {
            return ServiceResult<PriceListDto>.Fail(
                StatusCodes.Status400BadRequest,
                "Dữ liệu không hợp lệ",
                "Tên bảng giá (Name) là bắt buộc.",
                "PRICELIST_NAME_REQUIRED");
        }

        if (request.EffectiveDate > request.EndDate)
        {
            return ServiceResult<PriceListDto>.Fail(
                StatusCodes.Status400BadRequest,
                "Ngày hiệu lực không hợp lệ",
                "EffectiveDate phải nhỏ hơn hoặc bằng EndDate.",
                "PRICELIST_INVALID_DATES");
        }

        var version = request.Version ?? 1;
        if (version < 1)
        {
            return ServiceResult<PriceListDto>.Fail(
                StatusCodes.Status400BadRequest,
                "Phiên bản không hợp lệ",
                "Version phải lớn hơn hoặc bằng 1.",
                "PRICELIST_INVALID_VERSION");
        }

        var contractExists = await db.Contracts.AsNoTracking()
            .AnyAsync(x => x.Id == request.ContractId, cancellationToken);
        if (!contractExists)
        {
            return ServiceResult<PriceListDto>.Fail(
                StatusCodes.Status404NotFound,
                "Không tìm thấy hợp đồng",
                $"Không tìm thấy hợp đồng với Id '{request.ContractId}'.",
                "CONTRACT_NOT_FOUND");
        }

        var priceList = new PriceList
        {
            Id = Guid.NewGuid(),
            Name = name,
            ContractId = request.ContractId,
            EffectiveDate = request.EffectiveDate,
            EndDate = request.EndDate,
            Version = version,
            Status = PriceListStatus.Draft
        };

        db.PriceLists.Add(priceList);
        await db.SaveChangesAsync(cancellationToken);

        return ServiceResult<PriceListDto>.Ok(new PriceListDto(
            priceList.Id, priceList.Name, priceList.ContractId,
            priceList.EffectiveDate, priceList.EndDate, priceList.Version, priceList.Status, []));
    }

    public async Task<ServiceResult<IReadOnlyList<PriceItemDto>>> GetPriceItemsAsync(Guid priceListId, CancellationToken cancellationToken)
    {
        var exists = await db.PriceLists.AsNoTracking().AnyAsync(x => x.Id == priceListId, cancellationToken);
        if (!exists)
        {
            return ServiceResult<IReadOnlyList<PriceItemDto>>.Fail(
                StatusCodes.Status404NotFound,
                "Không tìm thấy bảng giá",
                $"Không tìm thấy bảng giá với Id '{priceListId}'.",
                "PRICELIST_NOT_FOUND");
        }

        var items = await db.PriceItems.AsNoTracking()
            .Where(x => x.PriceListId == priceListId)
            .OrderBy(x => x.ServiceCode)
            .Select(x => new PriceItemDto(x.Id, x.PriceListId, x.ServiceCode, x.UnitPrice))
            .ToListAsync(cancellationToken);

        return ServiceResult<IReadOnlyList<PriceItemDto>>.Ok(items);
    }

    public async Task<ServiceResult<PriceItemDto>> AddPriceItemAsync(
        Guid priceListId,
        CreatePriceItemRequest request,
        CancellationToken cancellationToken)
    {
        var serviceCode = request.ServiceCode?.Trim() ?? string.Empty;
        if (string.IsNullOrWhiteSpace(serviceCode))
        {
            return ServiceResult<PriceItemDto>.Fail(
                StatusCodes.Status400BadRequest,
                "Dữ liệu không hợp lệ",
                "Mã dịch vụ (ServiceCode) là bắt buộc.",
                "PRICEITEM_SERVICECODE_REQUIRED");
        }

        if (request.UnitPrice <= 0)
        {
            return ServiceResult<PriceItemDto>.Fail(
                StatusCodes.Status400BadRequest,
                "Đơn giá không hợp lệ",
                "UnitPrice phải lớn hơn 0.",
                "PRICEITEM_INVALID_UNITPRICE");
        }

        var priceListExists = await db.PriceLists.AsNoTracking()
            .AnyAsync(x => x.Id == priceListId, cancellationToken);
        if (!priceListExists)
        {
            return ServiceResult<PriceItemDto>.Fail(
                StatusCodes.Status404NotFound,
                "Không tìm thấy bảng giá",
                $"Không tìm thấy bảng giá với Id '{priceListId}'.",
                "PRICELIST_NOT_FOUND");
        }

        var item = new PriceItem
        {
            Id = Guid.NewGuid(),
            PriceListId = priceListId,
            ServiceCode = serviceCode,
            UnitPrice = request.UnitPrice
        };

        db.PriceItems.Add(item);
        await db.SaveChangesAsync(cancellationToken);

        return ServiceResult<PriceItemDto>.Ok(new PriceItemDto(item.Id, item.PriceListId, item.ServiceCode, item.UnitPrice));
    }
}
