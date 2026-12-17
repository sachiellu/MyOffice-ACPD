# 測試、驗證與部署

## Current Status & Verification Notes

- **目前狀態**：5 支核心 API 端點、`sql/init.sql`／`sql/reset-test-data.sql` 與 **11 項** SQL Server 整合測試（`AccountApiTests`）已完成；自動化涵蓋冪等重送、409、Audit、清單篩選、邏輯刪除與 **Rollback**（`CK_Test_BlockAudit`）。
- **需人工補證者**：
  - **服務進程重啟**後同 `Idempotency-Key` 再 POST（自動化僅 `IdempotencyKey_PersistedAcrossNewClient` 新 `HttpClient`）→ [02-idempotency/testing-plan.md](verification/02-idempotency/testing-plan.md)
  - **500 + Rollback** 與 SSMS 對帳 → [03-transaction/testing-plan.md](verification/03-transaction/testing-plan.md)
  - CRUD、錯誤 JSON 格式 → [01-account-crud/](verification/01-account-crud/)、[04-api-error-handling/](verification/04-api-error-handling/)
- **總索引**：[verification/manual-test-plan.md](verification/manual-test-plan.md)；測試 log：[verification/logs/](verification/logs/)

## Idempotency Design Summary

- **保存方式**：`dbo.IdempotencyRecords`，`RequestKey` 使用 **`Latin1_General_100_BIN2`**；首次成功 POST 寫入 `RequestName`、`RequestEmail` 快照與 `AccountId`。
- **選擇理由**：重啟後仍可依資料庫紀錄辨識；與主檔共用 SQL Server 備份與交易邊界。
- **已知限制**：無 TTL／背景清理；測試環境以 `reset-test-data.sql` 清空；**未**實作同 Key 高併發分散式鎖（唯一索引可避免重複列，極端併發仍依資料庫約束與應用程式行為）。

## 環境需求

| 項目 | 版本 / 說明 |
|------|-------------|
| .NET SDK | **10**（專案 TargetFramework：`net10.0`） |
| SQL Server | 本機或遠端執行個體 |
| 工具 | `sqlcmd`（執行 `sql/init.sql`、`sql/reset-test-data.sql`） |
| 選用 | SSMS、HTTP Client（Scalar / OpenAPI Client 等） |

## 連線設定

環境變數（優先）：

```text
MYOFFICE_ACPD_CONNECTION=Server=localhost;Database=Myoffice_ACPD;Trusted_Connection=True;TrustServerCertificate=True;
```

或使用 User Secrets / `appsettings.Development.json` 的 `ConnectionStrings:MyofficeAcpd`（與 `Program.cs` 讀取邏輯一致）。請勿將含密碼的連線字串提交版本庫。

## 空白資料庫初始化

於專案根目錄：

```powershell
sqlcmd -S localhost -E -i .\sql\init.sql
```

或使用：

```powershell
.\setup-local.ps1
```

（執行 `init.sql` 並寫入本機 User Secrets 連線字串。）

## 啟動應用程式

```powershell
cd MyOfficeAcpd
dotnet run
```

預設 profile 可能僅監聽 **HTTP**（例如 `http://localhost:5120`，見 `Properties/launchSettings.json`）。開發環境可開啟：

- API 文件：`http://localhost:<port>/scalar/v1`
- OpenAPI JSON：`http://localhost:<port>/openapi/v1.json`

HTTPS 可選：

```powershell
dotnet run --launch-profile https
```

## 整合測試架構

```mermaid
flowchart LR
    T[xUnit AccountApiTests]
    WAF[WebApplicationFactory]
    API[MyOfficeAcpd API]
    SQL[(Myoffice_ACPD)]
    T --> WAF --> API --> SQL
    T --> SqlClient[SqlClient 直接查詢]
    SqlClient --> SQL
```

