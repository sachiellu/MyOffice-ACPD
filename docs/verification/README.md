# 驗證證據專區（Verification）

## 入口

**[manual-test-plan.md](manual-test-plan.md)** — 四項人工測試總索引與共通前置。

## 結構（Test Case–oriented）

```text
docs/verification/
├── manual-test-plan.md
├── 01-account-crud/
│   ├── testing-plan.md
│   └── screenshots/
├── 02-idempotency/
│   ├── testing-plan.md
│   └── screenshots/
├── 03-transaction/
│   ├── testing-plan.md
│   └── screenshots/
├── 04-api-error-handling/
│   ├── testing-plan.md
│   └── screenshots/
├── logs/                  ← dotnet test log（test-run-log.txt）
├── runs/
└── verify-queries.sql
```

審查某一主題時：**只開對應資料夾** → 讀 `testing-plan.md` → 同層 `screenshots/` 對照證據（計畫內可用 `![](screenshots/xxx.png)` 嵌入）。

## 截圖

- 每案例 **1～2 張**關鍵圖即可；全專案約 **4～6 張**。
- 檔名以各 `testing-plan.md`「對應截圖」為準。

## 收尾

人工驗證與截圖完成後：

```powershell
.\scripts\save-test-evidence.ps1
```

Log：[logs/test-run-log.txt](logs/test-run-log.txt)

## 技術說明

[../testing-and-deployment.md](../testing-and-deployment.md)