# QTKD Thực hành Phase 2

Repository thực hành xây dựng hệ thống Quản trị kinh doanh (QTKD) bằng ASP.NET Core Web API, Entity Framework Core, PostgreSQL và xUnit. Một solution duy nhất (`QTKD.sln`) được sử dụng xuyên suốt tuần 05–07.

## Báo cáo thực hành

- [Tuần 05 — Xây dựng nền tảng QTKD](docs/Week05_report/README.md)
- [Tuần 06 — Lập trình chức năng &amp; Quy tắc nghiệp vụ](docs/Week06_report/README.md)
- [Tuần 07 — Kiểm thử tự động (xUnit), sửa lỗi &amp; hoàn thiện](docs/Week07_report/README.md)

## Cấu trúc repository

```text
QTKD.sln                    Solution QTKD (API + Tests)
src/QTKD.Api/               Mã nguồn Web API, Domain/ContractRules, Services và EF Core migrations
tests/QTKD.Tests/           Project kiểm thử xUnit (Unit/ và Integration/)
docs/                       Tài liệu đặc tả, thiết kế API tuần 05–06 và Postman collection
docs/Week05_report/              Báo cáo tuần 05, diagram và minh chứng
docs/Week06_report/              Báo cáo tuần 06 và minh chứng demo
docs/Week07_report/              Báo cáo tuần 07 và file kết quả kiểm thử (.trx)
global.json                 Phiên bản .NET SDK (10.0.403)
dotnet-tools.json           Công cụ dotnet-ef cục bộ
```

## Hướng dẫn run

Hướng dẫn này dùng **PowerShell 7 trên Windows**, Git, .NET SDK `10.0.403` (xem `global.json`) và PostgreSQL 18. Thay đường dẫn PostgreSQL nếu máy cài ở vị trí khác. Người clone tự đặt mật khẩu; không cần file credential hoặc script từ máy khác.

### 1. Clone và build

Chọn thư mục đích chưa tồn tại. Nếu đã clone, chỉ cần chuyển vào thư mục đó.

```powershell
git clone https://github.com/br1an-nguyen/Lab-Modern-Phase02.git D:\Lab-Modern-Phase02-Video
Set-Location D:\Lab-Modern-Phase02-Video
dotnet tool restore
dotnet restore QTKD.sln
dotnet build QTKD.sln --no-restore
```

Kết quả: `QTKD.Api` và `QTKD.Tests` đều build thành công. Repo đã chứa migration; **không tạo migration mới** khi demo.

### 2. Cấu hình PostgreSQL hiện có

Dùng PostgreSQL ở `localhost:5432`. Database **`qtkd_demo`** dành cho API; database **`qtkd_test`** chỉ dành cho test tuần 07 và sẽ được tạo ở mục 6.

Trong **cửa sổ PowerShell thứ nhất**, thay cả hai chữ `matkhau` bằng mật khẩu PostgreSQL của máy đang clone. Đây là giá trị ví dụ, không phải mật khẩu mặc định. Thay `$pgBin` nếu PostgreSQL được cài ở đường dẫn khác.

```powershell
$pgBin = 'C:\Program Files\PostgreSQL\18\bin'
$env:ASPNETCORE_ENVIRONMENT = 'Development'
$env:ConnectionStrings__Qtkd = "Host=localhost;Port=5432;Database=qtkd_demo;Username=postgres;Password=matkhau"
$env:ConnectionStrings__QtkdTest = "Host=localhost;Port=5432;Database=qtkd_test;Username=postgres;Password=matkhau"
```

Kiểm tra kết nối và tạo `qtkd_demo` nếu chưa có. `psql`/`createdb` sẽ hỏi mật khẩu PostgreSQL khi cần; dùng cùng mật khẩu đã thay ở trên.

