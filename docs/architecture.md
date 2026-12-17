# 系統與資料庫架構

## 系統概述

MyOffice ACPD 為 **ASP.NET Core .NET 10** Web API，提供帳號資料（姓名、Email）的新增、查詢、更新與邏輯刪除。資料持久化於 **SQL Server** 資料庫 `Myoffice_ACPD`。本專案為純後端 API，不含前端、JWT、RBAC 或容器化部署腳本。

## 分層架構與依賴注入

請求由 Kestrel 接收後，依下列順序處理：

```mermaid
flowchart TB
    Client[HTTP Client]
    MW[ExceptionMiddleware]
    C[MyOfficeAcpdController]
    S[AccountService]
    R[AccountRepository]
    EF[AppDbContext / EF Core]
    DB[(SQL Server Myoffice_ACPD)]

    Client --> MW --> C --> S --> R --> EF --> DB
    S --> EF
```

| 層級 | 類別 | 職責 |
|------|------|------|
| Middleware | `ExceptionMiddleware` | 未處理例外 → HTTP 500，JSON 一般訊息，細節寫入日誌 |
| Controller | `MyOfficeAcpdController` | HTTP 路由、狀態碼、Header（`Idempotency-Key`）、DTO 進出 |
| Service | `AccountService` | 冪等邏輯、交易、驗證後業務規則 |
| Repository | `AccountRepository` | EF Core 查詢與實體新增 |
| Data | `AppDbContext` | 對應資料表、索引、定序 |
| 工具 | `AccountIdGenerator` | 產生 20 字元大寫英數 `ACPD_SID` |

`Program.cs` 註冊：

- `AddDbContext<AppDbContext>`（`UseSqlServer`）
- `IAccountRepository` → `AccountRepository`（Scoped）
- `IAccountService` → `AccountService`（Scoped）
- `IAccountIdGenerator` → `AccountIdGenerator`（Singleton）

連線字串優先順序：環境變數 `MYOFFICE_ACPD_CONNECTION` → 設定 `ConnectionStrings:MyofficeAcpd` → 啟動失敗。

開發環境另提供 OpenAPI（`/openapi/v1.json`）與 Scalar UI（`/scalar/v1`）。

## 資料庫設計

資料庫名稱：**`Myoffice_ACPD`**。初始化腳本：`sql/init.sql`。

### ER 圖（邏輯關聯）

```mermaid
erDiagram
    MyOffice_ACPD {
        char20 ACPD_SID PK
        nvarchar60 ACPD_Cname
        nvarchar60 ACPD_Email
        bit IsDeleted
        datetime2 CreatedAt
        datetime2 UpdatedAt
    }
    IdempotencyRecords {
        bigint Id PK
        varchar64 RequestKey UK "BIN2"
        nvarchar60 RequestName
        nvarchar60 RequestEmail
        char20 AccountId FK
        datetime2 CreatedAt
    }
    AccountAuditLogs {
        bigint Id PK
        char20 AccountId
        nvarchar60 OldName
        nvarchar60 NewName
        nvarchar60 OldEmail
        nvarchar60 NewEmail
        datetime2 ChangedAt
    }
    IdempotencyRecords }o--|| MyOffice_ACPD : AccountId
    AccountAuditLogs }o--|| MyOffice_ACPD : AccountId
```

### 資料表摘要

| 資料表 | 用途 |
|--------|------|
| `dbo.MyOffice_ACPD` | 帳號主檔（API 的 `id` / `name` / `email`） |
| `dbo.IdempotencyRecords` | POST 冪等：Key、首次成功請求快照、對應帳號 ID |
| `dbo.AccountAuditLogs` | PUT 變更姓名或 Email 時的異動紀錄 |

| 欄位（主檔） | 型別 | 說明 |
|--------------|------|------|
| `ACPD_SID` | `CHAR(20)` PK | 服務產生，大寫 A–Z / 0–9 |
| `ACPD_Cname` | `NVARCHAR(60)` | 姓名 |
| `ACPD_Email` | `NVARCHAR(60)` | Email（**非** UNIQUE，允許多筆帳號相同 Email） |
| `IsDeleted` | `BIT` | 邏輯刪除 |
| `CreatedAt` / `UpdatedAt` | `DATETIME2` | UTC 由應用程式或預設值寫入 |

