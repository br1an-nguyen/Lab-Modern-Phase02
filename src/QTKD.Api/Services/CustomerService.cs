using Microsoft.EntityFrameworkCore;
using QTKD.Api.Data;
using QTKD.Api.Domain;
using QTKD.Api.DTOs;

namespace QTKD.Api.Services;

public interface ICustomerService
{
    Task<IReadOnlyList<CustomerSummaryDto>> GetCustomersAsync(CancellationToken cancellationToken);
    Task<ServiceResult<CustomerDetailDto>> GetCustomerByIdAsync(Guid id, CancellationToken cancellationToken);
    Task<ServiceResult<CustomerDetailDto>> CreateCustomerAsync(CreateCustomerRequest request, CancellationToken cancellationToken);
    Task<ServiceResult<CustomerDetailDto>> UpdateCustomerAsync(Guid id, UpdateCustomerRequest request, CancellationToken cancellationToken);
}

public sealed class CustomerService(QtkdDbContext db) : ICustomerService
{
    public async Task<IReadOnlyList<CustomerSummaryDto>> GetCustomersAsync(CancellationToken cancellationToken)
        => await db.Customers.AsNoTracking().OrderBy(x => x.Code)
            .Select(x => new CustomerSummaryDto(x.Id, x.Code, x.Name, x.Status))
            .ToListAsync(cancellationToken);

    public async Task<ServiceResult<CustomerDetailDto>> GetCustomerByIdAsync(Guid id, CancellationToken cancellationToken)
    {
        var customer = await db.Customers.AsNoTracking()
            .Where(x => x.Id == id)
            .Select(x => ToDetailDto(x))
            .FirstOrDefaultAsync(cancellationToken);

        return customer is null
            ? ServiceResult<CustomerDetailDto>.Fail(
                StatusCodes.Status404NotFound,
                "Không tìm thấy khách hàng",
                $"Không tìm thấy khách hàng với Id '{id}'.",
                "CUSTOMER_NOT_FOUND")
            : ServiceResult<CustomerDetailDto>.Ok(customer);
    }

    public async Task<ServiceResult<CustomerDetailDto>> CreateCustomerAsync(CreateCustomerRequest request, CancellationToken cancellationToken)
    {
        var code = request.Code?.Trim() ?? string.Empty;
        var name = request.Name?.Trim() ?? string.Empty;

        if (string.IsNullOrWhiteSpace(code))
        {
            return ServiceResult<CustomerDetailDto>.Fail(
                StatusCodes.Status400BadRequest,
                "Dữ liệu không hợp lệ",
                "Mã khách hàng (Code) là bắt buộc.",
                "CUSTOMER_CODE_REQUIRED");
        }

        if (string.IsNullOrWhiteSpace(name))
        {
            return ServiceResult<CustomerDetailDto>.Fail(
                StatusCodes.Status400BadRequest,
                "Dữ liệu không hợp lệ",
                "Tên khách hàng (Name) là bắt buộc.",
                "CUSTOMER_NAME_REQUIRED");
        }

        var duplicateCode = await db.Customers.AsNoTracking()
            .AnyAsync(x => x.Code == code, cancellationToken);
        if (duplicateCode)
        {
            return ServiceResult<CustomerDetailDto>.Fail(
                StatusCodes.Status409Conflict,
                "Trùng mã khách hàng",
                $"Mã khách hàng '{code}' đã tồn tại.",
                "CUSTOMER_CODE_DUPLICATE");
        }

        var customer = new Customer
        {
            Id = Guid.NewGuid(),
            Code = code,
            Name = name,
            TaxCode = NormalizeOptional(request.TaxCode),
            Address = NormalizeOptional(request.Address),
            RepresentativeName = NormalizeOptional(request.RepresentativeName),
            ContactInfo = NormalizeOptional(request.ContactInfo),
            Status = CustomerStatus.Active
        };

        db.Customers.Add(customer);
        await db.SaveChangesAsync(cancellationToken);

        return ServiceResult<CustomerDetailDto>.Ok(ToDetailDto(customer));
    }

    public async Task<ServiceResult<CustomerDetailDto>> UpdateCustomerAsync(Guid id, UpdateCustomerRequest request, CancellationToken cancellationToken)
    {
        var name = request.Name?.Trim() ?? string.Empty;
        if (string.IsNullOrWhiteSpace(name))
        {
            return ServiceResult<CustomerDetailDto>.Fail(
                StatusCodes.Status400BadRequest,
                "Dữ liệu không hợp lệ",
                "Tên khách hàng (Name) là bắt buộc.",
                "CUSTOMER_NAME_REQUIRED");
        }

        var customer = await db.Customers.FirstOrDefaultAsync(x => x.Id == id, cancellationToken);
        if (customer is null)
        {
            return ServiceResult<CustomerDetailDto>.Fail(
                StatusCodes.Status404NotFound,
                "Không tìm thấy khách hàng",
                $"Không tìm thấy khách hàng với Id '{id}'.",
                "CUSTOMER_NOT_FOUND");
        }

        customer.Name = name;
        customer.TaxCode = NormalizeOptional(request.TaxCode);
        customer.Address = NormalizeOptional(request.Address);
        customer.RepresentativeName = NormalizeOptional(request.RepresentativeName);
        customer.ContactInfo = NormalizeOptional(request.ContactInfo);
        if (request.Status.HasValue)
        {
            customer.Status = request.Status.Value;
        }

        await db.SaveChangesAsync(cancellationToken);
        return ServiceResult<CustomerDetailDto>.Ok(ToDetailDto(customer));
    }

    private static string? NormalizeOptional(string? value)
        => string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    private static CustomerDetailDto ToDetailDto(Customer customer)
        => new(
            customer.Id,
            customer.Code,
            customer.Name,
            customer.TaxCode,
            customer.Address,
            customer.RepresentativeName,
            customer.ContactInfo,
            customer.Status);
}
