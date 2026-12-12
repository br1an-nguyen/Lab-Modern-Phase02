using Microsoft.EntityFrameworkCore;
using QTKD.Api.Data;
using QTKD.Api.Domain;
using QTKD.Api.DTOs;

namespace QTKD.Api.Services;

public interface IContractService
{
    Task<IReadOnlyList<ContractSummaryDto>> GetContractsAsync(CancellationToken cancellationToken);
    Task<ContractDetailDto?> GetContractAsync(Guid id, CancellationToken cancellationToken);
    Task<ServiceResult<ContractDetailDto>> CreateContractAsync(CreateContractRequest request, CancellationToken cancellationToken);
    Task<ServiceResult<ContractDetailDto>> UpdateContractAsync(Guid id, UpdateContractRequest request, CancellationToken cancellationToken);
    Task<ServiceResult<SubmitContractResponse>> SubmitContractAsync(Guid id, CancellationToken cancellationToken);
}

public sealed class ContractService(QtkdDbContext db) : IContractService
{
    public async Task<IReadOnlyList<ContractSummaryDto>> GetContractsAsync(CancellationToken cancellationToken)
        => await db.Contracts.AsNoTracking()
            .OrderBy(x => x.ContractNo)
            .Select(x => new ContractSummaryDto(x.Id, x.ContractNo, x.CustomerId, x.StartDate, x.EndDate, x.Status))
            .ToListAsync(cancellationToken);

    public async Task<ContractDetailDto?> GetContractAsync(Guid id, CancellationToken cancellationToken)
        => await db.Contracts.AsNoTracking().Where(x => x.Id == id)
            .Select(x => new ContractDetailDto(
                x.Id, x.ContractNo, x.CustomerId, x.StartDate, x.EndDate, x.Status,
                x.Value, x.PaymentTerms, x.ServiceTerms,
                new CustomerSummaryDto(x.Customer.Id, x.Customer.Code, x.Customer.Name, x.Customer.Status),
                x.Attachments.OrderBy(a => a.Id)
                    .Select(a => new ContractAttachmentDto(a.Id, a.FileName, a.StorageKey)).ToList()))
            .SingleOrDefaultAsync(cancellationToken);

    public async Task<ServiceResult<ContractDetailDto>> CreateContractAsync(CreateContractRequest request, CancellationToken cancellationToken)
    {
        var contractNo = request.ContractNo?.Trim() ?? string.Empty;
        if (string.IsNullOrWhiteSpace(contractNo))
        {
            return ServiceResult<ContractDetailDto>.Fail(
                StatusCodes.Status400BadRequest,
                "Dữ liệu không hợp lệ",
                "Số hợp đồng (ContractNo) là bắt buộc.",
                "CONTRACT_NO_REQUIRED");
        }

        if (request.StartDate.HasValue && request.EndDate.HasValue && request.StartDate.Value > request.EndDate.Value)
        {
            return ServiceResult<ContractDetailDto>.Fail(
                StatusCodes.Status400BadRequest,
                "Ngày hiệu lực không hợp lệ",
                "StartDate phải nhỏ hơn hoặc bằng EndDate.",
                "CONTRACT_INVALID_DATES");
        }

        var customer = await db.Customers.AsNoTracking()
            .FirstOrDefaultAsync(x => x.Id == request.CustomerId, cancellationToken);
        if (customer is null)
        {
            return ServiceResult<ContractDetailDto>.Fail(
                StatusCodes.Status404NotFound,
                "Không tìm thấy khách hàng",
                $"Không tìm thấy khách hàng với Id '{request.CustomerId}'.",
                "CUSTOMER_NOT_FOUND");
        }

        if (customer.Status != CustomerStatus.Active)
        {
            return ServiceResult<ContractDetailDto>.Fail(
                StatusCodes.Status400BadRequest,
                "Khách hàng không hợp lệ",
                "Khách hàng phải ở trạng thái Active để lập hợp đồng.",
                "CUSTOMER_INACTIVE");
        }

        var duplicateNo = await db.Contracts.AsNoTracking()
            .AnyAsync(x => x.ContractNo == contractNo, cancellationToken);
        if (duplicateNo)
        {
            return ServiceResult<ContractDetailDto>.Fail(
                StatusCodes.Status409Conflict,
                "Trùng số hợp đồng",
                $"Số hợp đồng '{contractNo}' đã tồn tại.",
                "CONTRACT_NO_DUPLICATE");
        }

        var contract = new Contract
        {
            Id = Guid.NewGuid(),
            ContractNo = contractNo,
            CustomerId = request.CustomerId,
            StartDate = request.StartDate,
            EndDate = request.EndDate,
            Status = ContractStatus.Draft,
            Value = request.Value,
            PaymentTerms = NormalizeOptional(request.PaymentTerms),
            ServiceTerms = NormalizeOptional(request.ServiceTerms)
        };

        db.Contracts.Add(contract);
        await db.SaveChangesAsync(cancellationToken);

        var created = await GetContractAsync(contract.Id, cancellationToken);
        return ServiceResult<ContractDetailDto>.Ok(created!);
    }