```powershell
& "$pgBin\psql.exe" -X -h localhost -p 5432 -U postgres -d postgres -At -c 'SELECT 1;'
if ($LASTEXITCODE -ne 0) { throw 'Không kết nối được PostgreSQL trên cổng 5432.' }

$exists = & "$pgBin\psql.exe" -X -h localhost -p 5432 -U postgres -d postgres -At -c "SELECT 1 FROM pg_database WHERE datname = 'qtkd_demo';"
if ($LASTEXITCODE -ne 0) { throw 'Không kiểm tra được database qtkd_demo.' }
if ($exists -ne '1') {
    & "$pgBin\createdb.exe" -h localhost -p 5432 -U postgres qtkd_demo
    if ($LASTEXITCODE -ne 0) { throw 'Không tạo được database qtkd_demo.' }
}
```

Hai biến `ConnectionStrings__Qtkd` và `ConnectionStrings__QtkdTest` chỉ có hiệu lực trong cửa sổ này; không ghi mật khẩu vào Git. Nếu mở PowerShell mới để chạy EF hoặc test, gán lại hai biến môi trường; cửa sổ thứ hai dùng để gọi HTTP không cần mật khẩu.

### 3. Migration và seed

Trong cửa sổ thứ nhất, sau khi cấu hình:

```powershell
dotnet ef database update --project src/QTKD.Api
dotnet run --project src/QTKD.Api -- --seed
```

Kết quả: migration `InitialCreate` tạo schema trong `qtkd_demo`; seeder nạp dữ liệu mẫu. Nếu dùng lại database, EF không áp dụng migration đã có lần nữa và seeder giữ bản ghi mẫu hiện có.

### 4. Demo tuần 05 — nền tảng và API GET

Chạy API trong **cửa sổ thứ nhất**.

```powershell
$env:ASPNETCORE_URLS = 'http://localhost:5082'
dotnet run --project src/QTKD.Api --no-launch-profile
```

Giữ API chạy. Mở **cửa sổ PowerShell thứ hai** để gọi HTTP; cửa sổ này không cần mật khẩu:

```powershell
$baseUrl = 'http://localhost:5082'
Invoke-RestMethod "$baseUrl/api/customers" | Format-Table code, name, status
Invoke-RestMethod "$baseUrl/api/contracts/33333333-3333-4333-8333-333333333333" |
    Select-Object contractNo, status, serviceTerms
```

Kết quả: danh sách có ít nhất hai khách hàng mẫu `KH-MP`, `KH-AB` ở trạng thái `Active`; hợp đồng `HD-2026-018` ở trạng thái `Draft`. Trên máy đã có dữ liệu từ lượt demo trước, danh sách có thể có thêm bản ghi.

### 5. Demo tuần 06 — quy tắc hợp đồng và Submit

Trong **cửa sổ thứ hai** (API vẫn chạy), dán và chạy cả khối dưới đây một lần. Khối lệnh dùng được với Windows PowerShell 5.1; nếu một bước tạo dữ liệu thất bại, các bước sau sẽ không chạy:

```powershell
$previousErrorActionPreference = $ErrorActionPreference
try {
    $ErrorActionPreference = 'Stop'
    $runId = Get-Date -Format 'yyyyMMddHHmmss'
    $customerBody = @{ code = "KH-W06-$runId"; name = 'Công ty Demo Tuần 06'; address = 'TP. Hồ Chí Minh' } | ConvertTo-Json
    $customer = Invoke-RestMethod "$baseUrl/api/customers" -Method Post -ContentType 'application/json; charset=utf-8' -Body $customerBody
    Write-Host "`n1. Customer vừa tạo"
    $customer | Format-List id, code, name, status | Out-Host

    $contractBody = @{
        contractNo = "HD-W06-$runId"; customerId = $customer.id
        startDate = '2026-12-01'; endDate = '2027-11-30'; value = 150000000
        paymentTerms = 'Thanh toán trong 30 ngày'; serviceTerms = $null
    } | ConvertTo-Json
    $contract = Invoke-RestMethod "$baseUrl/api/contracts" -Method Post -ContentType 'application/json; charset=utf-8' -Body $contractBody
    Write-Host "`n2. Contract mới ở trạng thái Draft"
    $contract | Format-List id, contractNo, status, serviceTerms | Out-Host

    try {
        Invoke-WebRequest "$baseUrl/api/contracts/$($contract.id)/submit" -Method Post -UseBasicParsing | Out-Null
        throw 'Submit thiếu điều kiện nhưng không trả HTTP 400.'
    } catch {
        $response = $_.Exception.Response
        if ($null -eq $response -or [int]$response.StatusCode -ne 400) { throw }
        Write-Host "`n3. Submit thiếu điều kiện (HTTP $([int]$response.StatusCode) như dự kiến)"
        if ($_.ErrorDetails.Message) {
            Write-Host $_.ErrorDetails.Message
        } else {
            $reader = New-Object System.IO.StreamReader($response.GetResponseStream())
            try { Write-Host $reader.ReadToEnd() } finally { $reader.Dispose() }
        }
    }

    $updateBody = @{
        startDate = '2026-12-01'; endDate = '2027-11-30'; value = 150000000
        paymentTerms = 'Thanh toán trong 30 ngày'
        serviceTerms = 'Cung cấp dịch vụ bốc xếp và lưu kho.'
        attachments = @(@{ fileName = 'hop-dong-demo-w06.pdf'; storageKey = 'contracts/hop-dong-demo-w06.pdf' })
    } | ConvertTo-Json -Depth 5
    $updated = Invoke-RestMethod "$baseUrl/api/contracts/$($contract.id)" -Method Put -ContentType 'application/json; charset=utf-8' -Body $updateBody
    Write-Host "`n4. Contract sau PUT"
    $updated | Select-Object contractNo, status, serviceTerms, @{Name='attachmentCount'; Expression={$_.attachments.Count}} | Format-List | Out-Host

    $submitted = Invoke-RestMethod "$baseUrl/api/contracts/$($contract.id)/submit" -Method Post
    Write-Host "`n5. Submit sau khi bổ sung"
    $submitted | Format-List previousStatus, currentStatus, alreadySubmitted | Out-Host
    $submittedAgain = Invoke-RestMethod "$baseUrl/api/contracts/$($contract.id)/submit" -Method Post
    Write-Host "`n6. Submit lặp"
    $submittedAgain | Format-List currentStatus, alreadySubmitted | Out-Host
} finally {
    $ErrorActionPreference = $previousErrorActionPreference
}
```

Kết quả: tạo Customer và Contract trả `201`; lần Submit thiếu điều kiện trả `400` với `CTR_02_VALIDATION_FAILED`; sau PUT, Submit chuyển `Draft` sang `PendingApproval`; Submit lặp trả `alreadySubmitted = true`. Có thể đối chiếu cùng `contract.id` bằng câu SQL trong [báo cáo tuần 06](docs/Week06_report/README.md).

### 6. Demo tuần 07 — Unit Test và Integration Test

Quay lại **cửa sổ thứ nhất**, nhấn `Ctrl+C` để dừng API; các biến môi trường của mục 2 vẫn có hiệu lực. Tạo database test riêng nếu chưa có, rồi chạy test:

```powershell
$exists = & "$pgBin\psql.exe" -X -h localhost -p 5432 -U postgres -d postgres -At -c "SELECT 1 FROM pg_database WHERE datname = 'qtkd_test';"
if ($LASTEXITCODE -ne 0) { throw 'Không kiểm tra được database qtkd_test.' }
if ($exists -ne '1') {
    & "$pgBin\createdb.exe" -h localhost -p 5432 -U postgres qtkd_test
    if ($LASTEXITCODE -ne 0) { throw 'Không tạo được database qtkd_test.' }
}
dotnet test QTKD.sln --logger 'trx;LogFileName=demo-tests.trx' --results-directory TestResults --verbosity quiet
```

Kết quả mong đợi của phiên bản hiện tại: **32 test đạt** (23 Unit, 9 Integration). Integration test dùng `qtkd_test` trên cổng `5432`, tự áp dụng migration và **dọn dữ liệu các bảng nghiệp vụ trong database test** giữa các test. Chỉ dùng database `qtkd_test` này cho test. Kết quả TRX mới ở `TestResults/demo-tests.trx`. Xem [báo cáo tuần 07](docs/Week07_report/README.md).
