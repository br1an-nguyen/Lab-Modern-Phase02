using QTKD.Api.Domain;

namespace QTKD.Tests.Unit;

public sealed class ContractRulesTests
{
    // --- CTR-01: Chỉ cho sửa hợp đồng ở Draft hoặc RevisionRequested ---

    [Theory]
    [InlineData(ContractStatus.Draft)]
    [InlineData(ContractStatus.RevisionRequested)]
    public void CTR01_CanEdit_ReturnsTrue_ForDraftAndRevisionRequested(ContractStatus status)
    {
        Assert.True(ContractRules.CanEdit(status));
    }

    [Theory]
    [InlineData(ContractStatus.PendingApproval)]
    [InlineData(ContractStatus.Approved)]
    [InlineData(ContractStatus.Active)]
    [InlineData(ContractStatus.Rejected)]
    [InlineData(ContractStatus.Cancelled)]
    [InlineData(ContractStatus.Expired)]
    public void CTR01_CanEdit_ReturnsFalse_ForLockedStatuses(ContractStatus status)
    {
        Assert.False(ContractRules.CanEdit(status));
    }

    // --- CTR-02: Chỉ gửi khi Customer, ngày hiệu lực, nội dung/tệp bắt buộc hợp lệ ---

    [Fact]
    public void CTR02_ValidateForSubmit_ReturnsNoErrors_WhenAllConditionsAreValid()
    {
        var contract = CreateValidDraftContract();

        var errors = ContractRules.ValidateForSubmit(contract);

        Assert.Empty(errors);
    }

    [Fact]
    public void CTR02_ValidateForSubmit_ReturnsError_WhenCustomerIsInactive()
    {
        var contract = CreateValidDraftContract();
        contract.Customer.Status = CustomerStatus.Inactive;

        var errors = ContractRules.ValidateForSubmit(contract);

        Assert.Contains(errors, e => e.Contains("Active", StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public void CTR02_ValidateForSubmit_ReturnsError_WhenDatesAreInvalidOrMissing()
    {
        var contract = CreateValidDraftContract();
        contract.StartDate = new DateOnly(2027, 1, 1);
        contract.EndDate = new DateOnly(2026, 12, 31);

        var errors = ContractRules.ValidateForSubmit(contract);

        Assert.Contains(errors, e => e.Contains("StartDate", StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public void CTR02_ValidateForSubmit_ReturnsError_WhenServiceTermsOrAttachmentsMissing()
    {
        var contract = CreateValidDraftContract();
        contract.ServiceTerms = "   ";
        contract.Attachments.Clear();

        var errors = ContractRules.ValidateForSubmit(contract);

        Assert.Equal(2, errors.Count);
        Assert.Contains(errors, e => e.Contains("ServiceTerms", StringComparison.OrdinalIgnoreCase));
        Assert.Contains(errors, e => e.Contains("ContractAttachment", StringComparison.OrdinalIgnoreCase));
    }

    // --- CTR-03: Không được chuyển Draft thẳng sang Approved ---

    [Fact]
    public void CTR03_CanTransition_AllowsDraftToPendingApproval()
    {
        Assert.True(ContractRules.CanTransition(ContractStatus.Draft, ContractStatus.PendingApproval));
    }

    [Fact]
    public void CTR03_CanTransition_RejectsDraftDirectlyToApproved()
    {
        Assert.False(ContractRules.CanTransition(ContractStatus.Draft, ContractStatus.Approved));
    }

    [Fact]
    public void CTR03_CanTransition_RejectsApprovedToPendingApproval()
    {
        Assert.False(ContractRules.CanTransition(ContractStatus.Approved, ContractStatus.PendingApproval));
    }

    private static Contract CreateValidDraftContract() => new()
    {
        Id = Guid.NewGuid(),
        ContractNo = "HD-UNIT-001",
        CustomerId = Guid.NewGuid(),
        StartDate = new DateOnly(2026, 12, 1),
        EndDate = new DateOnly(2027, 11, 30),
        Status = ContractStatus.Draft,
        ServiceTerms = "Điều khoản dịch vụ đầy đủ",
        Customer = new Customer
        {
            Id = Guid.NewGuid(),
            Code = "KH-UNIT-01",
            Name = "Công ty Unit Test",
            Status = CustomerStatus.Active
        },
        Attachments =
        [
            new ContractAttachment
            {
                Id = Guid.NewGuid(),
                FileName = "hop-dong.pdf",
                StorageKey = "contracts/hop-dong.pdf"
            }
        ]
    };
}
