# 驗證證據專區（Verification）

與 `MyOfficeAcpd.Tests` 分離，存放**手動驗證截圖**、**測試 log** 與 **SSMS 查詢腳本**。  
Git push 或打包 zip 時，本目錄內檔案可依根目錄 `.gitignore` 規則一併納入版本庫或封存。

## 從這裡開始

**人工驗證（MT-01～MT-04）：** [manual-test-plan.md](manual-test-plan.md)

執行順序、API 步驟、可執行 SQL、通過條件與截圖檔名皆以該文件為唯一依據。

## 目錄

| 路徑 | 用途 |
|------|------|
| [manual-test-plan.md](manual-test-plan.md) | 正式人工測試計畫（MT-01～MT-04） |
| [verify-queries.sql](verify-queries.sql) | SSMS 快速查三表（輔助；細部 SQL 以 manual-test-plan 為準） |
| [screenshots/](screenshots/) | 證據截圖（檔名：`MT-01-*` … `MT-04-*`、`MT-FINAL-*`） |
| [logs/](logs/) | 最新 `test-run-log.txt` |
| [runs/](runs/) | 每次 `save-test-evidence.ps1` 時間戳備份 |

## 建議截圖檔名（與 manual-test-plan 一致）

| 檔名 | 對應案例 |
|------|----------|
| `MT-01-api-create-replay.png` / `MT-01-database-check.png` | MT-01 |
| `MT-02-api-restart.png`（可含 DB 查詢） | MT-02 |
| `MT-03-api-update.png` / `MT-03-audit-log.png` | MT-03 |
| `MT-04-rollback-api.png` / `MT-04-database-check.png` | MT-04 |
| `MT-FINAL-dotnet-test.png` | 收尾自動化測試（選用） |

總量建議 **4～6 張**；路徑一律為 `docs/verification/screenshots/`。

## 一鍵測試 log（人工驗證完成後）

```powershell
# 專案根目錄；建議先 Ctrl+C 停止手動 dotnet run
.\scripts\save-test-evidence.ps1
```

產出 `docs/verification/logs/test-run-log.txt` 與 `runs/<時間戳>/`。細節見 [manual-test-plan.md](manual-test-plan.md) 之「收尾步驟」。

## 技術說明

自動化測試架構見 [../testing-and-deployment.md](../testing-and-deployment.md)。