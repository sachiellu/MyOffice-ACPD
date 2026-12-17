# MyOffice ACPD — 人工驗證測試計畫（Manual Test Plan）

本文件依**目前 Repository 實際實作**撰寫，供操作 API、SSMS 查詢與截圖存證。不取代 `MyOfficeAcpd.Tests` 自動化測試。

**相關文件：** `docs/api-reference.md`、`docs/testing-and-deployment.md`、`verify-queries.sql`（輔助查詢；本文件 SQL 為準）。

---

## 執行順序、資料安全與收尾

### 建議順序

| 階段 | 內容 |
|------|------|
| 1 | **MT-01** → **MT-02**（冪等與進程重啟；此時主檔尚未 PUT 變更時，重啟重播較易對照） |
| 2 | **MT-03**（PUT 與 Audit；可沿用 MT-01 的 `id`） |
| 3 | **MT-04**（Rollback；**建議獨立重置資料庫**後執行，避免與前段混用） |
| 4 | **收尾** | 全部截圖完成後才執行自動化測試 |

### 資料清除行為（實際程式）

- `SqlTestFixture` 於整合測試啟動時執行 `sql/init.sql`，各測試案例開始前執行 **`sql/reset-test-data.sql`**（刪除三表全部資料）。
- 因此：**人工驗證與 SSMS 截圖須在 `dotnet test` 或 `scripts/save-test-evidence.ps1` 之前完成**，否則手動資料會被洗掉。

### Reset 前確認

執行 `sql/reset-test-data.sql` 前，在 SSMS 確認連線資料庫為 **`Myoffice_ACPD`**（勿誤連其他業務庫）。

```sql
SELECT DB_NAME() AS CurrentDatabase;
```

### MT-04 還原提醒

若 MT-04 於 `dbo.AccountAuditLogs` **暫時新增** `CK_Test_BlockAudit` 約束，**截圖完成後必須執行還原 SQL**（見 MT-04），否則後續 `dotnet test` 中依賴 Audit 寫入的案例可能失敗。

### 收尾步驟（自動化證據）

所有人工案例完成並截圖後：

```powershell
# 專案根目錄；建議先 Ctrl+C 停止手動 dotnet run
.\scripts\save-test-evidence.ps1
```

- 產出：`docs/verification/logs/test-run-log.txt`、`docs/verification/runs/<時間戳>/`
- 可選截圖：`docs/verification/screenshots/MT-FINAL-dotnet-test.png`（終端機顯示 **11** 項通過）

### 截圖總量

總截圖請控制在 **4～6 張**；能於同一 SSMS 視窗或同一 API 回應呈現者請合併。下列各案例「截圖清單」為**上限建議**，可依實際合併。

### Git、zip 與 `.gitignore`

打包 zip 或 Git push 時，`docs/verification/screenshots/` 與 `logs/` 可依根目錄 `.gitignore` 納入（已排除 `bin/`、`obj/`、`TestResults/`，並放行 `docs/verification/**`）。截圖請勿含連線密碼。

### 人工驗證共通前置

```powershell
# 專案根目錄
sqlcmd -S localhost -E -i sql\reset-test-data.sql
cd MyOfficeAcpd
dotnet run
```

記下 Base URL（例：`http://localhost:5120`）。以下 URL 以 `{base}` 表示。

**API JSON 對應：** Response/Request 之 `id` → `ACPD_SID`，`name` → `ACPD_Cname`，`email` → `ACPD_Email`。

---

## 實作對照摘要（撰寫預期依據）

| 行為 | 實作位置 | 人工驗證注意 |
|------|----------|----------------|
| 冪等比對 | `IdempotencyRecords.RequestName/RequestEmail` 與本次 Body（Trim 後、Ordinal） | 與首次**成功** POST 快照比較 |
| 冪等重播回應 | `HandleExistingIdempotencyAsync` 讀取**目前** `MyOffice_ACPD` 列後 `ToDto` | **HTTP Body 為主檔現值**，非僅快照 |
| 重複 PUT | `UpdateAsync`：`AcpdCname == name && AcpdEmail == email` 則直接 200 | **不新增** Audit |
| Rollback | `UpdateAsync` 交易內 Update + Insert Audit；失敗 `Rollback` + Middleware **500** | 非 400/404 |

---

# MT-01：新增資料與 Idempotency 驗證

## 1. 測試目的

