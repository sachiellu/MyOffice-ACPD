# 人工驗證總索引（Manual Test Plan）

以**測試案例為單位**管理計畫與證據：每個資料夾內含 `testing-plan.md` 與同層 `screenshots/`。審查時**只需進入該資料夾**，不必跨目錄找圖。

自動化測試仍以 `MyOfficeAcpd.Tests` 為準（11 項已通過）。**請先完成下列四項人工驗證並截圖，再執行** `dotnet test` 或 `scripts/save-test-evidence.ps1`（會跑 `reset-test-data.sql` 清空資料庫）。

冪等設計說明與驗證範圍摘要見 [README.md](../../README.md)（Idempotency Design Summary、Current Status）及 [testing-and-deployment.md](../testing-and-deployment.md)。

---

## 四項人工測試

| 順序 | 資料夾 | 主題 | 計畫 |
|------|--------|------|------|
| 1 | [01-account-crud/](01-account-crud/) | 帳號 CRUD（POST / GET / 清單 / PUT / DELETE） | [testing-plan.md](01-account-crud/testing-plan.md) |
| 2 | [02-idempotency/](02-idempotency/) | 冪等 Key、重送、**API 進程重啟** | [testing-plan.md](02-idempotency/testing-plan.md) |
| 3 | [03-transaction/](03-transaction/) | PUT + Audit、重複 PUT、交易 Rollback | [testing-plan.md](03-transaction/testing-plan.md) |
| 4 | [04-api-error-handling/](04-api-error-handling/) | 驗證錯誤與畸形 JSON（統一 400 格式） | [testing-plan.md](04-api-error-handling/testing-plan.md) |

**截圖求精：** 全專案建議 **4～6 張**關鍵圖；各 `testing-plan.md` 已標「必截」與可合併項目。

---

## 共通前置

```powershell
# 專案根目錄（各案例開跑前建議先 Reset）
sqlcmd -S localhost -E -i sql\reset-test-data.sql

cd MyOfficeAcpd
dotnet run
```

- Base URL 例：`http://localhost:5120`（以下文件以 `{base}` 表示）。
- Reset 前 SSMS 確認：`SELECT DB_NAME();` → **`Myoffice_ACPD`**。
- JSON：`id` → `ACPD_SID`，`name` → `ACPD_Cname`，`email` → `ACPD_Email`。

---

## 測試 log（自動化收尾）

人工截圖完成後：

```powershell
.\scripts\save-test-evidence.ps1
```

| 路徑 | 內容 |
|------|------|
| [logs/test-run-log.txt](logs/test-run-log.txt) | 最新 `dotnet test` 輸出 |
| [runs/](runs/) | 每次執行之時間戳備份 |

選用：將終端 **11 項通過** 畫面存為 `logs/dotnet-test-terminal.png`。

---

## 輔助

- [verify-queries.sql](verify-queries.sql) — SSMS 快速查三表  
- [README.md](README.md) — 本目錄說明  
- API：[../api-reference.md](../api-reference.md)

## 案例依賴說明

| 資料夾 | 說明 |
|--------|------|
| 01～04 | 建議**各自 Reset 後獨立執行**，證據不互相依賴。 |
| 03 Rollback | 需暫加 `CK_Test_BlockAudit`；截圖後**必須 DROP**（見該計畫）。 |

**定案結構，請勿再變更資料夾層級。**