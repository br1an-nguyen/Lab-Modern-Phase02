# Báo cáo thực hành tuần 06

**Đề tài:** Xây dựng hệ thống Quản trị kinh doanh QTKD

**Giai đoạn:** Phase 2, lập trình chức năng và kiểm tra quy tắc nghiệp vụ

Tuần 06 tiếp tục phát triển Web API và cơ sở dữ liệu PostgreSQL từ [tuần 05](../Week05_report/README.md). Hệ thống bổ sung các chức năng Customer, Contract, Pricing và thao tác gửi hợp đồng trình duyệt (US03). Kịch bản Postman và pgAdmin 4 đối chiếu cùng một hợp đồng ở hai thời điểm. Lần gửi thiếu dữ liệu giữ hợp đồng ở `Draft`. Lần gửi sau khi bổ sung điều khoản và tệp đính kèm chuyển hợp đồng sang `PendingApproval`.

## 1 Mục tiêu và phạm vi

- Dùng tiếp solution `QTKD.sln`, project `src/QTKD.Api` và database `qtkd_dev` của tuần 05.
- Bổ sung tạo, xem chi tiết và cập nhật Customer. Kiểm tra trường bắt buộc và mã khách hàng trùng.
- Bổ sung tạo và xem PriceList, thêm và xem PriceItem. Kiểm tra liên kết bảng giá và đơn giá dương.
- Bổ sung tạo, xem, cập nhật và gửi Contract trình duyệt. Áp dụng CTR-01, CTR-02 và CTR-03 trước khi lưu thay đổi.
- Kiểm tra luồng US03 bằng Postman và đối chiếu trạng thái hợp đồng trong PostgreSQL trước và sau khi gửi.

Trong phạm vi tuần 06, US03 mô phỏng bước chuyển `Draft` sang `PendingApproval` và lưu trạng thái vào PostgreSQL. Đối với CTR-02, bản demo quy ước nội dung bắt buộc gồm `ServiceTerms` và ít nhất một bản ghi metadata `ContractAttachment`. Metadata gồm `FileName` và `StorageKey`.

## 2 Môi trường và công nghệ

| Thành phần | Công nghệ hoặc cấu hình |
| --- | --- |
| Ngôn ngữ | C# |
| Framework | ASP.NET Core Web API, target `net10.0` |
| .NET SDK | `10.0.403`, khai báo trong `global.json` |
| ORM và migration | Entity Framework Core và công cụ `dotnet-ef` phiên bản `10.0.15` |
| PostgreSQL provider | `Npgsql.EntityFrameworkCore.PostgreSQL 10.0.4` |
| Database | PostgreSQL, database `qtkd_dev` từ tuần 05 |
| API khi chạy local | `http://localhost:5080` |
| Kiểm tra API | Postman trong Visual Studio Code |
| Đối chiếu dữ liệu | pgAdmin 4, Query Tool |
| Cấu hình kết nối | `ConnectionStrings:Qtkd` qua User Secrets hoặc `ConnectionStrings__Qtkd` qua biến môi trường |

## 3 Quá trình thực hiện theo sáu bước

### Bước 1 Dùng lại nền tảng tuần 05 và chuẩn hóa phản hồi API

Ứng dụng dùng các entity, quan hệ và migration đã có từ tuần 05. Controller nhận request và trả DTO. Service kiểm tra quy tắc nghiệp vụ, còn `QtkdDbContext` thực hiện truy vấn và ghi dữ liệu vào PostgreSQL. [Program.cs](../../src/QTKD.Api/Program.cs) · [QtkdDbContext.cs](../../src/QTKD.Api/Data/QtkdDbContext.cs)

Các endpoint mới trả `200 OK` khi đọc hoặc cập nhật thành công và `201 Created` khi tạo bản ghi. Lỗi nghiệp vụ trả `ProblemDetails` với mã HTTP, thông báo và trường `code` để bên gọi nhận diện nguyên nhân. [ServiceResult.cs](../../src/QTKD.Api/Services/ServiceResult.cs)

### Bước 2 Mở rộng chức năng Customer

Tuần 06 bổ sung xem chi tiết, tạo mới và cập nhật Customer trên API danh sách đã có từ tuần 05. Customer mới được khởi tạo với trạng thái `Active`. [CustomersController.cs](../../src/QTKD.Api/Controllers/CustomersController.cs) · [CustomerService.cs](../../src/QTKD.Api/Services/CustomerService.cs)