`IdempotencyRecords.RequestKey`：`VARCHAR(64)`，定序 **`Latin1_General_100_BIN2`**，**UNIQUE**，確保 Key **區分大小寫**。

## Idempotency 設計

### 流程

```mermaid
flowchart TD
    A[POST + Idempotency-Key] --> B{Key / Body 合法?}
    B -->|否| R400[400 不寫入 Key]
    B -->|是| C{DB 已有 Key?}
    C -->|否| D[Transaction: 新增帳號 + IdempotencyRecords]
    D --> E[201 Created]
    C -->|是| F{Body 與快照等價?}
    F -->|否| R409a[409 Conflict]
    F -->|是| G{帳號存在且未刪除?}
    G -->|否| R409b[409 已刪除等]
    G -->|是| H[200 回傳目前帳號資料]
```

| 項目 | 說明 |
|------|------|
| **保存方式** | 表 `IdempotencyRecords`：`RequestKey`、`RequestName`、`RequestEmail`（首次成功時正規化後的快照）、`AccountId` |
| **選擇理由** | 程序重啟後仍可辨識；唯一索引避免併發雙寫；快照用於與重送內容比對（**區分大小寫**），回傳資料則讀取**目前**主檔 |
| **已知限制** | 未實作 Key TTL 與背景清理，紀錄會累積至手動 `reset-test-data.sql`；帳號邏輯刪除後同 Key 重送為 **409**；未額外實作分散式鎖處理同 Key 高併發搶佔 |

Key 規則：`AccountInputValidator.TryValidateIdempotencyKey` — 長度 1–64，字元集 `[A-Za-z0-9_-]`。

## PUT Transaction、Audit 與 Rollback

```mermaid
sequenceDiagram
    participant API
    participant Svc as AccountService
    participant DB as SQL Server

    API->>Svc: PUT id, name, email
    Svc->>Svc: 正規化與驗證
    alt 與現值相同
        Svc-->>API: 200 不寫 Audit
    else 有變更
        Svc->>DB: BEGIN TRANSACTION
        Svc->>DB: UPDATE MyOffice_ACPD
        Svc->>DB: INSERT AccountAuditLogs
        alt 成功
            Svc->>DB: COMMIT
            Svc-->>API: 200
        else 失敗
            Svc->>DB: ROLLBACK
            Svc-->>API: 500 via Middleware
        end
    end
```

- 異動紀錄僅在 **姓名或 Email 實際變更** 時新增一筆。
- `ExceptionMiddleware` 對未處理例外回 `{ "message", "code" }`，不回傳堆疊或連線字串。

## 安全控管

| 面向 | 實作 |
|------|------|
| 輸入驗證 | `AccountInputValidator`：Trim、長度 1–60、Email 單一 `@`、Email 不含空白 |
| SQL Injection | EF Core LINQ / `EF.Functions.Like`（參數化），未拼接使用者輸入為原始 SQL |
| 敏感設定 | `MYOFFICE_ACPD_CONNECTION` 或 User Secrets；勿將密碼提交版本庫 |
| 錯誤揭露 | 業務錯誤與管線錯誤皆盡量回 `ErrorResponseDto`：`InvalidModelStateResponseFactory`（Model 繫結失敗）、`ExceptionMiddleware` 攔截 `BadHttpRequestException` / `JsonException`（畸形 JSON）→ 400；未預期例外 → 500 |
| 伺服器指紋 | Kestrel `AddServerHeader = false` |

## 與文件相關的實作備註

- 對外 JSON 屬性名為小寫：`id`、`name`、`email`（見 `AccountResponseDto`）。
- DELETE 成功為 **204** 無 Body；找不到資源時 DELETE/GET/PUT 回 **404** 與 `ErrorResponseDto`。