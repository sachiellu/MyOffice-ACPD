# API 參考

基底路徑：`/api/myofficeacpd`  
內容類型：請求與成功回應皆為 `application/json`（DELETE 成功時無 Body）。

## 統一錯誤格式

業務錯誤、Model 繫結失敗，以及畸形 JSON（`BadHttpRequestException` / `JsonException`）皆使用：

```json
{
  "message": "人可讀訊息",
  "code": "bad_request | not_found | conflict | internal_error"
}
```

| HTTP | 常見 `code` | 情境 |
|------|-------------|------|
| 400 | `bad_request` | 無效 Header、Body、驗證失敗 |
| 404 | `not_found` | 帳號不存在或已邏輯刪除 |
| 409 | `conflict` | 冪等 Key 與先前成功內容衝突、或刪除後重送 |
| 500 | `internal_error` | 未預期例外（含交易失敗後拋出） |

## 資料模型（DTO）

**請求** `AccountRequestDto`：

```json
{
  "name": "字串，必填",
  "email": "字串，必填"
}
```

**成功回應** `AccountResponseDto`：

```json
{
  "id": "20 字元大寫英數",
  "name": "字串",
  "email": "字串"
}
```

驗證規則（後端）：Trim 後 `name` / `email` 長度 1–60；`email` 恰好一個 `@`，兩側非空，且不含任何空白字元。

---

## 1. 新增帳號

| 項目 | 值 |
|------|-----|
| Method / Path | `POST /api/myofficeacpd` |
| Headers | **`Idempotency-Key`**（必填）：1–64 字元，`[A-Za-z0-9_-]`，區分大小寫 |
| Body | `AccountRequestDto` |

| 狀態碼 | 說明 |
|--------|------|
| **201** | 首次以此 Key 成功建立；Body 為帳號 JSON；`Location` 指向單筆查詢 |
| **200** | 相同 Key + 等價內容重送；Body 為**目前**帳號資料 |
| **400** | Key 或 Body 無效；**不**消耗 Key |
| **409** | 相同 Key 但內容與首次快照不同；或帳號已刪除無法重放 |

**範例 — 首次建立**

```http
POST /api/myofficeacpd
Idempotency-Key: demo-create-01
Content-Type: application/json

{
  "name": "測試使用者",
  "email": "demo@example.com"
}
```

```json
HTTP/1.1 201 Created
Location: /api/myofficeacpd/ABCDEF0123456789ABCD

{
  "id": "ABCDEF0123456789ABCD",
  "name": "測試使用者",
  "email": "demo@example.com"
}
```

---

## 2. 查詢單筆

| 項目 | 值 |
|------|-----|
| Method / Path | `GET /api/myofficeacpd/{id}` |
| Headers | 無特殊要求 |

| 狀態碼 | 說明 |
|--------|------|
| **200** | 找到未刪除帳號 |
| **404** | 不存在或已邏輯刪除 |

---

## 3. 更新帳號

| 項目 | 值 |
|------|-----|
| Method / Path | `PUT /api/myofficeacpd/{id}` |
| Body | 完整 `name` 與 `email`（規則同新增） |

| 狀態碼 | 說明 |
|--------|------|
| **200** | 更新成功或內容與現值相同（相同時不新增 Audit） |
| **400** | Body 無效 |
| **404** | 不存在或已刪除 |
| **500** | 更新與 Audit 同一交易失敗並 Rollback |

---

## 4. 刪除帳號

| 項目 | 值 |
|------|-----|
| Method / Path | `DELETE /api/myofficeacpd/{id}` |

| 狀態碼 | 說明 |
|--------|------|
| **204** | 邏輯刪除成功，無 Body |
| **404** | 不存在或已刪除 |

刪除後：GET / PUT / DELETE 同 id 皆為 **404**；清單不包含該筆。原 POST 的 Idempotency Key 仍保留，同 Key 重送 POST 為 **409**。

---

## 5. 查詢清單

| 項目 | 值 |
|------|-----|
| Method / Path | `GET /api/myofficeacpd` |
| Query | `name`、`email`（可單獨或同時使用） |

| 參數 | 行為 |
|------|------|
| `name` | Trim 後非空則子字串比對 `ACPD_Cname`（資料庫預設定序，ASCII 不分大小寫） |
| `email` | 同上，比對 `ACPD_Email` |
| 兩者皆提供 | **AND** 條件 |
| 皆省略或 Trim 後為空 | 列出所有未刪除帳號 |

| 狀態碼 | 說明 |
|--------|------|
| **200** | JSON **陣列**；無資料為 `[]` |

**範例**

```http
GET /api/myofficeacpd?name=Lin&email=office
```

```json
[
  {
    "id": "ABCDEF0123456789ABCD",
    "name": "Lin 測試",
    "email": "office@example.com"
  }
]
```