| Phương thức | Endpoint | Hành vi và kiểm tra chính |
| --- | --- | --- |
| GET | `/api/customers` | Trả danh sách Customer |
| GET | `/api/customers/{id}` | Trả chi tiết Customer, hoặc `404` khi không tìm thấy |
| POST | `/api/customers` | Tạo Customer, kiểm tra `Code` và `Name`. Mã trùng trả `409` |
| PUT | `/api/customers/{id}` | Cập nhật thông tin Customer, kiểm tra `Name` và Customer tồn tại |

### Bước 3 Xây dựng chức năng Pricing

Bảng giá mới liên kết với một Contract, có thời hạn và phiên bản. Mỗi PriceItem thuộc một PriceList và có mã dịch vụ cùng đơn giá. [PriceListsController.cs](../../src/QTKD.Api/Controllers/PriceListsController.cs) · [PricingService.cs](../../src/QTKD.Api/Services/PricingService.cs)

| Phương thức | Endpoint | Hành vi và kiểm tra chính |
| --- | --- | --- |
| GET | `/api/pricelists` | Trả danh sách bảng giá kèm các dòng dịch vụ |
| GET | `/api/pricelists/{id}` | Trả chi tiết bảng giá hoặc `404` |
| POST | `/api/pricelists` | Tạo bảng giá, kiểm tra tên, Contract tồn tại, thứ tự ngày và `Version >= 1` |
| GET | `/api/pricelists/{id}/items` | Trả các dòng dịch vụ của bảng giá |
| POST | `/api/pricelists/{id}/items` | Thêm dòng dịch vụ, kiểm tra bảng giá tồn tại, mã dịch vụ và `UnitPrice > 0` |

### Bước 4 Mở rộng chức năng Contract và triển khai US03

Hợp đồng được tạo ở trạng thái `Draft` và liên kết với một Customer đang `Active`. Khi nhận yêu cầu submit, service kiểm tra trạng thái, Customer, ngày hiệu lực, điều khoản dịch vụ và metadata tệp đính kèm. Nếu đủ điều kiện, service lưu trạng thái `PendingApproval`. [ContractsController.cs](../../src/QTKD.Api/Controllers/ContractsController.cs) · [ContractService.cs](../../src/QTKD.Api/Services/ContractService.cs)

| Phương thức | Endpoint | Hành vi và kiểm tra chính |
| --- | --- | --- |
| GET | `/api/contracts` | Trả danh sách hợp đồng |
| GET | `/api/contracts/{id}` | Trả chi tiết hợp đồng kèm Customer và metadata tệp đính kèm |
| POST | `/api/contracts` | Tạo `Draft`, kiểm tra số hợp đồng trùng, Customer hợp lệ và thứ tự ngày |
| PUT | `/api/contracts/{id}` | Cập nhật hợp đồng và bổ sung metadata. CTR-01 giới hạn chỉnh sửa ở `Draft` hoặc `RevisionRequested` |
| POST | `/api/contracts/{id}/submit` | Kiểm tra điều kiện gửi theo CTR-02 và chuyển sang `PendingApproval` theo CTR-03 |

### Bước 5 Chạy demo US03 và đối chiếu PostgreSQL

Collection Postman dùng `baseUrl` trỏ tới Web API và lưu `customerId`, `contractId` từ response tạo mới. Cả hai lần đối chiếu trong pgAdmin dùng cùng `ContractId` của lượt demo.

#### 5.1 Tạo Customer bằng Postman

```http
POST {{baseUrl}}/api/customers
Content-Type: application/json

{
  "code": "KH-W06-{{runId}}",
  "name": "Công ty Demo Tuần 06",
  "address": "TP. Hồ Chí Minh"
}
```

![Hình 1 Tạo Customer bằng Postman](evidence/01-create-customer.png)

*Hình 1. API trả `201 Created` và thông tin Công ty Demo Tuần 06 ở trạng thái `Active`. ID từ response được dùng để tạo hợp đồng.*

#### 5.2 Tạo Contract ở trạng thái Draft

```http
POST {{baseUrl}}/api/contracts
Content-Type: application/json

{
  "contractNo": "HD-W06-{{runId}}",
  "customerId": "{{customerId}}",
  "startDate": "2026-12-01",
  "endDate": "2027-11-30",
  "value": 150000000,
  "paymentTerms": "Thanh toán trong 30 ngày",
  "serviceTerms": null
}
```

![Hình 2 Tạo Contract ở trạng thái Draft](evidence/02-create-contract-draft.png)

