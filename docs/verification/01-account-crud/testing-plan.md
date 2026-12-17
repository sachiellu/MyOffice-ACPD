# 01 — 帳號 CRUD 人工驗證

索引：[manual-test-plan.md](../manual-test-plan.md)

## 測試目的

驗證帳號 **建立 → 單筆查詢 → 條件清單 → 更新 → 邏輯刪除** 全流程與 HTTP 狀態碼符合 `docs/api-reference.md`。

## 前置條件

- 已執行 `sql\reset-test-data.sql`，API 已 `dotnet run`。
- 工具：Scalar / Postman、SSMS（選用對帳）。

## 操作步驟

### 1. 建立（POST）

| 項目 | 內容 |
|------|------|
| URL | `{base}/api/myofficeacpd` |
| Method | `POST` |
| Headers | `Content-Type: application/json`，`Idempotency-Key: crud-01-key` |
| Body | `{"name":"CRUD測試","email":"crud@example.com"}` |

記錄回應 `id` 為 `{AccountId}`。

### 2. 單筆查詢（GET）

| URL | `{base}/api/myofficeacpd/{AccountId}` |
| Method | `GET` |
| 預期 | **200**，Body 與建立一致 |

### 3. 清單（GET）

| URL | `{base}/api/myofficeacpd?name=CRUD` |
| Method | `GET` |
| 預期 | **200**，陣列至少 1 筆且含 `{AccountId}` |

### 4. 更新（PUT）

| URL | `{base}/api/myofficeacpd/{AccountId}` |
| Method | `PUT` |
| Body | `{"name":"CRUD已更新","email":"crud-updated@example.com"}` |
| 預期 | **200** |

### 5. 邏輯刪除（DELETE）

| URL | `{base}/api/myofficeacpd/{AccountId}` |
| Method | `DELETE` |
| 預期 | **204**，無 Body |

### 6. 刪除後查詢

| URL | `GET {base}/api/myofficeacpd/{AccountId}` |
| 預期 | **404** |

### 選用 SSMS

```sql
USE Myoffice_ACPD;
SELECT ACPD_SID, ACPD_Cname, ACPD_Email, IsDeleted FROM dbo.MyOffice_ACPD;
```

刪除後該列 `IsDeleted` 應為 **1**（若仍查得到列）。

## 預期結果

| 步驟 | HTTP | 要點 |
|------|------|------|
| POST | 201 | 新 `id`，`Location` 可 GET |
| GET 單筆 | 200 | 資料正確 |
| GET 清單 | 200 | 篩選含該帳號 |
| PUT | 200 | 姓名 Email 已變 |
| DELETE | 204 | — |
| GET 刪除後 | 404 | — |

## 實際結果

（執行後填寫）

| 步驟 | 實際狀態碼 | 備註 |
|------|------------|------|
| POST | | |
| GET 單筆 | | |
| GET 清單 | | |
| PUT | | |
| DELETE | | |
| GET 刪除後 | | |

## 對應截圖

**建議 1～2 張**（可將 Scalar 多步驟拼成一張，或另附 SSMS）。

| 檔案 | 必截 | 說明 |
|------|------|------|
| `screenshots/01-create.png` | 建議 | POST **201** 與 `id` |
| `screenshots/02-query.png` | 可併 | GET 單筆 **200** 或清單 |
| `screenshots/03-update-delete.png` | 建議 | PUT **200** + DELETE **204** + GET **404**（可合併一張） |

### 證據預覽（截圖後取消註解）

<!-- 完成後改為實際檔名並取消註解 -->
<!-- ![建立](screenshots/01-create.png) -->
<!-- ![查詢](screenshots/02-query.png) -->
<!-- ![更新與刪除](screenshots/03-update-delete.png) -->

**通過：** 上表預期 HTTP 皆符合，且刪除後 GET 為 404。