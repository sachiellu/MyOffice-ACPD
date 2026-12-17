/*
  SSMS 輔助查詢（細部步驟與欄位說明見 docs/verification/manual-test-plan.md）
  建議截圖檔名：MT-01-database-check.png、MT-03-audit-log.png 等（見 README）
  資料庫: Myoffice_ACPD
*/
USE Myoffice_ACPD;
GO

-- 1. 主檔：evidence 流程後應 1 筆，且為 PUT 後「王大明 / daming@example.com」
SELECT * FROM dbo.MyOffice_ACPD;
GO

-- 2. 異動紀錄：應 1 筆（王小明→王大明）；重複 PUT 不應多寫
SELECT * FROM dbo.AccountAuditLogs;
GO

-- 3. 冪等：應 1 筆，快照仍為首次「王小明 / ming@example.com」
SELECT * FROM dbo.IdempotencyRecords;
GO

-- （選用）RequestKey 區分大小寫
SELECT c.name, c.collation_name
FROM sys.columns c
WHERE c.object_id = OBJECT_ID(N'dbo.IdempotencyRecords') AND c.name = N'RequestKey';
GO