*Hình 2. API trả `201 Created`, hợp đồng ở trạng thái `Draft`, tham chiếu đúng Customer ở Hình 1 và có `serviceTerms: null`, `attachments: []`.*

#### 5.3 Gửi hợp đồng khi thiếu dữ liệu

```http
POST {{baseUrl}}/api/contracts/{{contractId}}/submit
```

![Hình 3 Submit thiếu dữ liệu bị từ chối theo CTR-02](evidence/03-submit-fail.png)

*Hình 3. API trả `400 Bad Request` với mã `CTR_02_VALIDATION_FAILED` và nêu hai điều kiện còn thiếu là `ServiceTerms` và `ContractAttachment`.*

#### 5.4 Đối chiếu Contract Draft trong pgAdmin 4

Truy vấn nối `Contracts` với `Customers`, lọc theo ID trả về ở Hình 2 và đếm số bản ghi metadata tệp đính kèm. Dùng cùng truy vấn ở hai thời điểm đối chiếu.

```sql
SELECT
    c."Id" AS "ContractId",
    c."ContractNo",
    cu."Id" AS "CustomerId",
    cu."Code" AS "CustomerCode",
    c."Status",
    c."ServiceTerms",
    (
        SELECT COUNT(*)
        FROM public."ContractAttachments" AS a
        WHERE a."ContractId" = c."Id"
    ) AS "AttachmentCount"
FROM public."Contracts" AS c
JOIN public."Customers" AS cu ON cu."Id" = c."CustomerId"
WHERE c."Id" = 'ecd77adb-ade4-477c-b42f-9848151bd4eb'::uuid;
```

![Hình 4 Đối chiếu trạng thái Draft trong pgAdmin 4](evidence/04-postgre-draft.png)

*Hình 4. PostgreSQL ghi nhận hợp đồng vẫn ở `Draft` sau lần submit bị từ chối, `ServiceTerms` là null và `AttachmentCount = 0`.*

#### 5.5 Bổ sung điều khoản và metadata tệp đính kèm

```http
PUT {{baseUrl}}/api/contracts/{{contractId}}
Content-Type: application/json

{
  "startDate": "2026-12-01",
  "endDate": "2027-11-30",
  "value": 150000000,
  "paymentTerms": "Thanh toán trong 30 ngày",
  "serviceTerms": "Cung cấp dịch vụ bốc xếp và lưu kho theo bảng giá đính kèm.",
  "attachments": [
    {
      "fileName": "hop-dong-demo-w06.pdf",
      "storageKey": "contracts/2026/hop-dong-demo-w06.pdf"
    }
  ]
}
```

![Hình 5 Cập nhật điều khoản và metadata tệp đính kèm](evidence/05-update-contract.png)

*Hình 5. API trả `200 OK`, hợp đồng vẫn là `Draft` và response có điều khoản dịch vụ cùng một bản ghi metadata tệp đính kèm.*

#### 5.6 Gửi hợp đồng đủ điều kiện

Gọi lại `POST /api/contracts/{id}/submit` cho cùng hợp đồng. Response xác nhận đây là lần chuyển sang trạng thái chờ duyệt đầu tiên.

```json
{
  "contractId": "ecd77adb-ade4-477c-b42f-9848151bd4eb",
  "previousStatus": "Draft",
  "currentStatus": "PendingApproval",
  "alreadySubmitted": false
}
```

![Hình 6 Submit hợp đồng thành công](evidence/06-submit-success.png)

*Hình 6. API trả `200 OK`, hợp đồng chuyển từ `Draft` sang `PendingApproval`.*

#### 5.7 Kiểm tra gửi lặp và chặn chỉnh sửa

![Hình 7 Submit lại hợp đồng đang chờ duyệt](evidence/07-submit-duplicate.png)

*Hình 7. Khi gọi submit lần nữa, API trả `200 OK`, `alreadySubmitted: true` và trạng thái vẫn là `PendingApproval`.*

![Hình 8 CTR-01 chặn cập nhật hợp đồng đang chờ duyệt](evidence/08-update-blocked.png)

*Hình 8. Yêu cầu `PUT` khi hợp đồng đang ở `PendingApproval` trả `409 Conflict` với mã `CTR_01_INVALID_STATUS`.*

#### 5.8 Đối chiếu hợp đồng sau khi gửi trình duyệt

Chạy lại truy vấn ở mục 5.4 với cùng `ContractId`. Kết quả PostgreSQL xác nhận trạng thái `PendingApproval` và điều khoản đã được lưu. Lần đọc lại qua `GET /api/contracts/{id}` xác nhận hợp đồng vẫn có đúng một bản ghi metadata tệp đính kèm sau yêu cầu chỉnh sửa bị từ chối.

