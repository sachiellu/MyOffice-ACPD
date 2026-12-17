# MyOffice ACPD API

ASP.NET Core **.NET 10** Web API，提供帳號資料（姓名、Email）的 CRUD 與清單查詢。資料儲存於 **SQL Server**，支援 **POST 冪等（Idempotency-Key）** 與 **PUT 交易性異動紀錄**。

## 主要功能

- 帳號新增、單筆查詢、更新、邏輯刪除、條件清單
- `Idempotency-Key` 持久化於資料庫，避免重送重複建立
- 更新時於同一交易寫入 `AccountAuditLogs`
- 統一 JSON 錯誤格式與輸入驗證（EF Core 參數化查詢）

## 技術棧

| 類別 | 技術 |
|------|------|
| Runtime | .NET 10 |
| Web | ASP.NET Core Web API |
| ORM | Entity Framework Core 10 + SQL Server |
| 測試 | xUnit、`WebApplicationFactory`、`Microsoft.Data.SqlClient` |
| API 文件（開發） | OpenAPI + Scalar |

## 架構摘要

Client → `ExceptionMiddleware` → Controller → Service → Repository → SQL Server（`Myoffice_ACPD`）。

詳見 [docs/architecture.md](docs/architecture.md)（含 ER 圖、冪等與交易流程）。

## 資料庫與安全摘要

- 主檔 `dbo.MyOffice_ACPD`；輔表 `IdempotencyRecords`、`AccountAuditLogs`
- 連線：`MYOFFICE_ACPD_CONNECTION` 或 User Secrets / 設定檔
- 輸入正規化、錯誤回應不暴露堆疊與連線細節

## 安裝與設定

**需求：** .NET 10 SDK、SQL Server、`sqlcmd`

```powershell
# 專案根目錄
.\setup-local.ps1
```

或手動：

```powershell
sqlcmd -S localhost -E -i .\sql\init.sql
```

連線字串範例（環境變數）：

```text
Server=localhost;Database=Myoffice_ACPD;Trusted_Connection=True;TrustServerCertificate=True;
```

## 執行應用程式

```powershell
cd MyOfficeAcpd
dotnet run
```

依終端機顯示的 URL 開啟 `/scalar/v1`。詳見 [docs/testing-and-deployment.md](docs/testing-and-deployment.md)。

## 測試

```powershell
dotnet test MyOfficeAcpd.Tests/MyOfficeAcpd.Tests.csproj
```

**驗證紀錄與人工測試計畫：** [docs/verification/manual-test-plan.md](docs/verification/manual-test-plan.md)（[目錄說明](docs/verification/README.md)）

可選一鍵測試 log：`.\scripts\save-test-evidence.ps1`

## Idempotency Design Summary

- **保存方式**：於 SQL Server 建立獨立資料表 `dbo.IdempotencyRecords`，以區分大小寫定序（`BIN2`）保存 `RequestKey`，並記錄首次成功新增時的 `RequestName`、`RequestEmail` 快照與對應 `AccountId`。
- **選擇理由**：相較於記憶體快取，寫入 SQL Server 可在服務進程重啟後仍維持冪等辨識，且能與帳號資料共用資料庫交易管理與一致性備份。
- **已知限制**：目前未實作鍵值自動過期（TTL）與背景清理排程，請求識別碼紀錄會持續累積至手動重置測試資料為止；此外，未額外實作分散式鎖處理同 Key 高併發搶佔情境。

## Current Status & Verification Notes

- **目前狀態**：5 支核心 API 端點、SQL 初始化／重置腳本與 11 項 SQL Server 整合測試皆已完成並通過；服務重啟冪等性與 SSMS 資料對帳透過人工驗證計畫執行並留存紀錄。
- **人工驗證補充**：交易故障情境下的 500 回應與資料回滾，以及服務重啟後的冪等持久化驗證步驟及預期結果，詳見 [docs/testing-and-deployment.md](docs/testing-and-deployment.md) 與 [docs/verification/manual-test-plan.md](docs/verification/manual-test-plan.md)。

## API 文件

- [docs/api-reference.md](docs/api-reference.md) — 五個端點、狀態碼、範例 JSON
- [docs/testing-and-deployment.md](docs/testing-and-deployment.md) — 測試架構、手動驗證、部署注意事項

## 專案結構

```text
1217-myoffice-acpd/
├── MyOfficeAcpd/              Web API 專案
├── MyOfficeAcpd.Tests/       整合測試
├── sql/                       init.sql、reset-test-data.sql
├── scripts/                   save-test-evidence.ps1
├── docs/
│   ├── architecture.md
│   ├── api-reference.md
│   ├── testing-and-deployment.md
│   └── verification/          manual-test-plan.md + 01～04 測試案例資料夾
├── setup-local.ps1
└── README.md
```