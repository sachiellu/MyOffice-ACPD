IF DB_ID(N'Myoffice_ACPD') IS NULL
BEGIN
    CREATE DATABASE Myoffice_ACPD;
END
GO

USE Myoffice_ACPD;
GO

IF OBJECT_ID(N'dbo.MyOffice_ACPD', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.MyOffice_ACPD (
        ACPD_SID   CHAR(20)     NOT NULL,
        ACPD_Cname NVARCHAR(60) NOT NULL,
        ACPD_Email NVARCHAR(60) NOT NULL,
        IsDeleted  BIT          NOT NULL CONSTRAINT DF_MyOffice_ACPD_IsDeleted DEFAULT (0),
        CreatedAt  DATETIME2    NOT NULL CONSTRAINT DF_MyOffice_ACPD_CreatedAt DEFAULT (SYSUTCDATETIME()),
        UpdatedAt  DATETIME2    NOT NULL CONSTRAINT DF_MyOffice_ACPD_UpdatedAt DEFAULT (SYSUTCDATETIME()),
        CONSTRAINT PK_MyOffice_ACPD PRIMARY KEY (ACPD_SID)
    );
END
GO

IF OBJECT_ID(N'dbo.AccountAuditLogs', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.AccountAuditLogs (
        Id         BIGINT IDENTITY(1,1) NOT NULL,
        AccountId  CHAR(20)     NOT NULL,
        OldName    NVARCHAR(60) NOT NULL,
        NewName    NVARCHAR(60) NOT NULL,
        OldEmail   NVARCHAR(60) NOT NULL,
        NewEmail   NVARCHAR(60) NOT NULL,
        ChangedAt  DATETIME2    NOT NULL CONSTRAINT DF_AccountAuditLogs_ChangedAt DEFAULT (SYSUTCDATETIME()),
        CONSTRAINT PK_AccountAuditLogs PRIMARY KEY (Id)
    );
END
GO

IF OBJECT_ID(N'dbo.IdempotencyRecords', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.IdempotencyRecords (
        Id           BIGINT IDENTITY(1,1) NOT NULL,
        RequestKey   VARCHAR(64) COLLATE Latin1_General_100_BIN2 NOT NULL,
        RequestName  NVARCHAR(60) NOT NULL,
        RequestEmail NVARCHAR(60) NOT NULL,
        AccountId    CHAR(20)     NOT NULL,
        CreatedAt    DATETIME2    NOT NULL CONSTRAINT DF_IdempotencyRecords_CreatedAt DEFAULT (SYSUTCDATETIME()),
        CONSTRAINT PK_IdempotencyRecords PRIMARY KEY (Id),
        CONSTRAINT UQ_IdempotencyRecords_RequestKey UNIQUE (RequestKey)
    );
END
GO