![Hình 9 Đối chiếu trạng thái PendingApproval trong pgAdmin 4](evidence/09-postgre-pending-approval.png)

*Hình 9. PostgreSQL trả đúng hợp đồng của Hình 4, nay ở trạng thái `PendingApproval` và có nội dung `ServiceTerms`.*

| Trường đối chiếu | Sau lần gửi thiếu dữ liệu | Sau khi gửi thành công và kiểm tra CTR-01 |
| --- | --- | --- |
| ContractId | `ecd77adb-ade4-477c-b42f-9848151bd4eb` | Cùng ID |
| CustomerId | `3851feba-4e3a-48a4-b675-9346b03c00a4` | Cùng ID |
| Status | `Draft`, Hình 4 | `PendingApproval`, Hình 9 |
| ServiceTerms | `NULL`, Hình 4 | Có điều khoản, Hình 9 |
| Số metadata tệp đính kèm | `0`, Hình 4 | `1`, xác nhận bằng API đọc lại |

### Bước 6 Hướng dẫn chạy lại

Tại thư mục gốc repository, cấu hình `ConnectionStrings:Qtkd` trỏ tới `qtkd_dev`. Nếu PostgreSQL chưa có schema, áp dụng migration có sẵn theo Bước 7 trong [báo cáo tuần 05](../Week05_report/README.md).

```powershell
dotnet restore QTKD.sln --locked-mode
dotnet build QTKD.sln --no-restore

$env:ASPNETCORE_ENVIRONMENT = 'Development'
dotnet run --project src/QTKD.Api
```

Khi API lắng nghe ở cổng 5080, chạy các request ở Bước 5 theo thứ tự. Dùng mã Customer và Contract mới cho mỗi lượt demo. Trong pgAdmin, thay UUID ở câu truy vấn bằng `contractId` vừa nhận từ API và đối chiếu trên cùng database mà API sử dụng.

## 4 Đối chiếu US03 và CTR-01–03 với mã nguồn

| Quy tắc | Cách xử lý trong [ContractService.cs](../../src/QTKD.Api/Services/ContractService.cs) | Kết quả và minh chứng |
| --- | --- | --- |
| CTR-01 | `UpdateContractAsync` chỉ cho sửa ở `Draft` hoặc `RevisionRequested` | Cập nhật Draft trả `200` ở Hình 5. Sửa khi chờ duyệt trả `409` ở Hình 8 |
| CTR-02 | `SubmitContractAsync` kiểm tra Customer `Active`, đủ ngày hiệu lực theo thứ tự, có điều khoản và metadata tệp | Thiếu điều khoản và tệp trả `400` ở Hình 3. Hình 4 cho thấy dữ liệu vẫn ở Draft |
| CTR-03 | `SubmitContractAsync` chuyển hợp đồng hợp lệ từ `Draft` sang `PendingApproval` | Thao tác submit trả trạng thái mới ở Hình 6 và được đối chiếu trong PostgreSQL ở Hình 9 |
| US03 gửi lặp | `SubmitContractAsync` trả lại trạng thái hiện tại khi hợp đồng đã ở `PendingApproval` | Gửi lại tuần tự trả `200` và `alreadySubmitted: true` ở Hình 7 |

## 5 Tổng hợp kết quả tuần 06

| Nội dung | Kết quả và minh chứng |
| --- | --- |
| Tiếp tục nền tảng tuần 05 | Dùng chung solution, Web API và database `qtkd_dev` |
| Customer | API hỗ trợ tạo, xem và cập nhật. Hình 1 minh chứng tạo Customer `Active`. Hình 2 xác nhận Contract tham chiếu Customer đó |
| Pricing | API hỗ trợ tạo, xem PriceList và thêm, xem PriceItem. Danh sách endpoint và điều kiện kiểm tra ở Bước 3 |
| Contract và US03 | Hoàn thành luồng demo từ tạo Draft, từ chối khi chưa đủ điều kiện, bổ sung nội dung đến chuyển `PendingApproval` (Hình 2–6) |
| Gửi lặp và kiểm tra CTR-01 | API nhận diện lần gửi tiếp theo và chặn chỉnh sửa khi hợp đồng đang chờ duyệt (Hình 7–8) |
| Đối chiếu PostgreSQL | Hình 4 và Hình 9 đối chiếu cùng ContractId ở hai trạng thái. API đọc lại xác nhận một bản ghi metadata tệp đính kèm |
