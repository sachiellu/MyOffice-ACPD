# 03 — 交易（Transaction）與 Audit 人工驗證

索引：[manual-test-plan.md](../manual-test-plan.md)

## 測試目的

- PUT 變更姓名/Email 時，於**同一交易**更新主檔並寫入 **一筆** `AccountAuditLogs`。
- **完全相同**之第二次 PUT：**200** 且 **不**新增 Audit。
- Audit 寫入失敗時 **Rollback**：主檔不變、Audit 無殘留、API **500**（非 400/404）。

## 前置條件

- **Part 1（Audit）** 與 **Part 2（Rollback）** 建議分兩次 Reset，或 Part 2 改用新帳號。
- SSMS、`dotnet run`。

---

## Part 1 — PUT 與 Audit

### 1. 建立帳號

| POST | `{base}/api/myofficeacpd` |
| Key | `txn-03-key` |
| Body | `{"name":"交易測試甲","email":"txn@example.com"}` |
| 預期 | **201** → `{AccountId}` |

### 2. 第一次 PUT

| PUT | `{base}/api/myofficeacpd/{AccountId}` |
| Body | `{"name":"交易測試乙","email":"txn-new@example.com"}` |
| 預期 | **200** |

### 3. 第二次 PUT（與步驟 2 相同）

| 預期 | **200**，Audit **仍 1 筆** |

### SQL

```sql
USE Myoffice_ACPD;

SELECT ACPD_Cname, ACPD_Email FROM dbo.MyOffice_ACPD WHERE ACPD_SID = N'{AccountId}';

SELECT Id, OldName, NewName, OldEmail, NewEmail, ChangedAt
FROM dbo.AccountAuditLogs
WHERE AccountId = N'{AccountId}'
ORDER BY Id;
```

預期：主檔為「乙」/ 新 Email；Audit **1 列**。

---

## Part 2 — Rollback（額外 DB 條件）

先 `reset-test-data.sql`，再 POST 新帳號：

| POST Key | `txn-rb-key` |
| Body | `{"name":"RollbackKeep","email":"rb@example.com"}` |

### 暫時約束（僅測試庫）

```sql
ALTER TABLE dbo.AccountAuditLogs
ADD CONSTRAINT CK_Test_BlockAudit CHECK (NewName <> N'BLOCK');
```

### 觸發失敗 PUT

| PUT Body | `{"name":"BLOCK","email":"block@example.com"}` |
| 預期 HTTP | **500**，`code`: `internal_error` |

### 驗證

```sql
SELECT ACPD_Cname, ACPD_Email FROM dbo.MyOffice_ACPD WHERE ACPD_SID = N'{AccountId}';

SELECT COUNT(*) AS AuditCount FROM dbo.AccountAuditLogs WHERE AccountId = N'{AccountId}';
```

預期：仍 `RollbackKeep` / `rb@example.com`；`AuditCount` = **0**。

### 還原（**必做**）

```sql
IF EXISTS (SELECT 1 FROM sys.check_constraints WHERE name = N'CK_Test_BlockAudit')
ALTER TABLE dbo.AccountAuditLogs DROP CONSTRAINT CK_Test_BlockAudit;
```

## 預期結果

| 項目 | 預期 |
|------|------|
| 第一次 PUT | 200 + 1 筆 Audit |
| 重複 PUT | 200 + Audit 仍 1 |
| 失敗 PUT | 500 + 主檔未改 + Audit 0 |
| 約束 | 已 DROP |

## 實際結果

| 項目 | 實際 | 備註 |
|------|------|------|
| Audit 筆數（重複 PUT 後） | | |
| Rollback HTTP | | |
| 主檔是否未變 | | |
| CHECK 已還原 | | |

## 對應截圖

**建議 1～2 張**。

| 檔案 | 必截 | 說明 |
|------|------|------|
| `screenshots/01-update.png` | 擇一 | PUT **200** 或 SSMS Audit **1 列** |
| `screenshots/02-rollback.png` | **必截** | PUT **500** + SQL 主檔未變 / Audit=0 |

### 證據預覽

<!-- ![Rollback](screenshots/02-rollback.png) -->

**通過：** Audit 行為符合；Rollback 後已 DROP 約束。