# QTKD Thực hành Phase 2

Repository thực hành xây dựng hệ thống Quản trị kinh doanh (QTKD) bằng ASP.NET Core Web API, Entity Framework Core, PostgreSQL và xUnit. Một solution duy nhất (`QTKD.sln`) được sử dụng xuyên suốt tuần 05–07.

## Báo cáo thực hành

- [Tuần 05 — Xây dựng nền tảng QTKD](Week05_report/README.md)
- [Tuần 06 — Lập trình chức năng & Quy tắc nghiệp vụ](Week06_report/README.md)
- [Tuần 07 — Kiểm thử tự động (xUnit), sửa lỗi & hoàn thiện](Week07_report/README.md)

## Cấu trúc repository

```text
QTKD.sln                    Solution QTKD (API + Tests)
src/QTKD.Api/               Mã nguồn Web API, Domain/ContractRules, Services và EF Core migrations
tests/QTKD.Tests/           Project kiểm thử xUnit (Unit/ và Integration/)
docs/                       Tài liệu đặc tả, thiết kế API tuần 05–06 và Postman collection
Week05_report/              Báo cáo tuần 05, diagram và minh chứng
Week06_report/              Báo cáo tuần 06 và minh chứng demo
Week07_report/              Báo cáo tuần 07 và file kết quả kiểm thử (.trx)
global.json                 Phiên bản .NET SDK (10.0.403)
dotnet-tools.json           Công cụ dotnet-ef cục bộ
```

## Hướng dẫn chạy lại toàn bộ hệ thống (Clone → Cấu hình → Migration → API → Test)

### 1. Khôi phục công cụ và build solution

```powershell
dotnet tool restore
dotnet restore QTKD.sln
dotnet build QTKD.sln --no-restore
```

### 2. Cấu hình chuỗi kết nối PostgreSQL cục bộ

Thay `MAT_KHAU_LOCAL` bằng mật khẩu PostgreSQL thực tế (không commit mật khẩu lên Git):

```powershell
$env:ASPNETCORE_ENVIRONMENT = 'Development'
dotnet user-secrets set 'ConnectionStrings:Qtkd' 'Host=localhost;Port=5432;Database=qtkd_dev;Username=postgres;Password=MAT_KHAU_LOCAL' --project src/QTKD.Api
dotnet user-secrets set 'ConnectionStrings:QtkdTest' 'Host=localhost;Port=5432;Database=qtkd_test;Username=postgres;Password=MAT_KHAU_LOCAL' --project tests/QTKD.Tests
```

> **Lưu ý cho kiểm thử tự động:** Integration test bắt buộc cấu hình tường minh `ConnectionStrings:QtkdTest` (qua User Secrets của `tests/QTKD.Tests` hoặc biến môi trường `ConnectionStrings__QtkdTest`) trỏ tới **đúng database `qtkd_test`** — không tự suy ra từ `ConnectionStrings:Qtkd` và từ chối mọi tên database khác (như `qtkd_dev`, `latest`). Khuyến nghị dùng tài khoản PostgreSQL chỉ có quyền trên `qtkd_test`.

### 3. Cập nhật database, nạp dữ liệu mẫu và chạy API

```powershell
dotnet ef database update --project src/QTKD.Api
dotnet run --project src/QTKD.Api -- --seed
dotnet run --project src/QTKD.Api
```

API lắng nghe tại `http://localhost:5080`.

### 4. Chạy bộ kiểm thử tự động (Unit + Integration)

```powershell
dotnet test QTKD.sln --logger "trx;LogFileName=week07-test-results.trx" --results-directory Week07_report/evidence
```