- 驗證 POST 可建立帳號（201）。
- 相同 `Idempotency-Key` 與等價 Body 重送回 **200**、同一 `id`。
- 主檔與 `IdempotencyRecords` 各僅一筆對應紀錄。

## 2. 測試前置條件

- 已執行共通前置（Reset + API 運行）。
- 資料庫 `Myoffice_ACPD` 三表為空。

## 3. 操作工具

- HTTP：Scalar / Open API Client / Postman
- 資料庫：SSMS 或 `sqlcmd`

## 4. API 操作步驟

### 步驟 1 — 首次建立

| 項目 | 內容 |
|------|------|
| URL | `{base}/api/myofficeacpd` |
| Method | `POST` |
| Headers | `Content-Type: application/json`<br>`Idempotency-Key: MT-01-demo-key` |
| Body | `{"name":"測試使用者甲","email":"mt01@example.com"}` |
| 預期狀態碼 | **201 Created** |
| 取得 ID | 回應 JSON 欄位 `id`（20 字元）；或 `Location` 最後一段 |

記錄：`@AccountId` = 上述 `id`。

### 步驟 2 — 冪等重送

| 項目 | 內容 |
|------|------|
| URL / Method / Headers / Body | 與步驟 1 **完全相同** |
| 預期狀態碼 | **200 OK** |
| 預期 Body | `id` 與步驟 1 相同；`name`/`email` 與步驟 1 相同（尚未 PUT 時） |

## 5. SQL Server 驗證

連線資料庫：`Myoffice_ACPD`。

### SQL-1：主檔筆數與內容（用途：確認未重複新增）

```sql
USE Myoffice_ACPD;

SELECT
    ACPD_SID,
    ACPD_Cname,
    ACPD_Email,
    IsDeleted,
    CreatedAt,
    UpdatedAt
FROM dbo.MyOffice_ACPD
WHERE ACPD_SID = @AccountId;  -- 改為實際 20 碼 id，或見下行
```

若不用變數，改為：

```sql
SELECT ACPD_SID, ACPD_Cname, ACPD_Email, IsDeleted
FROM dbo.MyOffice_ACPD;
```

**預期：** 全庫 **1 列**；`ACPD_Cname` = `測試使用者甲`；`ACPD_Email` = `mt01@example.com`；`IsDeleted` = 0。

### SQL-2：冪等紀錄（用途：確認 Key 已持久化）

```sql
SELECT
    Id,
    RequestKey,
    RequestName,
    RequestEmail,
    AccountId,
    CreatedAt
FROM dbo.IdempotencyRecords
WHERE RequestKey = 'MT-01-demo-key';
```

**預期：** **1 列**；`RequestName` = `測試使用者甲`；`RequestEmail` = `mt01@example.com`；`AccountId` 等於步驟 1 之 `id`。

### SQL-3：主檔總筆數（用途：確認無重複列）

```sql
SELECT COUNT(*) AS MainRowCount FROM dbo.MyOffice_ACPD;
SELECT COUNT(*) AS IdempotencyRowCount FROM dbo.IdempotencyRecords;
```

**預期：** `MainRowCount` = 1；`IdempotencyRowCount` = 1。

## 6. 預期結果

- 步驟 1：201 + 新 `id`。
- 步驟 2：200 + 相同 `id`。
- SQL：`MyOffice_ACPD` 1 筆；`IdempotencyRecords` 1 筆且快照為首次內容。

## 7. 截圖清單（建議合併為 2 張）

| 檔名 | 畫面內容 | 證明 |
|------|----------|------|
| `MT-01-api-create-replay.png` | 步驟 1 的 201 與步驟 2 的 200（可上下拼接） | 冪等 HTTP 行為 |
| `MT-01-database-check.png` | SQL-1～3 執行結果（可同一查詢視窗） | DB 僅一筆主檔與一筆冪等 |

## 8. 通過條件

- [ ] 201 後 200，同一 `id`
- [ ] SQL-3 兩個 COUNT 皆為 1
- [ ] `IdempotencyRecords` 快照與首次 POST Body 一致

**本案例可直接人工執行。**

---

# MT-02：API 進程重啟後的 Idempotency 驗證

## 1. 測試目的

- 驗證 **真正停止並重啟 API 進程**後，`IdempotencyRecords` 仍存在。
- 相同 Key 與**與首次成功 POST 等價**的 Body 再送，系統回 **200** 且 `id` 不變。

## 2. 測試前置條件

