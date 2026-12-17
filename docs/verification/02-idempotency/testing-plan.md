# 02 — 冪等性（Idempotency）人工驗證

索引：[manual-test-plan.md](../manual-test-plan.md)

## 測試目的

- 相同 `Idempotency-Key` + 等價 Body：**201 → 200**，主檔不雙建。
- **API 進程** Ctrl+C 重啟後，同 Key 仍可正確 **200**（冪等紀錄在資料庫，非記憶體）。
- 重播 HTTP Body 為**目前主檔**（`HandleExistingIdempotencyAsync` → `ToDto`），比對則依 `IdempotencyRecords` 快照。

## 前置條件

- 本案例**獨立**執行前請 `reset-test-data.sql`。
- API 運行中；SSMS 連線 `Myoffice_ACPD`。

## 操作步驟

### A. 首次建立

| URL | `{base}/api/myofficeacpd` |
| Method | `POST` |
| Headers | `Idempotency-Key: idem-02-key` |
| Body | `{"name":"冪等測試","email":"idem@example.com"}` |
| 預期 | **201**；記錄 `id` |

### B. 相同請求重送

與 A **完全相同**（Key、Body）。

| 預期 | **200**，**相同** `id` |

### C. 進程重啟

1. 執行 `dotnet run` 的終端 **Ctrl+C**。  
2. 再執行 `cd MyOfficeAcpd; dotnet run`。  
3. 再送與 A **等價** 之 POST（Key + Body 與**首次成功**一致）。

| 預期 | **200**，**相同** `id`；`name`/`email` 為目前主檔（本案例未 PUT 時與 A 相同）。

> **注意：** 新建 `HttpClient` **不**等同本步驟；必須重啟 API 進程。

### D. SQL 驗證（選用）

```sql
USE Myoffice_ACPD;

SELECT RequestKey, RequestName, RequestEmail, AccountId
FROM dbo.IdempotencyRecords
WHERE RequestKey = N'idem-02-key';

SELECT COUNT(*) AS MainRows FROM dbo.MyOffice_ACPD;
```

預期：冪等 **1 列**；`MainRows` = **1**。

## 預期結果

| 步驟 | HTTP | DB |
|------|------|-----|
| A | 201 | 主檔 + 冪等各 1 筆 |
| B | 200 | 筆數不增 |
| C | 200 | 冪等列仍在 |

## 實際結果

| 步驟 | 實際狀態碼 | `id` 是否一致 | 備註 |
|------|------------|---------------|------|
| A | | — | |
| B | | | |
| C | | | |

## 對應截圖

**建議 2 張**（全案關鍵證據）。

| 檔案 | 必截 | 說明 |
|------|------|------|
| `screenshots/01-first-request.png` | 可併 | 首次 **201** |
| `screenshots/02-repeated-request.png` | **必截** | 重送 **200** 與同 `id` |
| `screenshots/03-api-restart.png` | **必截** | 重啟後 POST **200**（可含終端 Ctrl+C/`dotnet run`） |

### 證據預覽

<!-- ![重送](screenshots/02-repeated-request.png) -->
<!-- ![重啟後](screenshots/03-api-restart.png) -->

**通過：** B、C 皆 200 且 `id` 與 A 相同；SQL 主檔僅 1 筆。