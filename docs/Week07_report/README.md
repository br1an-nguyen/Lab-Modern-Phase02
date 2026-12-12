# Báo cáo thực hành tuần 07

**Đề tài:** Xây dựng hệ thống Quản trị kinh doanh QTKD
**Giai đoạn:** Phase 2, kiểm thử tự động (xUnit), sửa lỗi và hoàn thiện phiên bản ổn định

Tuần 07 tiếp tục trên chính mã nguồn tuần 05 và tuần 06 (`QTKD.sln`, `src/QTKD.Api`), xây dựng project kiểm thử xUnit riêng (`tests/QTKD.Tests`) tách biệt giữa **Unit Test** (quy tắc nghiệp vụ CTR-01, CTR-02, CTR-03) và **Integration Test** (gọi API thực qua `WebApplicationFactory<Program>` kết hợp PostgreSQL kiểm thử riêng `qtkd_test`). Toàn bộ **23/23 test** đều đạt (Pass) và đã kiểm tra đầy đủ HTTP status, nội dung JSON trả về và dữ liệu lưu trong database.
Tuần 07 tiếp tục trên chính mã nguồn tuần 05 và tuần 06 (`QTKD.sln`, `src/QTKD.Api`), xây dựng project kiểm thử xUnit riêng (`tests/QTKD.Tests`) tách biệt giữa **Unit Test** (quy tắc nghiệp vụ CTR-01, CTR-02, CTR-03 và guard bảo vệ database kiểm thử) và **Integration Test** (gọi API thực qua `WebApplicationFactory<Program>` kết hợp PostgreSQL kiểm thử riêng `qtkd_test`). Toàn bộ **32/32 test** đều đạt (Pass) và đã kiểm tra đầy đủ HTTP status, nội dung JSON trả về và dữ liệu lưu trong database.

---

## 1 Mục tiêu và phạm vi

- Tạo project xUnit riêng [QTKD.Tests.csproj](../../tests/QTKD.Tests/QTKD.Tests.csproj), tham chiếu `src/QTKD.Api`, tách rõ `Unit/` và `Integration/`.
- Viết **Unit Test** cho **CTR-01, CTR-02, CTR-03**, mỗi quy tắc có ít nhất một trường hợp hợp lệ và một trường hợp bị từ chối.
- Viết **Integration Test** tự động hóa toàn bộ **TC01–TC08** trên database PostgreSQL riêng `qtkd_test` (có cơ chế chặn chạy nhầm trên `qtkd_dev`).
- Kiểm tra đồng thời cả **HTTP status code**, **JSON response body** và **trạng thái thực tế đọc lại từ PostgreSQL**.
- Ghi nhận lỗi phát hiện được trong quá trình kiểm thử, sửa lỗi và cập nhật [README.md](../../README.md).

---

## 2 Cấu trúc bộ kiểm thử (`tests/QTKD.Tests`)

| Thành phần                | File                                                                                                                                                   | Trách nhiệm                                                                                                                                                                                   |
| --------------------------- | ------------------------------------------------------------------------------------------------------------------------------------------------------ | ----------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------- |
| Quy tắc nghiệp vụ thuần | [ContractRules.cs](../../src/QTKD.Api/Domain/ContractRules.cs)                                                                                             | Tách logic `CTR-01`, `CTR-02`, `CTR-03` khỏi `DbContext` để kiểm thử đơn vị độc lập                                                                                         |
| Unit Tests (15 test)        | [ContractRulesTests.cs](../../tests/QTKD.Tests/Unit/ContractRulesTests.cs)                                                                                 | Kiểm thử `CanEdit` (CTR-01), `ValidateForSubmit` (CTR-02), `CanTransition` (CTR-03)                                                                                                     |
| Test Server & DB Fixture    | [QtkdWebApplicationFactory.cs](../../tests/QTKD.Tests/Integration/QtkdWebApplicationFactory.cs)                                                            | Khởi tạo `WebApplicationFactory<Program>`, chạy `MigrateAsync()` trên `qtkd_test`, chặn chạy trên `qtkd_dev`, dọn bảng giữa mỗi test                                         |
| Integration Tests (8 test)  | [QtkdApiIntegrationTests.cs](../../tests/QTKD.Tests/Integration/QtkdApiIntegrationTests.cs)                                                                | Tự động hóa toàn bộ `TC01–TC08`, đối chiếu HTTP Status + Response + DB `qtkd_test`                                                                                                |
| Unit Tests (23 test)        | [ContractRulesTests.cs](../../tests/QTKD.Tests/Unit/ContractRulesTests.cs), [TestDatabaseGuardTests.cs](../../tests/QTKD.Tests/Unit/TestDatabaseGuardTests.cs) | Kiểm thử `CanEdit` (CTR-01), `ValidateForSubmit` (CTR-02), `CanTransition` (CTR-03) và guard từ chối DB không phải `qtkd_test`                                                   |
| Test Server & DB Fixture    | [QtkdWebApplicationFactory.cs](../../tests/QTKD.Tests/Integration/QtkdWebApplicationFactory.cs)                                                            | Khởi tạo `WebApplicationFactory<Program>`, yêu cầu `ConnectionStrings:QtkdTest` trỏ đúng `qtkd_test` (không suy từ dev), chạy `MigrateAsync()` và dọn bảng giữa mỗi test |
| Integration Tests (9 test)  | [QtkdApiIntegrationTests.cs](../../tests/QTKD.Tests/Integration/QtkdApiIntegrationTests.cs)                                                                | Tự động hóa toàn bộ `TC01–TC08` (gồm cả gửi Submit đồng thời), đối chiếu HTTP Status + Response + DB `qtkd_test`                                                            |