- **建議緊接 MT-01 完成後執行**（沿用 `MT-01-demo-key`、Body、`@AccountId`）。
- **尚未執行 MT-03** 時，重播回應之 `name`/`email` 仍與首次 POST 相同；若已執行 MT-03，見「預期結果」之現值說明。

## 3. 操作工具

- PowerShell（`dotnet run` / Ctrl+C）
- HTTP 客戶端
- SSMS

## 4. API 操作步驟

### 測試前紀錄（來自 MT-01）

| 紀錄項 | 範例 |
|--------|------|
| Idempotency-Key | `MT-01-demo-key` |
| Request Body | `{"name":"測試使用者甲","email":"mt01@example.com"}` |
| 首次 201 之 `id` | （20 碼） |

### 步驟 1 — 停止 API

在執行 `dotnet run` 的終端機按 **Ctrl+C**，確認行程結束。

### 步驟 2 — 重啟 API

```powershell
cd MyOfficeAcpd
dotnet run
```

### 步驟 3 — 重送 POST

| 項目 | 內容 |
|------|------|
| URL | `{base}/api/myofficeacpd` |
| Method | `POST` |
| Headers | `Idempotency-Key: MT-01-demo-key`（與 MT-01 相同） |
| Body | `{"name":"測試使用者甲","email":"mt01@example.com"}`（與**首次成功** POST 等價） |
| 預期狀態碼 | **200 OK** |

### 預期 Response Body（依實作）

- `id`：與 MT-01 相同。
- `name` / `email`：來自**目前** `dbo.MyOffice_ACPD` 該列（`AccountService.HandleExistingIdempotencyAsync` → `ToDto(account)`）。
  - **若僅做 MT-01、未做 MT-03：** `name` = `測試使用者甲`，`email` = `mt01@example.com`。
  - **若已做 MT-03 更新姓名 Email：** 回應為更新後主檔值，但 Body 仍須與快照等價（舊姓名 Email）才會 200。

**錯誤示範：** 將「新建 `HttpClient`」等同於本案例；本案例必須 **Ctrl+C 後重新 `dotnet run`**。

## 5. SQL Server 驗證

### SQL-1：冪等紀錄仍存在

```sql
USE Myoffice_ACPD;

SELECT RequestKey, RequestName, RequestEmail, AccountId, CreatedAt
FROM dbo.IdempotencyRecords
WHERE RequestKey = 'MT-01-demo-key';
```

**預期：** 仍有 **1 列**；`RequestName`/`RequestEmail` 仍為首次快照（不因 PUT 改變）。

### SQL-2：主檔筆數未因重送增加

```sql
SELECT COUNT(*) AS MainRowCount FROM dbo.MyOffice_ACPD;
```

**預期：** 仍為 **1**。

## 6. 預期結果

- HTTP：200，同一 `id`。
- DB：冪等列仍在；主檔筆數不增加。

## 7. 截圖清單

| 檔名 | 畫面內容 | 證明 |
|------|----------|------|
| `MT-02-api-restart.png` | 重啟後 POST 之 **200** 與 JSON（含 `id`） | 進程重啟後冪等仍有效 |
| `MT-02-database-check.png`（可與上圖合併若空間足夠） | SQL-1 + SQL-2 結果 | DB 冪等列仍在 |

## 8. 通過條件

- [ ] 已 Ctrl+C 並重新 `dotnet run`
- [ ] 200 + 同 `id`
- [ ] SQL-1 有列；SQL-2 COUNT = 1

**本案例可直接人工執行**（依賴 MT-01 資料）。

---

# MT-03：PUT 更新與 Audit Log 驗證

## 1. 測試目的

- PUT 可更新 `MyOffice_ACPD`。
- 第一次變更姓名/Email 時寫入 **一筆** `AccountAuditLogs`。
- **第二次完全相同 PUT** 依程式不寫入第二筆 Audit（`UpdateAsync` 第 94–95 行提早返回）。

## 2. 測試前置條件

- MT-01 已建立帳號，取得 `@AccountId`。
- API 運行中。

## 3. 操作工具

- HTTP 客戶端、SSMS

## 4. API 操作步驟

### 步驟 0 — 更新前 SQL 基線（見第 5 節 SQL-A、SQL-B）

### 步驟 1 — 第一次 PUT

