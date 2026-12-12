using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using QTKD.Api.Domain;
using QTKD.Api.DTOs;

namespace QTKD.Tests.Integration;

public sealed class QtkdApiIntegrationTests : IClassFixture<QtkdWebApplicationFactory>, IAsyncLifetime
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter(allowIntegerValues: false) }
    };

    private readonly QtkdWebApplicationFactory _factory;
    private readonly HttpClient _client;

    public QtkdApiIntegrationTests(QtkdWebApplicationFactory factory)
    {
        _factory = factory;
        _client = factory.CreateClient();
    }

    public Task InitializeAsync() => _factory.ResetDatabaseAsync();
    public Task DisposeAsync() => Task.CompletedTask;

    [Fact]
    public async Task TC01_CreateValidCustomer_Returns201_AndPersistsInDatabase()
    {
        var request = new CreateCustomerRequest(
            Code: "KH-TC01",
            Name: "Công ty Minh Phát TC01",
            TaxCode: "0312345678",
            Address: "TP.HCM",
            RepresentativeName: "Nguyễn Văn A",
            ContactInfo: "0901234567");

        var response = await _client.PostAsJsonAsync("/api/customers", request);

        // 1. Kiểm tra HTTP Status
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        Assert.NotNull(response.Headers.Location);

        // 2. Kiểm tra nội dung trả về
        var body = await response.Content.ReadFromJsonAsync<CustomerDetailDto>(JsonOptions);
        Assert.NotNull(body);
        Assert.Equal("KH-TC01", body.Code);
        Assert.Equal("Công ty Minh Phát TC01", body.Name);
        Assert.Equal(CustomerStatus.Active, body.Status);

        // 3. Kiểm tra dữ liệu thực tế trong DB qtkd_test
        await using var db = _factory.CreateDbContext();
        var saved = await db.Customers.AsNoTracking().SingleOrDefaultAsync(x => x.Id == body.Id);
        Assert.NotNull(saved);
        Assert.Equal("KH-TC01", saved.Code);
        Assert.Equal("Công ty Minh Phát TC01", saved.Name);
        Assert.Equal(CustomerStatus.Active, saved.Status);
    }

    [Fact]
    public async Task TC02_CreateCustomerMissingRequiredFields_Returns400_AndDoesNotPersist()
    {
        var request = new CreateCustomerRequest(
            Code: "KH-TC02",
            Name: "   ",
            TaxCode: null,
            Address: null,
            RepresentativeName: null,
            ContactInfo: null);

        var response = await _client.PostAsJsonAsync("/api/customers", request);

        // 1. HTTP Status
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);

        // 2. Nội dung lỗi ProblemDetails
        var problem = await response.Content.ReadFromJsonAsync<ProblemDetails>(JsonOptions);
        Assert.NotNull(problem);
        Assert.Equal(400, problem.Status);
        Assert.Equal("CUSTOMER_NAME_REQUIRED", GetProblemCode(problem));

        // 3. DB không có bản ghi nào được tạo
        await using var db = _factory.CreateDbContext();
        Assert.Equal(0, await db.Customers.CountAsync());
    }

    [Fact]
    public async Task TC03_UpdateDraftContract_Returns200_AndUpdatesDatabase()
    {
        var customer = await CreateCustomerAsync("KH-TC03", "Công ty TC03");
        var contract = await CreateDraftContractAsync("HD-TC03", customer.Id, serviceTerms: null);

        var updateRequest = new UpdateContractRequest(
            StartDate: new DateOnly(2026, 12, 1),
            EndDate: new DateOnly(2027, 11, 30),
            Value: 200_000_000m,
            PaymentTerms: "Chuyển khoản 30 ngày",
            ServiceTerms: "Điều khoản dịch vụ đã bổ sung",
            Attachments: [new CreateAttachmentRequest("hd-tc03.pdf", "contracts/hd-tc03.pdf")]);

        var response = await _client.PutAsJsonAsync($"/api/contracts/{contract.Id}", updateRequest);

        // 1. HTTP Status
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        // 2. Nội dung trả về
        var updated = await response.Content.ReadFromJsonAsync<ContractDetailDto>(JsonOptions);
        Assert.NotNull(updated);
        Assert.Equal(ContractStatus.Draft, updated.Status);
        Assert.Equal("Điều khoản dịch vụ đã bổ sung", updated.ServiceTerms);
        Assert.Single(updated.Attachments);

        // 3. Dữ liệu trong DB
        await using var db = _factory.CreateDbContext();
        var saved = await db.Contracts.Include(x => x.Attachments).AsNoTracking()
            .SingleAsync(x => x.Id == contract.Id);
        Assert.Equal(200_000_000m, saved.Value);
        Assert.Equal("Điều khoản dịch vụ đã bổ sung", saved.ServiceTerms);
        Assert.Single(saved.Attachments);
    }

    [Fact]
    public async Task TC04_UpdatePendingApprovalContract_Returns409_AndPreservesDatabase()
    {
        var customer = await CreateCustomerAsync("KH-TC04", "Công ty TC04");
        var contract = await CreateCompleteDraftContractAsync("HD-TC04", customer.Id);

        var submitResp = await _client.PostAsync($"/api/contracts/{contract.Id}/submit", null);
        Assert.Equal(HttpStatusCode.OK, submitResp.StatusCode);

        var updateRequest = new UpdateContractRequest(
            StartDate: new DateOnly(2026, 12, 1),
            EndDate: new DateOnly(2027, 11, 30),
            Value: 999_999_999m,
            PaymentTerms: "Thay đổi trái phép",
            ServiceTerms: "Nội dung mới không hợp lệ",
            Attachments: null);

        var response = await _client.PutAsJsonAsync($"/api/contracts/{contract.Id}", updateRequest);

        // 1. HTTP Status
        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);

        // 2. Nội dung lỗi CTR-01
        var problem = await response.Content.ReadFromJsonAsync<ProblemDetails>(JsonOptions);
        Assert.NotNull(problem);
        Assert.Equal("CTR_01_INVALID_STATUS", GetProblemCode(problem));

        // 3. Dữ liệu trong DB giữ nguyên
        await using var db = _factory.CreateDbContext();
        var saved = await db.Contracts.AsNoTracking().SingleAsync(x => x.Id == contract.Id);
        Assert.Equal(ContractStatus.PendingApproval, saved.Status);
        Assert.NotEqual(999_999_999m, saved.Value);
        Assert.NotEqual("Nội dung mới không hợp lệ", saved.ServiceTerms);
    }

    [Fact]
    public async Task TC05_SubmitContractMissingCtr02Conditions_Returns400_AndRemainsDraft()
    {
        var customer = await CreateCustomerAsync("KH-TC05", "Công ty TC05");
        var contract = await CreateDraftContractAsync("HD-TC05", customer.Id, serviceTerms: null);

        var response = await _client.PostAsync($"/api/contracts/{contract.Id}/submit", null);

        // 1. HTTP Status
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);

        // 2. Nội dung lỗi CTR-02
        var problem = await response.Content.ReadFromJsonAsync<ProblemDetails>(JsonOptions);
        Assert.NotNull(problem);
        Assert.Equal("CTR_02_VALIDATION_FAILED", GetProblemCode(problem));

        // 3. DB vẫn giữ trạng thái Draft
        await using var db = _factory.CreateDbContext();
        var saved = await db.Contracts.AsNoTracking().SingleAsync(x => x.Id == contract.Id);
        Assert.Equal(ContractStatus.Draft, saved.Status);
    }

    [Fact]
    public async Task TC06_SubmitValidContract_Returns200_AndTransitionsToPendingApproval()
    {
        var customer = await CreateCustomerAsync("KH-TC06", "Công ty TC06");
        var contract = await CreateCompleteDraftContractAsync("HD-TC06", customer.Id);

        var response = await _client.PostAsync($"/api/contracts/{contract.Id}/submit", null);

        // 1. HTTP Status
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        // 2. Nội dung trả về
        var body = await response.Content.ReadFromJsonAsync<SubmitContractResponse>(JsonOptions);
        Assert.NotNull(body);
        Assert.Equal(ContractStatus.Draft, body.PreviousStatus);
        Assert.Equal(ContractStatus.PendingApproval, body.CurrentStatus);
        Assert.False(body.AlreadySubmitted);

        // 3. DB đã chuyển sang PendingApproval
        await using var db = _factory.CreateDbContext();
        var saved = await db.Contracts.AsNoTracking().SingleAsync(x => x.Id == contract.Id);
        Assert.Equal(ContractStatus.PendingApproval, saved.Status);
    }

    [Fact]
    public async Task TC07_AttemptDraftDirectlyToApproved_Returns409_AndRemainsDraft()
    {
        var customer = await CreateCustomerAsync("KH-TC07", "Công ty TC07");
        var contract = await CreateCompleteDraftContractAsync("HD-TC07", customer.Id);

        var updateRequest = new UpdateContractRequest(
            StartDate: contract.StartDate,
            EndDate: contract.EndDate,
            Value: contract.Value,
            PaymentTerms: contract.PaymentTerms,
            ServiceTerms: contract.ServiceTerms,
            Attachments: null,
            Status: ContractStatus.Approved);

        var response = await _client.PutAsJsonAsync($"/api/contracts/{contract.Id}", updateRequest, JsonOptions);

        // 1. HTTP Status
        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);

        // 2. Nội dung lỗi CTR-03
        var problem = await response.Content.ReadFromJsonAsync<ProblemDetails>(JsonOptions);
        Assert.NotNull(problem);
        Assert.Equal("CTR_03_INVALID_TRANSITION", GetProblemCode(problem));

        // 3. DB vẫn là Draft, không chuyển sang Approved
        await using var db = _factory.CreateDbContext();
        var saved = await db.Contracts.AsNoTracking().SingleAsync(x => x.Id == contract.Id);
        Assert.Equal(ContractStatus.Draft, saved.Status);
    }

    [Fact]
    public async Task TC08_SubmitContractTwice_IsIdempotent_AndCreatesNoDuplicateState()
    {
        var customer = await CreateCustomerAsync("KH-TC08", "Công ty TC08");
        var contract = await CreateCompleteDraftContractAsync("HD-TC08", customer.Id);

        var firstResponse = await _client.PostAsync($"/api/contracts/{contract.Id}/submit", null);
        Assert.Equal(HttpStatusCode.OK, firstResponse.StatusCode);
        var firstBody = await firstResponse.Content.ReadFromJsonAsync<SubmitContractResponse>(JsonOptions);
        Assert.False(firstBody!.AlreadySubmitted);

        var secondResponse = await _client.PostAsync($"/api/contracts/{contract.Id}/submit", null);

        // 1. HTTP Status
        Assert.Equal(HttpStatusCode.OK, secondResponse.StatusCode);

        // 2. Nội dung trả về báo đã gửi trước đó
        var secondBody = await secondResponse.Content.ReadFromJsonAsync<SubmitContractResponse>(JsonOptions);
        Assert.NotNull(secondBody);
        Assert.True(secondBody.AlreadySubmitted);
        Assert.Equal(ContractStatus.PendingApproval, secondBody.PreviousStatus);
        Assert.Equal(ContractStatus.PendingApproval, secondBody.CurrentStatus);

        // 3. DB chỉ có đúng 1 bản ghi ở trạng thái PendingApproval
        await using var db = _factory.CreateDbContext();
        var contracts = await db.Contracts.AsNoTracking().Where(x => x.Id == contract.Id).ToListAsync();
        Assert.Single(contracts);
        Assert.Equal(ContractStatus.PendingApproval, contracts[0].Status);
    }

    [Fact]
    public async Task TC08_ConcurrentSubmitRequests_OnlyOneTransitions_AndSecondReturnsAlreadySubmitted()
    {
        var customer = await CreateCustomerAsync("KH-TC08-CONC", "Công ty TC08 Đồng Thời");
        var contract = await CreateCompleteDraftContractAsync("HD-TC08-CONC", customer.Id);

        using var client1 = _factory.CreateClient();
        using var client2 = _factory.CreateClient();

        var responses = await Task.WhenAll(
            client1.PostAsync($"/api/contracts/{contract.Id}/submit", null),
            client2.PostAsync($"/api/contracts/{contract.Id}/submit", null));

        // 1. Cả hai request đều trả 200 OK
        Assert.All(responses, r => Assert.Equal(HttpStatusCode.OK, r.StatusCode));

        // 2. Đúng 1 request thực hiện chuyển Draft -> PendingApproval (alreadySubmitted = false)
        //    và đúng 1 request nhận alreadySubmitted = true
        var bodies = await Task.WhenAll(
            responses[0].Content.ReadFromJsonAsync<SubmitContractResponse>(JsonOptions),
            responses[1].Content.ReadFromJsonAsync<SubmitContractResponse>(JsonOptions));

        Assert.All(bodies, b => Assert.NotNull(b));
        Assert.Single(bodies, b => b is { AlreadySubmitted: false, PreviousStatus: ContractStatus.Draft, CurrentStatus: ContractStatus.PendingApproval });
        Assert.Single(bodies, b => b is { AlreadySubmitted: true, PreviousStatus: ContractStatus.PendingApproval, CurrentStatus: ContractStatus.PendingApproval });

        // 3. DB ở trạng thái PendingApproval
        await using var db = _factory.CreateDbContext();
        var saved = await db.Contracts.AsNoTracking().SingleAsync(x => x.Id == contract.Id);
        Assert.Equal(ContractStatus.PendingApproval, saved.Status);
    }

    private async Task<CustomerDetailDto> CreateCustomerAsync(string code, string name)
    {
        var resp = await _client.PostAsJsonAsync("/api/customers", new CreateCustomerRequest(
            code, name, "0312345678", "TP.HCM", "Đại diện", "0901234567"));
        resp.EnsureSuccessStatusCode();
        return (await resp.Content.ReadFromJsonAsync<CustomerDetailDto>(JsonOptions))!;
    }

    private async Task<ContractDetailDto> CreateDraftContractAsync(string contractNo, Guid customerId, string? serviceTerms)
    {
        var resp = await _client.PostAsJsonAsync("/api/contracts", new CreateContractRequest(
            contractNo,
            customerId,
            new DateOnly(2026, 12, 1),
            new DateOnly(2027, 11, 30),
            150_000_000m,
            "Thanh toán 30 ngày",
            serviceTerms));
        resp.EnsureSuccessStatusCode();
        return (await resp.Content.ReadFromJsonAsync<ContractDetailDto>(JsonOptions))!;
    }

    private async Task<ContractDetailDto> CreateCompleteDraftContractAsync(string contractNo, Guid customerId)
    {
        var draft = await CreateDraftContractAsync(contractNo, customerId, "Điều khoản dịch vụ đầy đủ");
        var updateResp = await _client.PutAsJsonAsync($"/api/contracts/{draft.Id}", new UpdateContractRequest(
            draft.StartDate,
            draft.EndDate,
            draft.Value,
            draft.PaymentTerms,
            "Điều khoản dịch vụ đầy đủ",
            [new CreateAttachmentRequest($"{contractNo}.pdf", $"contracts/{contractNo}.pdf")]));
        updateResp.EnsureSuccessStatusCode();
        return (await updateResp.Content.ReadFromJsonAsync<ContractDetailDto>(JsonOptions))!;
    }

    private static string? GetProblemCode(ProblemDetails problem)
        => problem.Extensions.TryGetValue("code", out var value)
            ? value?.ToString()
            : null;
}