    public async Task<ServiceResult<ContractDetailDto>> UpdateContractAsync(
        Guid id,
        UpdateContractRequest request,
        CancellationToken cancellationToken)
    {
        var contract = await db.Contracts
            .Include(x => x.Attachments)
            .FirstOrDefaultAsync(x => x.Id == id, cancellationToken);

        if (contract is null)
        {
            return ServiceResult<ContractDetailDto>.Fail(
                StatusCodes.Status404NotFound,
                "Không tìm thấy hợp đồng",
                $"Không tìm thấy hợp đồng với Id '{id}'.",
                "CONTRACT_NOT_FOUND");
        }

        // CTR-01: Chỉ cho sửa hợp đồng ở Draft hoặc RevisionRequested
        if (!ContractRules.CanEdit(contract.Status))
        {
            return ServiceResult<ContractDetailDto>.Fail(
                StatusCodes.Status409Conflict,
                "Không được phép chỉnh sửa hợp đồng (CTR-01)",
                $"Hợp đồng đang ở trạng thái '{contract.Status}', chỉ được sửa khi ở 'Draft' hoặc 'RevisionRequested'.",
                "CTR_01_INVALID_STATUS");
        }

        // CTR-03: Không cho chuyển thẳng Draft sang Approved (hoặc chuyển trạng thái không hợp lệ qua PUT)
        if (request.Status.HasValue && request.Status.Value != contract.Status)
        {
            if (!ContractRules.CanTransition(contract.Status, request.Status.Value) ||
                request.Status.Value == ContractStatus.PendingApproval)
            {
                return ServiceResult<ContractDetailDto>.Fail(
                    StatusCodes.Status409Conflict,
                    "Không được phép chuyển trạng thái trực tiếp (CTR-03)",
                    $"Không thể chuyển hợp đồng từ '{contract.Status}' sang '{request.Status.Value}' qua thao tác cập nhật. Để gửi trình duyệt, hãy dùng POST /api/contracts/{{id}}/submit.",
                    "CTR_03_INVALID_TRANSITION");
            }
        }

        if (request.StartDate.HasValue && request.EndDate.HasValue && request.StartDate.Value > request.EndDate.Value)
        {
            return ServiceResult<ContractDetailDto>.Fail(
                StatusCodes.Status400BadRequest,
                "Ngày hiệu lực không hợp lệ",
                "StartDate phải nhỏ hơn hoặc bằng EndDate.",
                "CONTRACT_INVALID_DATES");
        }

        contract.StartDate = request.StartDate;
        contract.EndDate = request.EndDate;
        contract.Value = request.Value;
        contract.PaymentTerms = NormalizeOptional(request.PaymentTerms);
        contract.ServiceTerms = NormalizeOptional(request.ServiceTerms);

        if (request.Attachments is { Count: > 0 })
        {
            foreach (var att in request.Attachments)
            {
                if (!string.IsNullOrWhiteSpace(att.FileName) && !string.IsNullOrWhiteSpace(att.StorageKey))
                {
                    db.ContractAttachments.Add(new ContractAttachment
                    {
                        Id = Guid.NewGuid(),
                        ContractId = contract.Id,
                        FileName = att.FileName.Trim(),
                        StorageKey = att.StorageKey.Trim()
                    });
                }
            }
        }

        await db.SaveChangesAsync(cancellationToken);

        var updated = await GetContractAsync(contract.Id, cancellationToken);
        return ServiceResult<ContractDetailDto>.Ok(updated!);
    }

