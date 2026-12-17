# 04 — API 錯誤處理人工驗證

索引：[manual-test-plan.md](../manual-test-plan.md)

## 測試目的

確認錯誤回應為統一 JSON：`{ "message", "code" }`（見 `docs/api-reference.md`）。

- **驗證失敗** → **400**、`bad_request`
- **畸形 JSON** → **400**、`bad_request`（非 HTML 錯誤頁）

## 前置條件

- `reset-test-data.sql`（錯誤案例不應誤建主檔）。
- API 運行中。

## 操作步驟

### 1. 驗證錯誤（無效 Email）

| URL | `{base}/api/myofficeacpd` |
| Method | `POST` |
| Headers | `Idempotency-Key: err-valid-01`，`Content-Type: application/json` |
| Body | `{"name":"錯誤測試","email":"not-an-email"}` |
| 預期狀態碼 | **400** |
| 預期 Body | 含 `"code":"bad_request"`（`message` 為人可讀說明） |

確認 `dbo.MyOffice_ACPD` **無**新增列（SSMS 或後續 POST 同 Key 仍可 201）。

### 2. 畸形 JSON

| URL | `{base}/api/myofficeacpd` |
| Method | `POST` |
| Headers | `Idempotency-Key: err-json-01`，`Content-Type: application/json` |
| Body | 僅 `{`（不完整 JSON） |
| 預期狀態碼 | **400** |
| 預期 Body | `"code":"bad_request"` |

對照自動化：`MalformedJson_Returns400_WithUnifiedErrorFormat`。

### 選用：404

對不存在的 `id` 執行 `GET {base}/api/myofficeacpd/00000000000000000000` → **404**，`not_found`（可不截圖）。

## 預期結果

| 案例 | HTTP | `code` |
|------|------|--------|
| 無效 Email | 400 | `bad_request` |
| 畸形 JSON | 400 | `bad_request` |

## 實際結果

| 案例 | 實際狀態碼 | `code` | 備註 |
|------|------------|--------|------|
| 無效 Email | | | |
| 畸形 JSON | | | |

## 對應截圖

**建議 1 張**（兩案例可併同一 Scalar 畫面）。

| 檔案 | 必截 | 說明 |
|------|------|------|
| `screenshots/01-validation-error.png` | 擇一 | **400** + JSON 結構 |
| `screenshots/02-malformed-json.png` | **必截** | 畸形 Body **400** + 同格式（可與上併） |

### 證據預覽

<!-- ![錯誤格式](screenshots/02-malformed-json.png) -->

**通過：** 兩者皆 400 且 JSON 含 `message` 與 `code`。