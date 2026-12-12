namespace QTKD.Api.Domain;

public static class ContractRules
{
    /// <summary>
    /// CTR-01: Chỉ cho phép sửa hợp đồng khi đang ở Draft hoặc RevisionRequested.
    /// </summary>
    public static bool CanEdit(ContractStatus status)
        => status is ContractStatus.Draft or ContractStatus.RevisionRequested;

    /// <summary>
    /// CTR-03: Không được chuyển thẳng Draft sang Approved.
    /// Trong phạm vi Phase 2, Draft chỉ được chuyển sang PendingApproval.
    /// </summary>
    public static bool CanTransition(ContractStatus from, ContractStatus to)
    {
        if (from == to)
        {
            return true;
        }

        return from == ContractStatus.Draft && to == ContractStatus.PendingApproval;
    }

    /// <summary>
    /// CTR-02: Chỉ gửi khi Customer hợp lệ (Active), ngày hiệu lực hợp lệ (StartDate &lt;= EndDate),
    /// và đầy đủ nội dung (ServiceTerms) cùng tệp đính kèm bắt buộc (ContractAttachment).
    /// </summary>
    public static IReadOnlyList<string> ValidateForSubmit(Contract contract)
    {
        var errors = new List<string>();

        if (contract.Customer is null || contract.Customer.Status != CustomerStatus.Active)
        {
            errors.Add("Khách hàng không ở trạng thái Active.");
        }

        if (!contract.StartDate.HasValue || !contract.EndDate.HasValue || contract.StartDate.Value > contract.EndDate.Value)
        {
            errors.Add("Ngày hiệu lực (StartDate, EndDate) phải đầy đủ và StartDate <= EndDate.");
        }

        if (string.IsNullOrWhiteSpace(contract.ServiceTerms))
        {
            errors.Add("Thiếu nội dung điều khoản dịch vụ (ServiceTerms).");
        }

        if (contract.Attachments is null || contract.Attachments.Count == 0)
        {
            errors.Add("Thiếu tệp đính kèm bắt buộc (ContractAttachment).");
        }

        return errors;
    }
}