---

## 3 Bảng kết quả kiểm thử TC01–TC08

Toàn bộ danh sách kiểm thử tối thiểu `TC01–TC08` đều đã được **tự động hóa 100%** bằng xUnit Integration Test:

| Mã            | Dữ liệu / Thao tác                                                          | Loại test               | Kết quả mong đợi                       | Kết quả thực tế                                                                                                                                                                 | Trạng thái   |
| -------------- | ------------------------------------------------------------------------------ | ------------------------ | ------------------------------------------ | ----------------------------------------------------------------------------------------------------------------------------------------------------------------------------------- | -------------- |
| **TC01** | Tạo Customer hợp lệ (`POST /api/customers`)                               | Tự động (Integration) | Tạo được và đọc lại từ DB         | `201 Created`, trả đúng DTO, đọc lại từ `db.Customers` khớp                                                                                                             | **Pass** |
| **TC02** | Tạo Customer thiếu `Name` bắt buộc                                       | Tự động (Integration) | Bị từ chối; có thông báo lỗi        | `400 Bad Request` (`CUSTOMER_NAME_REQUIRED`), DB có 0 bản ghi                                                                                                                 | **Pass** |
| **TC03** | Sửa Contract ở trạng thái `Draft` (`PUT /api/contracts/{id}`)          | Tự động (Integration) | Thành công khi dữ liệu hợp lệ        | `200 OK`, cập nhật `Value`, `ServiceTerms`, `Attachments` trong DB                                                                                                        | **Pass** |
| **TC04** | Sửa Contract đang ở `PendingApproval`                                     | Tự động (Integration) | Bị từ chối; dữ liệu giữ nguyên      | `409 Conflict` (`CTR_01_INVALID_STATUS`), DB giữ nguyên                                                                                                                       | **Pass** |
| **TC05** | Submit Contract thiếu điều kiện CTR-02 (`ServiceTerms` / `Attachment`) | Tự động (Integration) | Bị từ chối; vẫn là `Draft`          | `400 Bad Request` (`CTR_02_VALIDATION_FAILED`), DB vẫn là `Draft`                                                                                                           | **Pass** |
| **TC06** | Submit Contract hợp lệ (`POST /api/contracts/{id}/submit`)                 | Tự động (Integration) | Chuyển sang `PendingApproval`           | `200 OK`, `alreadySubmitted = false`, DB là `PendingApproval`                                                                                                                | **Pass** |
| **TC07** | Thử chuyển `Draft` thẳng sang `Approved`                                | Tự động (Integration) | Bị từ chối                              | `409 Conflict` (`CTR_03_INVALID_TRANSITION`), DB vẫn là `Draft`                                                                                                             | **Pass** |
| **TC08** | Submit lặp cùng một Contract đã ở `PendingApproval`                    | Tự động (Integration) | Không tạo thêm kết quả xử lý trùng | `200 OK`, `alreadySubmitted = true`, DB chỉ có 1 bản ghi `PendingApproval`                                                                                                 | **Pass** |
| **TC08** | Submit lặp tuần tự & **Submit đồng thời** cùng một Contract      | Tự động (Integration) | Không tạo thêm kết quả xử lý trùng | Tuần tự: lần 2 trả `alreadySubmitted = true`. Đồng thời (`Task.WhenAll`): đúng 1 request trả `alreadySubmitted = false`, 1 request trả `alreadySubmitted = true` | **Pass** |

---

## 4 Kết quả chạy `dotnet test` và minh chứng

Lệnh chạy kiểm thử:

```powershell
dotnet test QTKD.sln --logger "trx;LogFileName=week07-test-results.trx" --results-directory docs/Week07_report/evidence --verbosity normal
```

Kết quả thực thi:

- **Total tests:** `23` (15 Unit Tests + 8 Integration Tests)
- **Passed:** `23`
- **Total tests:** `32` (23 Unit Tests + 9 Integration Tests)
- **Passed:** `32`
- **Failed:** `0`
- **File kết quả TRX:** [week07-test-results.trx](evidence/week07-test-results.trx)

