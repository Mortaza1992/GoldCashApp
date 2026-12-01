-- ============================================================
-- الملف مخطط قاعدة البيانات
-- الدور انشاء الجداول الاساسية والفهارس والقيود
-- ملاحظة هذا الملف آمن للتشغيل اكثر من مرة ولا يحذف اي بيانات
-- لاعادة بناء القاعدة من الصفر شغل الملف التالي اولا
-- 00_ResetDatabase.sql
-- ============================================================

USE master;
GO
IF DB_ID(N'GoldCashDB') IS NULL
    CREATE DATABASE GoldCashDB;
GO
USE GoldCashDB;
GO

-- ------------------------------------------------------------
-- جدول الاشخاص الحذف منطقي فقط ولا يوجد حذف متتابع للمعاملات
-- ------------------------------------------------------------
IF OBJECT_ID(N'dbo.Persons', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.Persons
    (
        PersonId   INT IDENTITY(1,1) NOT NULL,
        FullName   NVARCHAR(100) NOT NULL,
        IsDeleted  BIT           NOT NULL CONSTRAINT DF_Persons_IsDeleted DEFAULT(0),
        CreatedAt  DATETIME2     NOT NULL CONSTRAINT DF_Persons_CreatedAt DEFAULT(SYSDATETIME()),
        CONSTRAINT PK_Persons PRIMARY KEY (PersonId),
        CONSTRAINT CK_Persons_FullName CHECK (LEN(LTRIM(RTRIM(FullName))) > 0)
    );
    CREATE INDEX IX_Persons_FullName ON dbo.Persons(FullName);
END
GO

-- ------------------------------------------------------------
-- جدول المعاملات النقدية
-- العمود التالي يربط طرفي عملية التحويل بين النقدية والذهب
-- TransferGroupId
-- ------------------------------------------------------------
IF OBJECT_ID(N'dbo.CashTransactions', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.CashTransactions
    (
        CashTransactionId INT IDENTITY(1,1) NOT NULL,
        PersonId          INT              NOT NULL,
        Amount            DECIMAL(18,2)    NOT NULL,
        Currency          NVARCHAR(10)     NOT NULL,
        OperationType     NVARCHAR(20)     NOT NULL,
        IsCancelled       BIT              NOT NULL CONSTRAINT DF_CashTrans_IsCancelled DEFAULT(0),
        TransactionDate   DATETIME2        NOT NULL CONSTRAINT DF_CashTrans_Date DEFAULT(SYSDATETIME()),
        Notes             NVARCHAR(500)    NULL,
        TransferGroupId   UNIQUEIDENTIFIER NULL,
        CONSTRAINT PK_CashTransactions PRIMARY KEY (CashTransactionId),
        CONSTRAINT FK_CashTransactions_Persons FOREIGN KEY (PersonId) REFERENCES dbo.Persons(PersonId),
        CONSTRAINT CK_CashTransactions_Amount   CHECK (Amount > 0),
        CONSTRAINT CK_CashTransactions_Currency CHECK (Currency IN (N'TL', N'USD')),
        CONSTRAINT CK_CashTransactions_OpType   CHECK (OperationType IN (N'Deposit', N'Withdraw'))
    );
    CREATE INDEX IX_CashTransactions_Person   ON dbo.CashTransactions(PersonId, Currency, IsCancelled) INCLUDE (Amount, OperationType);
    CREATE INDEX IX_CashTransactions_Transfer ON dbo.CashTransactions(TransferGroupId) WHERE TransferGroupId IS NOT NULL;
END
GO

-- ------------------------------------------------------------
-- جدول معاملات الذهب
-- ------------------------------------------------------------
IF OBJECT_ID(N'dbo.GoldTransactions', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.GoldTransactions
    (
        GoldTransactionId INT IDENTITY(1,1) NOT NULL,
        PersonId          INT              NOT NULL,
        Weight            DECIMAL(18,3)    NOT NULL,
        Carat             INT              NOT NULL,
        CostAmount        DECIMAL(18,2)    NOT NULL,
        CostCurrency      NVARCHAR(10)     NOT NULL,
        OperationType     NVARCHAR(20)     NOT NULL,
        IsCancelled       BIT              NOT NULL CONSTRAINT DF_GoldTrans_IsCancelled DEFAULT(0),
        TransactionDate   DATETIME2        NOT NULL CONSTRAINT DF_GoldTrans_Date DEFAULT(SYSDATETIME()),
        Notes             NVARCHAR(500)    NULL,
        TransferGroupId   UNIQUEIDENTIFIER NULL,
        CONSTRAINT PK_GoldTransactions PRIMARY KEY (GoldTransactionId),
        CONSTRAINT FK_GoldTransactions_Persons FOREIGN KEY (PersonId) REFERENCES dbo.Persons(PersonId),
        CONSTRAINT CK_GoldTransactions_Weight       CHECK (Weight > 0),
        CONSTRAINT CK_GoldTransactions_Cost         CHECK (CostAmount >= 0),
        CONSTRAINT CK_GoldTransactions_CostCurrency CHECK (CostCurrency IN (N'TL', N'USD')),
        CONSTRAINT CK_GoldTransactions_OpType       CHECK (OperationType IN (N'Buy', N'Sell')),
        CONSTRAINT CK_GoldTransactions_Carat        CHECK (Carat IN (18, 21, 22, 24))
    );
    CREATE INDEX IX_GoldTransactions_Person   ON dbo.GoldTransactions(PersonId, Carat, IsCancelled) INCLUDE (Weight, OperationType);
    CREATE INDEX IX_GoldTransactions_Transfer ON dbo.GoldTransactions(TransferGroupId) WHERE TransferGroupId IS NOT NULL;
END
GO