| 項目 | 內容 |
|------|------|
| URL | `{base}/api/myofficeacpd/{AccountId}` |
| Method | `PUT` |
| Headers | `Content-Type: application/json` |
| Body | `{"name":"測試使用者乙","email":"mt01-updated@example.com"}` |
| 預期狀態碼 | **200 OK** |

### 步驟 2 — 第二次 PUT（與步驟 1 完全相同）

| 預期狀態碼 | **200 OK** |
| 預期 Audit | **筆數不增加**（仍為 1） |

## 5. SQL Server 驗證

將 `{AccountId}` 替換為實際 20 碼。

### SQL-A：更新前主檔（步驟 1 前執行）

```sql
USE Myoffice_ACPD;

SELECT ACPD_SID, ACPD_Cname, ACPD_Email, UpdatedAt
FROM dbo.MyOffice_ACPD
WHERE ACPD_SID = '{AccountId}';
```

**觀察：** `ACPD_Cname` / `ACPD_Email`（應為 MT-01 建立值）。

### SQL-B：更新前 Audit 筆數（步驟 1 前執行）

```sql
SELECT COUNT(*) AS AuditCountBefore
FROM dbo.AccountAuditLogs
WHERE AccountId = '{AccountId}';
```

**預期：** `AuditCountBefore` = **0**（僅做 MT-01/02 時）。

### SQL-C：第一次 PUT 後主檔

```sql
SELECT ACPD_SID, ACPD_Cname, ACPD_Email, UpdatedAt
FROM dbo.MyOffice_ACPD
WHERE ACPD_SID = '{AccountId}';
```

**預期：** `ACPD_Cname` = `測試使用者乙`；`ACPD_Email` = `mt01-updated@example.com`。

### SQL-D：Audit 明細（步驟 1 後、步驟 2 後各執行一次）

```sql
SELECT
    Id,
    AccountId,
    OldName,
    NewName,
    OldEmail,
    NewEmail,
    ChangedAt
FROM dbo.AccountAuditLogs
WHERE AccountId = '{AccountId}'
ORDER BY Id;
```

**步驟 1 後預期：** **1 列**；`OldName` = 測試使用者甲；`NewName` = 測試使用者乙；Email 欄位對應舊→新。

**步驟 2 後預期：** 仍 **1 列**（`Id` 與筆數不變）。

### SQL-E：Audit 筆數比較

```sql
SELECT COUNT(*) AS AuditCountAfter
FROM dbo.AccountAuditLogs
WHERE AccountId = '{AccountId}';
```

**預期：** `AuditCountAfter` = 1。

## 6. 預期結果

- 主檔已更新。
- Audit 僅在第一次 PUT 增加一筆；第二次 PUT **不**新增。

## 7. 截圖清單

| 檔名 | 畫面內容 | 證明 |
|------|----------|------|
| `MT-03-api-update.png` | 兩次 PUT 皆 200 | API 更新成功 |
| `MT-03-audit-log.png` | SQL-D（步驟 2 後）顯示 **1 列** Audit | 無重複 Audit |

## 8. 通過條件

- [ ] 第一次 PUT 後 SQL-C 為新值
- [ ] SQL-D 僅 1 列且前後值正確
- [ ] 第二次 PUT 後 SQL-E 仍為 1

**本案例可直接人工執行。**

---

# MT-04：Transaction / Rollback 驗證

## 1. 測試目的

- PUT 更新與 Audit 插入在同一交易；Audit 寫入失敗時 **Rollback**。
- 主檔維持更新前值；Audit 無新增不一致列。
- API 回 **500**（`ExceptionMiddleware`），**不是** 400/404。

## 2. 測試前置條件

- **建議獨立執行：** 先 `sql/reset-test-data.sql`，避免與 MT-01～03 混淆。
- 透過 API 建立一筆測試帳號（可 POST 新 Key，見步驟 4）。
- 已知安全觸發方式：與整合測試 `Update_WhenAuditInsertBlocked_RollsBackAccount` 相同 — 在 **`dbo.AccountAuditLogs`** 上暫時新增 CHECK 約束，使特定 `NewName` 插入失敗。

**限制說明：** 無法在不修改程式的前提下，以「一般錯誤請求」證明 Rollback；必須使用**暫時性資料庫約束**或等同手法。此為**額外測試條件**，僅針對測試庫 `Myoffice_ACPD`。

## 3. 操作工具

- HTTP 客戶端、SSMS

## 4. API 操作步驟

### 步驟 1 — 建立測試帳號