---

## 5 Lỗi đã phát hiện và khắc phục

### Lỗi #1: Gửi `status = "Approved"` qua `PUT /api/contracts/{id}` không bị từ chối rõ ràng (TC07)

- **Cách tái hiện:** Tạo một `Contract` ở trạng thái `Draft`, sau đó gửi `PUT /api/contracts/{id}` kèm body có `"status": "Approved"`.
- **Nguyên nhân:** Ở phiên bản tuần 06, `UpdateContractRequest` không khai báo trường `Status`, nên ASP.NET Core bỏ qua thuộc tính `"status"` khi deserialize JSON và trả về `200 OK` thay vì trả lỗi từ chối chuyển trạng thái theo **CTR-03**.
- **Cách khắc phục:**
  - Tách hàm `ContractRules.CanTransition(from, to)` trong [ContractRules.cs](../../src/QTKD.Api/Domain/ContractRules.cs).
  - Bổ sung tham số tùy chọn `ContractStatus? Status = null` vào `UpdateContractRequest` ([ContractDtos.cs](../../src/QTKD.Api/DTOs/ContractDtos.cs)) để giữ tương thích ngược.
  - Kiểm tra trong `ContractService.UpdateContractAsync` ([ContractService.cs](../../src/QTKD.Api/Services/ContractService.cs)): nếu client yêu cầu đổi trạng thái trực tiếp (như `Draft → Approved`), hệ thống từ chối bằng `409 Conflict` (`CTR_03_INVALID_TRANSITION`) và giữ nguyên dữ liệu DB.
- **Kiểm chứng sau sửa:** `TC07_AttemptDraftDirectlyToApproved_Returns409_AndRemainsDraft` và unit test `CTR03_CanTransition_RejectsDraftDirectlyToApproved` đều **Pass**.

### Lỗi #2: Race condition khi hai yêu cầu Submit gửi đồng thời cho cùng một hợp đồng (TC08)

- **Cách tái hiện:** Gửi đồng thời 2 request `POST /api/contracts/{id}/submit` cho cùng một `Contract` đang ở trạng thái `Draft`.
- **Nguyên nhân:** `SubmitContractAsync` trước đó đọc `Contract` vào bộ nhớ rồi gọi `SaveChangesAsync()` (SQL `UPDATE` chỉ lọc theo `Id`, không kiểm tra `Status = 'Draft'`), nên cả 2 request đều cập nhật thành công và cùng trả `alreadySubmitted = false`.
- **Cách khắc phục:** Thay bằng cập nhật nguyên tử `ExecuteUpdateAsync` với điều kiện `x.Id == id && x.Status == ContractStatus.Draft` trong [ContractService.cs](../../src/QTKD.Api/Services/ContractService.cs). Khi số dòng cập nhật là `0`, đọc lại trạng thái thực tế và trả `alreadySubmitted = true` nếu đã là `PendingApproval`.
- **Kiểm chứng sau sửa:** Bổ sung `TC08_ConcurrentSubmitRequests_OnlyOneTransitions_AndSecondReturnsAlreadySubmitted` gửi 2 request song song bằng `Task.WhenAll` — **Pass**.

### Lỗi #3: Guard tên database kiểm thử quá lỏng (`Contains("test")`) và suy ra kết nối từ dev

- **Cách tái hiện:** Trỏ chuỗi kết nối tới database tên `latest` (chứa chuỗi con `"test"`), fixture vượt qua guard và chạy `TRUNCATE TABLE ... CASCADE` làm mất dữ liệu.
- **Cách khắc phục:** Siết chặt [QtkdWebApplicationFactory.cs](../../tests/QTKD.Tests/Integration/QtkdWebApplicationFactory.cs) — bỏ fallback từ `ConnectionStrings:Qtkd`, yêu cầu cấu hình tường minh `ConnectionStrings:QtkdTest` và so khớp chính xác tên database `qtkd_test`.
- **Kiểm chứng sau sửa:** Bổ sung bộ unit test [TestDatabaseGuardTests.cs](../../tests/QTKD.Tests/Unit/TestDatabaseGuardTests.cs) xác nhận `latest`, `qtkd_dev`, `contest` và chuỗi rỗng đều bị từ chối — **Pass**.

### Ghi nhận hạn chế / lỗi còn tồn tại (nếu có)

- Hiện chưa có lỗi chặn (blocker) nào trong phạm vi bắt buộc Phase 2 (`Customer`, `Contract`, `PriceList/PriceItem`, `Submit`). Quy trình phê duyệt đầy đủ (`Approve`/`Reject`), phân quyền và tải tệp thật nằm ngoài phạm vi Phase 2 theo đặc tả.