    public async Task<ServiceResult<SubmitContractResponse>> SubmitContractAsync(Guid id, CancellationToken cancellationToken)
    {
        var contract = await db.Contracts
            .AsNoTracking()
            .Include(x => x.Customer)
            .Include(x => x.Attachments)
            .FirstOrDefaultAsync(x => x.Id == id, cancellationToken);

        if (contract is null)
        {
            return ServiceResult<SubmitContractResponse>.Fail(
                StatusCodes.Status404NotFound,
                "Không tìm thấy hợp đồng",
                $"Không tìm thấy hợp đồng với Id '{id}'.",
                "CONTRACT_NOT_FOUND");
        }

        // Bước 12: Chống gửi trùng khi hợp đồng đã ở PendingApproval
        if (contract.Status == ContractStatus.PendingApproval)
        {
            return ServiceResult<SubmitContractResponse>.Ok(new SubmitContractResponse(
                contract.Id,
                contract.ContractNo,
                ContractStatus.PendingApproval,
                ContractStatus.PendingApproval,
                AlreadySubmitted: true,
                Message: "Hợp đồng đã được gửi trình duyệt trước đó (PendingApproval); không tạo thêm lần xử lý trùng."));
        }

        // CTR-03: Chỉ chuyển từ Draft sang PendingApproval (không chuyển thẳng Draft -> Approved)
        if (!ContractRules.CanTransition(contract.Status, ContractStatus.PendingApproval))
        {
            return ServiceResult<SubmitContractResponse>.Fail(
                StatusCodes.Status409Conflict,
                "Trạng thái hợp đồng không hợp lệ để gửi trình duyệt (CTR-03)",
                $"Hợp đồng đang ở trạng thái '{contract.Status}', chỉ hợp đồng 'Draft' mới được gửi trình duyệt.",
                "CTR_03_INVALID_TRANSITION");
        }

        // CTR-02: Kiểm tra Customer hợp lệ, ngày hiệu lực và nội dung/tệp bắt buộc
        var errors = ContractRules.ValidateForSubmit(contract);
        if (errors.Count > 0)
        {
            return ServiceResult<SubmitContractResponse>.Fail(
                StatusCodes.Status400BadRequest,
                "Hợp đồng chưa đủ điều kiện gửi trình duyệt (CTR-02)",
                string.Join(" ", errors),
                "CTR_02_VALIDATION_FAILED");
        }

        // Cập nhật nguyên tử có điều kiện Status == Draft để chống race condition khi submit đồng thời
        var updatedRows = await db.Contracts
            .Where(x => x.Id == id && x.Status == ContractStatus.Draft)
            .ExecuteUpdateAsync(
                setters => setters.SetProperty(x => x.Status, ContractStatus.PendingApproval),
                cancellationToken);

        if (updatedRows == 0)
        {
            var currentStatus = await db.Contracts.AsNoTracking()
                .Where(x => x.Id == id)
                .Select(x => (ContractStatus?)x.Status)
                .SingleOrDefaultAsync(cancellationToken);

            if (currentStatus == ContractStatus.PendingApproval)
            {
                return ServiceResult<SubmitContractResponse>.Ok(new SubmitContractResponse(
                    contract.Id,
                    contract.ContractNo,
                    ContractStatus.PendingApproval,
                    ContractStatus.PendingApproval,
                    AlreadySubmitted: true,
                    Message: "Hợp đồng đã được gửi trình duyệt trước đó (PendingApproval); không tạo thêm lần xử lý trùng."));
            }

            return ServiceResult<SubmitContractResponse>.Fail(
                StatusCodes.Status409Conflict,
                "Trạng thái hợp đồng không hợp lệ để gửi trình duyệt (CTR-03)",
                $"Hợp đồng đang ở trạng thái '{currentStatus?.ToString() ?? "Unknown"}', chỉ hợp đồng 'Draft' mới được gửi trình duyệt.",
                "CTR_03_INVALID_TRANSITION");
        }

        return ServiceResult<SubmitContractResponse>.Ok(new SubmitContractResponse(
            contract.Id,
            contract.ContractNo,
            ContractStatus.Draft,
            ContractStatus.PendingApproval,
            AlreadySubmitted: false,
            Message: "Gửi hợp đồng trình duyệt thành công."));
    }

    private static string? NormalizeOptional(string? value)
        => string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}