| URL | `{base}/api/myofficeacpd` |
| Method | POST |
| Headers | `Idempotency-Key: MT-04-rb-key` |
| Body | `{"name":"Rollback測試","email":"rollback@example.com"}` |
| 預期 | **201**；記錄 `{AccountId}` |

### 步驟 2 — 記錄更新前主檔（SQL-F）

### 步驟 3 — 新增暫時 CHECK（SQL-G）

### 步驟 4 — 觸發失敗的 PUT

| URL | `{base}/api/myofficeacpd/{AccountId}` |
| Method | PUT |
| Body | `{"name":"BLOCK","email":"blocked@example.com"}` |
| 預期狀態碼 | **500 Internal Server Error** |
| 預期 Body | `{"message":"An unexpected error occurred.","code":"internal_error"}`（或同結構） |

`NewName` = `BLOCK` 會觸發 `CK_Test_BlockAudit`（與自動化測試一致）。

### 步驟 5 — 失敗後查詢（SQL-F 重跑、SQL-H）

### 步驟 6 — 還原約束（SQL-I，**必做**）

## 5. SQL Server 驗證

### SQL-F：更新前／失敗後主檔

```sql
USE Myoffice_ACPD;

SELECT ACPD_SID, ACPD_Cname, ACPD_Email, UpdatedAt
FROM dbo.MyOffice_ACPD
WHERE ACPD_SID = '{AccountId}';
```

**更新前預期：** `Rollback測試` / `rollback@example.com`  
**PUT 失敗後預期：** **與更新前相同**（Rollback）。

### SQL-G：暫時約束（僅 MT-04，測試庫）

```sql
ALTER TABLE dbo.AccountAuditLogs
ADD CONSTRAINT CK_Test_BlockAudit CHECK (NewName <> N'BLOCK');
```

### SQL-H：失敗後 Audit 筆數

```sql
SELECT COUNT(*) AS AuditCount
FROM dbo.AccountAuditLogs
WHERE AccountId = '{AccountId}';
```

**預期：** **0**。

### SQL-I：還原約束（截圖後執行）

```sql
IF EXISTS (
    SELECT 1 FROM sys.check_constraints WHERE name = N'CK_Test_BlockAudit'
)
ALTER TABLE dbo.AccountAuditLogs DROP CONSTRAINT CK_Test_BlockAudit;
```

## 6. 預期結果

- API：500，非 400/404。
- 主檔：姓名 Email 未變。
- Audit：該帳號仍 0 筆。
- 約束已 DROP。

## 7. 截圖清單

| 檔名 | 畫面內容 | 證明 |
|------|----------|------|
| `MT-04-rollback-api.png` | PUT 回 **500** 與錯誤 JSON | 失敗時不冒充成功 |
| `MT-04-database-check.png` | SQL-F 失敗後 + SQL-H = 0 | Rollback 後主檔與 Audit |

## 8. 通過條件

- [ ] 500 回應
- [ ] 主檔未改為 BLOCK
- [ ] AuditCount = 0
- [ ] 已執行 SQL-I

**可人工執行，但需額外測試條件（暫時 CHECK）並必須還原。**

---

## 附錄：建議截圖檔名總表（4～6 張）

| 檔名 | 案例 |
|------|------|
| `MT-01-api-create-replay.png` | MT-01 |
| `MT-01-database-check.png` | MT-01 |
| `MT-02-api-restart.png` | MT-02 |
| `MT-03-api-update.png` + `MT-03-audit-log.png` | MT-03（可併 1 張若清晰） |
| `MT-04-rollback-api.png` + `MT-04-database-check.png` | MT-04 |
| `MT-FINAL-dotnet-test.png` | 收尾 `save-test-evidence.ps1` |

存檔路徑：`docs/verification/screenshots/`。

---

## 文件與程式一致性說明

| 項目 | 狀態 |
|------|------|
| 資料表與欄位 | 與 `sql/init.sql`、`AppDbContext` 一致 |
| 冪等重播回應內容 | 文件已依 `HandleExistingIdempotencyAsync` 載入**現行主檔**撰寫 |
| MT-04 觸發方式 | 與 `AccountApiTests.Update_WhenAuditInsertBlocked_RollsBackAccount` 一致；無其他內建「故障開關」 |
| 自動化 `HttpClient` 重連 | **不等同** MT-02 進程重啟（見 `IdempotencyKey_PersistedAcrossNewClient`） |

若實作日後變更，請以程式碼為準並同步更新本文件。