| 元件 | 說明 |
|------|------|
| `SqlTestFixture` | 執行 `init.sql`、各測試前 `reset-test-data.sql`；建立 `WebApplicationFactory` |
| 連線 | 同 `MYOFFICE_ACPD_CONNECTION` 預設值，資料庫 **`Myoffice_ACPD`** |
| 驗證 | HTTP 狀態碼 + `CountAccountsAsync` / `GetAccountAsync` / `CountAuditLogsAsync` 等 |

### 執行指令

```powershell
dotnet test MyOfficeAcpd.Tests/MyOfficeAcpd.Tests.csproj
```

一鍵留存測試 log 與資料庫快照：

```powershell
.\scripts\save-test-evidence.ps1
```

輸出至 `docs/verification/logs/` 與 `docs/verification/runs/<時間戳>/`。

### 自動化測試涵蓋範圍（11 項）

| 測試方法 | HTTP | SQL Server 驗證重點 |
|----------|------|---------------------|
| `MalformedJson_Returns400_WithUnifiedErrorFormat` | POST 畸形 JSON | 400 為 `ErrorResponseDto`；未寫入帳號 |
| `Create_ThenGetByLocation_ReturnsSameAccount` | POST 201、GET | — |
| `IdempotentReplay_Returns200_SingleRow` | POST 重送 | 帳號僅 1 筆 |
| `SameKeyDifferentContent_Returns409` | POST | 筆數不變 |
| `InvalidEmailThenFix_DoesNotConsumeKey` | POST 400 再 201 | 失敗時 0 筆 |
| `Update_WritesAuditLog_OnceForDuplicatePut` | PUT | Audit 1 筆；重複 PUT 不增加 |
| `ListFilters_ReturnExpectedCounts` | GET 清單 | — |
| `Delete_ThenGetPutDelete_Return404` | DELETE / GET / PUT | — |
| `DeleteThenReplayPost_Returns409_NotInList` | DELETE + POST | 清單無該帳 |
| `Update_WhenAuditInsertBlocked_RollsBackAccount` | PUT | CHECK 約束致失敗 → 主檔不變、Audit 0 |
| `IdempotencyKey_PersistedAcrossNewClient` | POST 重送 | 新 HttpClient 仍 200、1 筆 |

### 自動化 vs 手動

| 項目 | 自動化 | 手動 |
|------|--------|------|
| 冪等、409、Audit、Rollback、清單篩選 | 已涵蓋 | 可選 SSMS 對帳 |
| **API 程序重啟**後同 Key POST | **未**涵蓋（僅新 `HttpClient`） | 見下方與 `docs/verification/` |

## 500 與交易 Rollback 驗證

**自動化：** `Update_WhenAuditInsertBlocked_RollsBackAccount` 對 `AccountAuditLogs` 加上 `CK_Test_BlockAudit`，PUT 觸發失敗後以 SqlClient 確認主檔未更新、Audit 筆數為 0，並在 `finally` 移除約束。

**手動概念：** 任一步驟使 Audit 插入失敗時，帳號欄位應保持 PUT 前值。

## 服務重啟與 Idempotency 持久化（建議手動）

1. `sqlcmd ... -i sql\reset-test-data.sql`
2. 啟動 API，POST 成功（記 `Idempotency-Key` 與 `id`）
3. `Ctrl+C` 停止後再 `dotnet run`
4. 相同 Key、與**首次成功快照等價**的 Body 再 POST
5. 預期 **200**、同一 `id`；若曾 PUT，Body 應反映**目前**主檔欄位

詳細步驟與截圖：`docs/verification/02-idempotency/testing-plan.md`（同資料夾 `screenshots/`）。

## 部署說明

本 Repository **未**包含 Dockerfile、CI 或雲端部署設定。部署時需自行：

- 設定 `MYOFFICE_ACPD_CONNECTION` 或對應設定
- 於目標環境執行 `sql/init.sql`
- 發佈 `dotnet publish` 產物並執行

## `docs/verification/` 用途

與測試**程式碼**分離，存放可選的 **log、SSMS 截圖、查詢腳本**（`verify-queries.sql`），供回歸或審查時重現「整合測試通過 + 資料庫肉眼對帳 + 重啟冪等」之證據，不參與編譯。