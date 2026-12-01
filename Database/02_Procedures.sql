-- ============================================================
-- الملف الاجراءات المخزنة
-- الدور توفير كل عمليات القراءة والكتابة في النظام
-- كل عملية كتابة تتم داخل ترانزاكشن واحد مع قفل صف الشخص
-- حتى لا يحدث سحب مزدوج عند تنفيذ عمليتين في نفس اللحظة
-- كذلك يتم التحقق من الارصدة داخل قاعدة البيانات نفسها
-- وليس في الواجهة فقط
--
-- اكواد الارجاع الموحدة لجميع الاجراءات
--   0  نجاح
--   1  مبلغ غير صالح
--   2  وزن غير صالح
--   3  عيار غير مدعوم
--   4  عملة غير مدعومة
--   5  رصيد نقدي غير كاف او ان العملية تجعل الرصيد سالبا
--   6  وزن ذهب غير كاف او ان العملية تجعل الوزن سالبا
--   7  الحساب غير موجود او ملغي
--   8  المعاملة غير موجودة
--   9  المعاملة ملغاة مسبقا
--   10 المعاملة ناتجة عن تحويل ولا يمكن تعديلها بل يمكن الغاؤها فقط
--   11 نوع عملية غير صالح
--   12 الاسم فارغ
--   13 العنصر فعال مسبقا ولا يحتاج لاعادة تفعيل
-- ============================================================
USE GoldCashDB;
GO

-- ============================================================
-- قسم الاشخاص
-- ============================================================

-- جلب جميع الاشخاص مع ترتيب الفعالين اولا
CREATE OR ALTER PROCEDURE dbo.usp_Persons_GetAll
AS
BEGIN
    SET NOCOUNT ON;

    SELECT PersonId, FullName, IsDeleted, CreatedAt
    FROM dbo.Persons
    ORDER BY IsDeleted, FullName;
END
GO

-- اضافة شخص جديد
-- المخرج NewId هو رقم الشخص الجديد
CREATE OR ALTER PROCEDURE dbo.usp_Persons_Insert
    @FullName NVARCHAR(100),
    @NewId    INT = NULL OUTPUT
AS
BEGIN
    SET NOCOUNT ON;

    -- تنظيف الاسم من الفراغات الزائدة
    SET @FullName = LTRIM(RTRIM(ISNULL(@FullName, N'')));

    -- رفض الاسم الفارغ
    IF LEN(@FullName) = 0 RETURN 12;

    INSERT INTO dbo.Persons(FullName) VALUES(@FullName);
    SET @NewId = CAST(SCOPE_IDENTITY() AS INT);
    RETURN 0;
END
GO

-- تعديل اسم شخص فعال
CREATE OR ALTER PROCEDURE dbo.usp_Persons_Update
    @PersonId INT,
    @FullName NVARCHAR(100)
AS
BEGIN
    SET NOCOUNT ON;

    SET @FullName = LTRIM(RTRIM(ISNULL(@FullName, N'')));
    IF LEN(@FullName) = 0 RETURN 12;

    UPDATE dbo.Persons
    SET FullName = @FullName
    WHERE PersonId = @PersonId AND IsDeleted = 0;

    -- لا يوجد صف متأثر يعني ان الحساب غير موجود او ملغي
    IF @@ROWCOUNT = 0 RETURN 7;
    RETURN 0;
END
GO

-- الغاء حساب شخص الغاء منطقيا وليس حذفا
CREATE OR ALTER PROCEDURE dbo.usp_Persons_SoftDelete
    @PersonId INT
AS
BEGIN
    SET NOCOUNT ON;

    UPDATE dbo.Persons
    SET IsDeleted = 1
    WHERE PersonId = @PersonId AND IsDeleted = 0;

    IF @@ROWCOUNT = 0 RETURN 7;
    RETURN 0;
END
GO

-- اعادة تفعيل حساب شخص ملغي
-- المعاملات لا تتغير لان الغاء الحساب لا يلغي معاملاته
CREATE OR ALTER PROCEDURE dbo.usp_Persons_Restore
    @PersonId INT
AS
BEGIN
    SET NOCOUNT ON;

    DECLARE @IsDeleted BIT;

    SELECT @IsDeleted = IsDeleted
    FROM dbo.Persons WITH (UPDLOCK)
    WHERE PersonId = @PersonId;

    IF @IsDeleted IS NULL RETURN 7;
    IF @IsDeleted = 0 RETURN 13;

    UPDATE dbo.Persons SET IsDeleted = 0 WHERE PersonId = @PersonId;
    RETURN 0;
END
GO

-- ============================================================
-- قسم النقدية
-- ============================================================

-- جلب معاملات نقدية لشخص مع الفلاتر
-- StateFilter  0 الكل  1 فعال  2 ملغي
-- OpFilter     0 الكل  1 ايداع  2 سحب
CREATE OR ALTER PROCEDURE dbo.usp_Cash_GetByPerson
    @PersonId    INT,
    @StateFilter TINYINT = 0,
    @OpFilter    TINYINT = 0,
    @Currency    NVARCHAR(10) = NULL
AS
BEGIN
    SET NOCOUNT ON;

    SELECT CashTransactionId, PersonId, Amount, Currency, OperationType,
           IsCancelled, TransactionDate, Notes, TransferGroupId
    FROM dbo.CashTransactions
    WHERE PersonId = @PersonId
      AND (@StateFilter = 0
           OR (@StateFilter = 1 AND IsCancelled = 0)
           OR (@StateFilter = 2 AND IsCancelled = 1))
      AND (@OpFilter = 0
           OR (@OpFilter = 1 AND OperationType = N'Deposit')
           OR (@OpFilter = 2 AND OperationType = N'Withdraw'))
      AND (@Currency IS NULL OR Currency = @Currency)
    ORDER BY TransactionDate DESC, CashTransactionId DESC;
END
GO

-- ملخص النقدية لكل عملة حسب المعاملات الفعالة فقط
CREATE OR ALTER PROCEDURE dbo.usp_Cash_GetSummary
    @PersonId INT
AS
BEGIN
    SET NOCOUNT ON;

    SELECT Currency,
           SUM(CASE WHEN OperationType = N'Deposit'  AND IsCancelled = 0 THEN Amount ELSE 0 END) AS TotalDeposit,
           SUM(CASE WHEN OperationType = N'Withdraw' AND IsCancelled = 0 THEN Amount ELSE 0 END) AS TotalWithdraw
    FROM dbo.CashTransactions
    WHERE PersonId = @PersonId
    GROUP BY Currency
    ORDER BY Currency;
END
GO

-- اضافة معاملة نقدية ايداع او سحب
-- السحب يتم التحقق من رصيد العملة داخل الترانزاكشن
CREATE OR ALTER PROCEDURE dbo.usp_Cash_Insert
    @PersonId      INT,
    @Amount        DECIMAL(18,2),
    @Currency      NVARCHAR(10),
    @OperationType NVARCHAR(20),
    @Notes         NVARCHAR(500) = NULL,
    @NewId         INT = NULL OUTPUT
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    -- التحقق من المدخلات
    IF @Amount IS NULL OR @Amount <= 0 RETURN 1;
    IF @Currency IS NULL OR @Currency NOT IN (N'TL', N'USD') RETURN 4;
    IF @OperationType IS NULL OR @OperationType NOT IN (N'Deposit', N'Withdraw') RETURN 11;

    SET @Notes = NULLIF(LTRIM(RTRIM(ISNULL(@Notes, N''))), N'');

    DECLARE @IsDeleted BIT, @Balance DECIMAL(18,2);

    BEGIN TRY
        BEGIN TRANSACTION;

        -- قفل صف الشخص للتأكد من وجوده وتسلسل العمليات عليه
        SELECT @IsDeleted = IsDeleted
        FROM dbo.Persons WITH (UPDLOCK, HOLDLOCK)
        WHERE PersonId = @PersonId;

        IF @IsDeleted IS NULL OR @IsDeleted = 1
        BEGIN
            ROLLBACK TRANSACTION;
            RETURN 7;
        END

        -- عند السحب يجب ان لا يتجاوز المبلغ رصيد العملة
        IF @OperationType = N'Withdraw'
        BEGIN
            SELECT @Balance = ISNULL(SUM(CASE WHEN OperationType = N'Deposit' THEN Amount ELSE -Amount END), 0)
            FROM dbo.CashTransactions
            WHERE PersonId = @PersonId AND Currency = @Currency AND IsCancelled = 0;

            IF @Balance < @Amount
            BEGIN
                ROLLBACK TRANSACTION;
                RETURN 5;
            END
        END

        INSERT INTO dbo.CashTransactions(PersonId, Amount, Currency, OperationType, Notes)
        VALUES(@PersonId, @Amount, @Currency, @OperationType, @Notes);
        SET @NewId = CAST(SCOPE_IDENTITY() AS INT);

        COMMIT TRANSACTION;
        RETURN 0;
    END TRY
    BEGIN CATCH
        IF XACT_STATE() <> 0 ROLLBACK TRANSACTION;
        THROW;
    END CATCH
END
GO

-- تعديل معاملة نقدية يدوية
-- المعاملات الناتجة عن تحويل لا تعدل
-- بعد التعديل يتم التأكد ان رصيد العملة القديمة والجديدة لم يصبح سالبا
CREATE OR ALTER PROCEDURE dbo.usp_Cash_Update
    @CashTransactionId INT,
    @Amount            DECIMAL(18,2),
    @Currency          NVARCHAR(10),
    @OperationType     NVARCHAR(20),
    @Notes             NVARCHAR(500) = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    IF @Amount IS NULL OR @Amount <= 0 RETURN 1;
    IF @Currency IS NULL OR @Currency NOT IN (N'TL', N'USD') RETURN 4;
    IF @OperationType IS NULL OR @OperationType NOT IN (N'Deposit', N'Withdraw') RETURN 11;

    SET @Notes = NULLIF(LTRIM(RTRIM(ISNULL(@Notes, N''))), N'');

    DECLARE @PersonId INT, @IsDeleted BIT, @OldCurrency NVARCHAR(10),
            @IsCancelled BIT, @GroupId UNIQUEIDENTIFIER;

    -- قراءة اولية لمعرفة صاحب المعاملة
    SELECT @PersonId = PersonId
    FROM dbo.CashTransactions
    WHERE CashTransactionId = @CashTransactionId;

    IF @PersonId IS NULL RETURN 8;

    BEGIN TRY
        BEGIN TRANSACTION;

        SELECT @IsDeleted = IsDeleted
        FROM dbo.Persons WITH (UPDLOCK, HOLDLOCK)
        WHERE PersonId = @PersonId;

        IF @IsDeleted = 1
        BEGIN
            ROLLBACK TRANSACTION;
            RETURN 7;
        END

        -- اعادة قراءة المعاملة بعد القفل
        SELECT @OldCurrency = Currency, @IsCancelled = IsCancelled, @GroupId = TransferGroupId
        FROM dbo.CashTransactions WITH (UPDLOCK)
        WHERE CashTransactionId = @CashTransactionId;

        IF @IsCancelled = 1
        BEGIN
            ROLLBACK TRANSACTION;
            RETURN 9;
        END

        IF @GroupId IS NOT NULL
        BEGIN
            ROLLBACK TRANSACTION;
            RETURN 10;
        END

        UPDATE dbo.CashTransactions
        SET Amount = @Amount, Currency = @Currency,
            OperationType = @OperationType, Notes = @Notes
        WHERE CashTransactionId = @CashTransactionId;

        -- التأكد ان التعديل لم يجعل رصيد اي عملة متأثرة سالبا
        IF EXISTS (SELECT 1
                   FROM dbo.CashTransactions
                   WHERE PersonId = @PersonId AND IsCancelled = 0
                     AND Currency IN (@OldCurrency, @Currency)
                   GROUP BY Currency
                   HAVING SUM(CASE WHEN OperationType = N'Deposit' THEN Amount ELSE -Amount END) < 0)
        BEGIN
            ROLLBACK TRANSACTION;
            RETURN 5;
        END

        COMMIT TRANSACTION;
        RETURN 0;
    END TRY
    BEGIN CATCH
        IF XACT_STATE() <> 0 ROLLBACK TRANSACTION;
        THROW;
    END CATCH
END
GO

-- الغاء معاملة نقدية
-- اذا كانت المعاملة طرفا في تحويل يتم الغاء الطرفين معا
-- ثم يتم التأكد من ان الارصدة لم تصبح سالبة
CREATE OR ALTER PROCEDURE dbo.usp_Cash_Cancel
    @CashTransactionId INT
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @PersonId INT, @IsDeleted BIT, @IsCancelled BIT,
            @GroupId UNIQUEIDENTIFIER, @CashCurrency NVARCHAR(10), @GoldCarat INT;

    SELECT @PersonId = PersonId
    FROM dbo.CashTransactions
    WHERE CashTransactionId = @CashTransactionId;

    IF @PersonId IS NULL RETURN 8;

    BEGIN TRY
        BEGIN TRANSACTION;

        SELECT @IsDeleted = IsDeleted
        FROM dbo.Persons WITH (UPDLOCK, HOLDLOCK)
        WHERE PersonId = @PersonId;

        IF @IsDeleted = 1
        BEGIN
            ROLLBACK TRANSACTION;
            RETURN 7;
        END

        SELECT @IsCancelled = IsCancelled, @GroupId = TransferGroupId, @CashCurrency = Currency
        FROM dbo.CashTransactions WITH (UPDLOCK)
        WHERE CashTransactionId = @CashTransactionId;

        IF @IsCancelled = 1
        BEGIN
            ROLLBACK TRANSACTION;
            RETURN 9;
        END

        UPDATE dbo.CashTransactions SET IsCancelled = 1
        WHERE CashTransactionId = @CashTransactionId;

        -- الغاء الطرف الاخر من التحويل ان وجد
        IF @GroupId IS NOT NULL
        BEGIN
            SELECT @GoldCarat = Carat FROM dbo.GoldTransactions WHERE TransferGroupId = @GroupId;
            UPDATE dbo.GoldTransactions SET IsCancelled = 1 WHERE TransferGroupId = @GroupId;
            UPDATE dbo.CashTransactions SET IsCancelled = 1 WHERE TransferGroupId = @GroupId;
        END

        -- رصيد العملة المتأثرة يجب ان لا يصبح سالبا
        IF EXISTS (SELECT 1
                   FROM dbo.CashTransactions
                   WHERE PersonId = @PersonId AND IsCancelled = 0 AND Currency = @CashCurrency
                   HAVING SUM(CASE WHEN OperationType = N'Deposit' THEN Amount ELSE -Amount END) < 0)
        BEGIN
            ROLLBACK TRANSACTION;
            RETURN 5;
        END

        -- وزن العيار المتأثر يجب ان لا يصبح سالبا
        IF @GoldCarat IS NOT NULL
           AND EXISTS (SELECT 1
                       FROM dbo.GoldTransactions
                       WHERE PersonId = @PersonId AND IsCancelled = 0 AND Carat = @GoldCarat
                       HAVING SUM(CASE WHEN OperationType = N'Buy' THEN Weight ELSE -Weight END) < 0)
        BEGIN
            ROLLBACK TRANSACTION;
            RETURN 6;
        END

        COMMIT TRANSACTION;
        RETURN 0;
    END TRY
    BEGIN CATCH
        IF XACT_STATE() <> 0 ROLLBACK TRANSACTION;
        THROW;
    END CATCH
END
GO

-- اعادة تفعيل معاملة نقدية ملغاة
-- اذا كانت المعاملة طرفا في تحويل يعاد تفعيل الطرفين معا
-- ثم يتم التأكد من ان الارصدة لم تصبح سالبة وان كانت ستصبح سالبة تلغى العملية كلها
CREATE OR ALTER PROCEDURE dbo.usp_Cash_Restore
    @CashTransactionId INT
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @PersonId INT, @IsDeleted BIT, @IsCancelled BIT,
            @GroupId UNIQUEIDENTIFIER, @CashCurrency NVARCHAR(10), @GoldCarat INT;

    SELECT @PersonId = PersonId
    FROM dbo.CashTransactions
    WHERE CashTransactionId = @CashTransactionId;

    IF @PersonId IS NULL RETURN 8;

    BEGIN TRY
        BEGIN TRANSACTION;

        SELECT @IsDeleted = IsDeleted
        FROM dbo.Persons WITH (UPDLOCK, HOLDLOCK)
        WHERE PersonId = @PersonId;

        -- حساب ملغي يجب اعادة تفعيله اولا
        IF @IsDeleted = 1
        BEGIN
            ROLLBACK TRANSACTION;
            RETURN 7;
        END

        SELECT @IsCancelled = IsCancelled, @GroupId = TransferGroupId, @CashCurrency = Currency
        FROM dbo.CashTransactions WITH (UPDLOCK)
        WHERE CashTransactionId = @CashTransactionId;

        IF @IsCancelled = 0
        BEGIN
            ROLLBACK TRANSACTION;
            RETURN 13;
        END

        UPDATE dbo.CashTransactions SET IsCancelled = 0
        WHERE CashTransactionId = @CashTransactionId;

        -- اعادة تفعيل الطرف الاخر من التحويل ان وجد
        IF @GroupId IS NOT NULL
        BEGIN
            SELECT @GoldCarat = Carat FROM dbo.GoldTransactions WHERE TransferGroupId = @GroupId;
            UPDATE dbo.GoldTransactions SET IsCancelled = 0 WHERE TransferGroupId = @GroupId;
            UPDATE dbo.CashTransactions SET IsCancelled = 0 WHERE TransferGroupId = @GroupId;
        END

        -- رصيد العملة المتأثرة يجب ان لا يصبح سالبا
        IF EXISTS (SELECT 1
                   FROM dbo.CashTransactions
                   WHERE PersonId = @PersonId AND IsCancelled = 0 AND Currency = @CashCurrency
                   HAVING SUM(CASE WHEN OperationType = N'Deposit' THEN Amount ELSE -Amount END) < 0)
        BEGIN
            ROLLBACK TRANSACTION;
            RETURN 5;
        END

        -- وزن العيار المتأثر يجب ان لا يصبح سالبا
        IF @GoldCarat IS NOT NULL
           AND EXISTS (SELECT 1
                       FROM dbo.GoldTransactions
                       WHERE PersonId = @PersonId AND IsCancelled = 0 AND Carat = @GoldCarat
                       HAVING SUM(CASE WHEN OperationType = N'Buy' THEN Weight ELSE -Weight END) < 0)
        BEGIN
            ROLLBACK TRANSACTION;
            RETURN 6;
        END

        COMMIT TRANSACTION;
        RETURN 0;
    END TRY
    BEGIN CATCH
        IF XACT_STATE() <> 0 ROLLBACK TRANSACTION;
        THROW;
    END CATCH
END
GO

-- ============================================================
-- قسم الذهب
-- ============================================================

-- جلب معاملات الذهب لشخص مع الفلاتر
-- StateFilter  0 الكل  1 فعال  2 ملغي
-- OpFilter     0 الكل  1 شراء  2 بيع
CREATE OR ALTER PROCEDURE dbo.usp_Gold_GetByPerson
    @PersonId    INT,
    @StateFilter TINYINT = 0,
    @OpFilter    TINYINT = 0,
    @Carat       INT = NULL
AS
BEGIN
    SET NOCOUNT ON;

    SELECT GoldTransactionId, PersonId, Weight, Carat, CostAmount, CostCurrency,
           OperationType, IsCancelled, TransactionDate, Notes, TransferGroupId
    FROM dbo.GoldTransactions
    WHERE PersonId = @PersonId
      AND (@StateFilter = 0
           OR (@StateFilter = 1 AND IsCancelled = 0)
           OR (@StateFilter = 2 AND IsCancelled = 1))
      AND (@OpFilter = 0
           OR (@OpFilter = 1 AND OperationType = N'Buy')
           OR (@OpFilter = 2 AND OperationType = N'Sell'))
      AND (@Carat IS NULL OR Carat = @Carat)
    ORDER BY TransactionDate DESC, GoldTransactionId DESC;
END
GO

-- ملخص الذهب لكل عيار حسب المعاملات الفعالة فقط
CREATE OR ALTER PROCEDURE dbo.usp_Gold_GetSummary
    @PersonId INT
AS
BEGIN
    SET NOCOUNT ON;

    SELECT Carat,
           SUM(CASE WHEN OperationType = N'Buy'  AND IsCancelled = 0 THEN Weight ELSE 0 END) AS TotalBought,
           SUM(CASE WHEN OperationType = N'Sell' AND IsCancelled = 0 THEN Weight ELSE 0 END) AS TotalSold
    FROM dbo.GoldTransactions
    WHERE PersonId = @PersonId
    GROUP BY Carat
    ORDER BY Carat;
END
GO

-- اضافة معاملة ذهب شراء او بيع
-- البيع يتم التحقق من وزن العيار داخل الترانزاكشن
CREATE OR ALTER PROCEDURE dbo.usp_Gold_Insert
    @PersonId      INT,
    @Weight        DECIMAL(18,3),
    @Carat         INT,
    @CostAmount    DECIMAL(18,2),
    @CostCurrency  NVARCHAR(10),
    @OperationType NVARCHAR(20),
    @Notes         NVARCHAR(500) = NULL,
    @NewId         INT = NULL OUTPUT
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    IF @Weight IS NULL OR @Weight <= 0 RETURN 2;
    IF @Carat IS NULL OR @Carat NOT IN (18, 21, 22, 24) RETURN 3;
    IF @CostAmount IS NULL OR @CostAmount <= 0 RETURN 1;
    IF @CostCurrency IS NULL OR @CostCurrency NOT IN (N'TL', N'USD') RETURN 4;
    IF @OperationType IS NULL OR @OperationType NOT IN (N'Buy', N'Sell') RETURN 11;

    SET @Notes = NULLIF(LTRIM(RTRIM(ISNULL(@Notes, N''))), N'');

    DECLARE @IsDeleted BIT, @Available DECIMAL(18,3);

    BEGIN TRY
        BEGIN TRANSACTION;

        SELECT @IsDeleted = IsDeleted
        FROM dbo.Persons WITH (UPDLOCK, HOLDLOCK)
        WHERE PersonId = @PersonId;

        IF @IsDeleted IS NULL OR @IsDeleted = 1
        BEGIN
            ROLLBACK TRANSACTION;
            RETURN 7;
        END

        -- عند البيع يجب ان لا يتجاوز الوزن المتاح للعيار
        IF @OperationType = N'Sell'
        BEGIN
            SELECT @Available = ISNULL(SUM(CASE WHEN OperationType = N'Buy' THEN Weight ELSE -Weight END), 0)
            FROM dbo.GoldTransactions
            WHERE PersonId = @PersonId AND Carat = @Carat AND IsCancelled = 0;

            IF @Available < @Weight
            BEGIN
                ROLLBACK TRANSACTION;
                RETURN 6;
            END
        END

        INSERT INTO dbo.GoldTransactions(PersonId, Weight, Carat, CostAmount, CostCurrency, OperationType, Notes)
        VALUES(@PersonId, @Weight, @Carat, @CostAmount, @CostCurrency, @OperationType, @Notes);
        SET @NewId = CAST(SCOPE_IDENTITY() AS INT);

        COMMIT TRANSACTION;
        RETURN 0;
    END TRY
    BEGIN CATCH
        IF XACT_STATE() <> 0 ROLLBACK TRANSACTION;
        THROW;
    END CATCH
END
GO

-- تعديل معاملة ذهب يدوية
-- بعد التعديل يتم التأكد ان وزن العيار القديم والجديد لم يصبح سالبا
CREATE OR ALTER PROCEDURE dbo.usp_Gold_Update
    @GoldTransactionId INT,
    @Weight            DECIMAL(18,3),
    @Carat             INT,
    @CostAmount        DECIMAL(18,2),
    @CostCurrency      NVARCHAR(10),
    @OperationType     NVARCHAR(20),
    @Notes             NVARCHAR(500) = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    IF @Weight IS NULL OR @Weight <= 0 RETURN 2;
    IF @Carat IS NULL OR @Carat NOT IN (18, 21, 22, 24) RETURN 3;
    IF @CostAmount IS NULL OR @CostAmount <= 0 RETURN 1;
    IF @CostCurrency IS NULL OR @CostCurrency NOT IN (N'TL', N'USD') RETURN 4;
    IF @OperationType IS NULL OR @OperationType NOT IN (N'Buy', N'Sell') RETURN 11;

    SET @Notes = NULLIF(LTRIM(RTRIM(ISNULL(@Notes, N''))), N'');

    DECLARE @PersonId INT, @IsDeleted BIT, @OldCarat INT,
            @IsCancelled BIT, @GroupId UNIQUEIDENTIFIER;

    SELECT @PersonId = PersonId
    FROM dbo.GoldTransactions
    WHERE GoldTransactionId = @GoldTransactionId;

    IF @PersonId IS NULL RETURN 8;

    BEGIN TRY
        BEGIN TRANSACTION;

        SELECT @IsDeleted = IsDeleted
        FROM dbo.Persons WITH (UPDLOCK, HOLDLOCK)
        WHERE PersonId = @PersonId;

        IF @IsDeleted = 1
        BEGIN
            ROLLBACK TRANSACTION;
            RETURN 7;
        END

        SELECT @OldCarat = Carat, @IsCancelled = IsCancelled, @GroupId = TransferGroupId
        FROM dbo.GoldTransactions WITH (UPDLOCK)
        WHERE GoldTransactionId = @GoldTransactionId;

        IF @IsCancelled = 1
        BEGIN
            ROLLBACK TRANSACTION;
            RETURN 9;
        END

        IF @GroupId IS NOT NULL
        BEGIN
            ROLLBACK TRANSACTION;
            RETURN 10;
        END

        UPDATE dbo.GoldTransactions
        SET Weight = @Weight, Carat = @Carat, CostAmount = @CostAmount,
            CostCurrency = @CostCurrency, OperationType = @OperationType, Notes = @Notes
        WHERE GoldTransactionId = @GoldTransactionId;

        -- التأكد ان التعديل لم يجعل وزن اي عيار متأثر سالبا
        IF EXISTS (SELECT 1
                   FROM dbo.GoldTransactions
                   WHERE PersonId = @PersonId AND IsCancelled = 0
                     AND Carat IN (@OldCarat, @Carat)
                   GROUP BY Carat
                   HAVING SUM(CASE WHEN OperationType = N'Buy' THEN Weight ELSE -Weight END) < 0)
        BEGIN
            ROLLBACK TRANSACTION;
            RETURN 6;
        END

        COMMIT TRANSACTION;
        RETURN 0;
    END TRY
    BEGIN CATCH
        IF XACT_STATE() <> 0 ROLLBACK TRANSACTION;
        THROW;
    END CATCH
END
GO

-- الغاء معاملة ذهب
-- اذا كانت المعاملة طرفا في تحويل يتم الغاء الطرفين معا
CREATE OR ALTER PROCEDURE dbo.usp_Gold_Cancel
    @GoldTransactionId INT
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @PersonId INT, @IsDeleted BIT, @IsCancelled BIT,
            @GroupId UNIQUEIDENTIFIER, @GoldCarat INT, @CashCurrency NVARCHAR(10);

    SELECT @PersonId = PersonId
    FROM dbo.GoldTransactions
    WHERE GoldTransactionId = @GoldTransactionId;

    IF @PersonId IS NULL RETURN 8;

    BEGIN TRY
        BEGIN TRANSACTION;

        SELECT @IsDeleted = IsDeleted
        FROM dbo.Persons WITH (UPDLOCK, HOLDLOCK)
        WHERE PersonId = @PersonId;

        IF @IsDeleted = 1
        BEGIN
            ROLLBACK TRANSACTION;
            RETURN 7;
        END

        SELECT @IsCancelled = IsCancelled, @GroupId = TransferGroupId, @GoldCarat = Carat
        FROM dbo.GoldTransactions WITH (UPDLOCK)
        WHERE GoldTransactionId = @GoldTransactionId;

        IF @IsCancelled = 1
        BEGIN
            ROLLBACK TRANSACTION;
            RETURN 9;
        END

        UPDATE dbo.GoldTransactions SET IsCancelled = 1
        WHERE GoldTransactionId = @GoldTransactionId;

        -- الغاء الطرف الاخر من التحويل ان وجد
        IF @GroupId IS NOT NULL
        BEGIN
            SELECT @CashCurrency = Currency FROM dbo.CashTransactions WHERE TransferGroupId = @GroupId;
            UPDATE dbo.CashTransactions SET IsCancelled = 1 WHERE TransferGroupId = @GroupId;
            UPDATE dbo.GoldTransactions SET IsCancelled = 1 WHERE TransferGroupId = @GroupId;
        END

        -- وزن العيار المتأثر يجب ان لا يصبح سالبا
        IF EXISTS (SELECT 1
                   FROM dbo.GoldTransactions
                   WHERE PersonId = @PersonId AND IsCancelled = 0 AND Carat = @GoldCarat
                   HAVING SUM(CASE WHEN OperationType = N'Buy' THEN Weight ELSE -Weight END) < 0)
        BEGIN
            ROLLBACK TRANSACTION;
            RETURN 6;
        END

        -- رصيد العملة المتأثرة يجب ان لا يصبح سالبا
        IF @CashCurrency IS NOT NULL
           AND EXISTS (SELECT 1
                       FROM dbo.CashTransactions
                       WHERE PersonId = @PersonId AND IsCancelled = 0 AND Currency = @CashCurrency
                       HAVING SUM(CASE WHEN OperationType = N'Deposit' THEN Amount ELSE -Amount END) < 0)
        BEGIN
            ROLLBACK TRANSACTION;
            RETURN 5;
        END

        COMMIT TRANSACTION;
        RETURN 0;
    END TRY
    BEGIN CATCH
        IF XACT_STATE() <> 0 ROLLBACK TRANSACTION;
        THROW;
    END CATCH
END
GO

-- اعادة تفعيل معاملة ذهب ملغاة
-- اذا كانت المعاملة طرفا في تحويل يعاد تفعيل الطرفين معا
-- ثم يتم التأكد من ان الارصدة لم تصبح سالبة وان كانت ستصبح سالبة تلغى العملية كلها
CREATE OR ALTER PROCEDURE dbo.usp_Gold_Restore
    @GoldTransactionId INT
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @PersonId INT, @IsDeleted BIT, @IsCancelled BIT,
            @GroupId UNIQUEIDENTIFIER, @GoldCarat INT, @CashCurrency NVARCHAR(10);

    SELECT @PersonId = PersonId
    FROM dbo.GoldTransactions
    WHERE GoldTransactionId = @GoldTransactionId;

    IF @PersonId IS NULL RETURN 8;

    BEGIN TRY
        BEGIN TRANSACTION;

        SELECT @IsDeleted = IsDeleted
        FROM dbo.Persons WITH (UPDLOCK, HOLDLOCK)
        WHERE PersonId = @PersonId;

        -- حساب ملغي يجب اعادة تفعيله اولا
        IF @IsDeleted = 1
        BEGIN
            ROLLBACK TRANSACTION;
            RETURN 7;
        END

        SELECT @IsCancelled = IsCancelled, @GroupId = TransferGroupId, @GoldCarat = Carat
        FROM dbo.GoldTransactions WITH (UPDLOCK)
        WHERE GoldTransactionId = @GoldTransactionId;

        IF @IsCancelled = 0
        BEGIN
            ROLLBACK TRANSACTION;
            RETURN 13;
        END

        UPDATE dbo.GoldTransactions SET IsCancelled = 0
        WHERE GoldTransactionId = @GoldTransactionId;

        -- اعادة تفعيل الطرف الاخر من التحويل ان وجد
        IF @GroupId IS NOT NULL
        BEGIN
            SELECT @CashCurrency = Currency FROM dbo.CashTransactions WHERE TransferGroupId = @GroupId;
            UPDATE dbo.CashTransactions SET IsCancelled = 0 WHERE TransferGroupId = @GroupId;
            UPDATE dbo.GoldTransactions SET IsCancelled = 0 WHERE TransferGroupId = @GroupId;
        END

        -- وزن العيار المتأثر يجب ان لا يصبح سالبا
        IF EXISTS (SELECT 1
                   FROM dbo.GoldTransactions
                   WHERE PersonId = @PersonId AND IsCancelled = 0 AND Carat = @GoldCarat
                   HAVING SUM(CASE WHEN OperationType = N'Buy' THEN Weight ELSE -Weight END) < 0)
        BEGIN
            ROLLBACK TRANSACTION;
            RETURN 6;
        END

        -- رصيد العملة المتأثرة يجب ان لا يصبح سالبا
        IF @CashCurrency IS NOT NULL
           AND EXISTS (SELECT 1
                       FROM dbo.CashTransactions
                       WHERE PersonId = @PersonId AND IsCancelled = 0 AND Currency = @CashCurrency
                       HAVING SUM(CASE WHEN OperationType = N'Deposit' THEN Amount ELSE -Amount END) < 0)
        BEGIN
            ROLLBACK TRANSACTION;
            RETURN 5;
        END

        COMMIT TRANSACTION;
        RETURN 0;
    END TRY
    BEGIN CATCH
        IF XACT_STATE() <> 0 ROLLBACK TRANSACTION;
        THROW;
    END CATCH
END
GO

-- ============================================================
-- اجراء التحويل من النقدية الى الذهب
-- يسجل سحبا في النقدية وشراء في الذهب بنفس معرف التحويل
-- ============================================================
CREATE OR ALTER PROCEDURE dbo.usp_Cash_TransferToGold
    @PersonId   INT,
    @Amount     DECIMAL(18,2),
    @Currency   NVARCHAR(10),
    @Weight     DECIMAL(18,3),
    @Carat      INT,
    @Notes      NVARCHAR(500) = NULL,
    @NewCashId  INT = NULL OUTPUT,
    @NewGoldId  INT = NULL OUTPUT
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    -- التحقق من صحة المدخلات
    IF @Amount IS NULL OR @Amount <= 0 RETURN 1;
    IF @Weight IS NULL OR @Weight <= 0 RETURN 2;
    IF @Carat IS NULL OR @Carat NOT IN (18, 21, 22, 24) RETURN 3;
    IF @Currency IS NULL OR @Currency NOT IN (N'TL', N'USD') RETURN 4;

    -- بناء بداية الملاحظة فقط اذا كانت الملاحظة غير فارغة
    DECLARE @Prefix NVARCHAR(520) =
        CASE WHEN LEN(LTRIM(RTRIM(ISNULL(@Notes, N'')))) > 0
             THEN LEFT(LTRIM(RTRIM(@Notes)), 400) + N' - '
             ELSE N'' END;

    DECLARE @IsDeleted BIT, @Available DECIMAL(18,2), @GroupId UNIQUEIDENTIFIER = NEWID();

    BEGIN TRY
        BEGIN TRANSACTION;

        SELECT @IsDeleted = IsDeleted
        FROM dbo.Persons WITH (UPDLOCK, HOLDLOCK)
        WHERE PersonId = @PersonId;

        IF @IsDeleted IS NULL OR @IsDeleted = 1
        BEGIN
            ROLLBACK TRANSACTION;
            RETURN 7;
        END

        -- حساب الرصيد المتاح للعملة
        SELECT @Available = ISNULL(SUM(CASE WHEN OperationType = N'Deposit' THEN Amount ELSE -Amount END), 0)
        FROM dbo.CashTransactions
        WHERE PersonId = @PersonId AND Currency = @Currency AND IsCancelled = 0;

        IF @Available < @Amount
        BEGIN
            ROLLBACK TRANSACTION;
            RETURN 5;
        END

        INSERT INTO dbo.CashTransactions(PersonId, Amount, Currency, OperationType, Notes, TransferGroupId)
        VALUES(@PersonId, @Amount, @Currency, N'Withdraw',
               @Prefix + N'تم شراء ذهب عيار ' + CAST(@Carat AS NVARCHAR(10))
               + N' وزن ' + CAST(@Weight AS NVARCHAR(20)) + N' به وايداعه في حساب الذهب',
               @GroupId);
        SET @NewCashId = CAST(SCOPE_IDENTITY() AS INT);

        INSERT INTO dbo.GoldTransactions(PersonId, Weight, Carat, CostAmount, CostCurrency, OperationType, Notes, TransferGroupId)
        VALUES(@PersonId, @Weight, @Carat, @Amount, @Currency, N'Buy',
               @Prefix + N'تم سحب المبلغ من الحساب المالي والشراء به',
               @GroupId);
        SET @NewGoldId = CAST(SCOPE_IDENTITY() AS INT);

        COMMIT TRANSACTION;
        RETURN 0;
    END TRY
    BEGIN CATCH
        IF XACT_STATE() <> 0 ROLLBACK TRANSACTION;
        THROW;
    END CATCH
END
GO

-- ============================================================
-- اجراء التحويل من الذهب الى النقدية
-- يسجل بيعا في الذهب وايداعا في النقدية بنفس معرف التحويل
-- ============================================================
CREATE OR ALTER PROCEDURE dbo.usp_Gold_TransferToCash
    @PersonId   INT,
    @Weight     DECIMAL(18,3),
    @Carat      INT,
    @Amount     DECIMAL(18,2),
    @Currency   NVARCHAR(10),
    @Notes      NVARCHAR(500) = NULL,
    @NewGoldId  INT = NULL OUTPUT,
    @NewCashId  INT = NULL OUTPUT
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    IF @Amount IS NULL OR @Amount <= 0 RETURN 1;
    IF @Weight IS NULL OR @Weight <= 0 RETURN 2;
    IF @Carat IS NULL OR @Carat NOT IN (18, 21, 22, 24) RETURN 3;
    IF @Currency IS NULL OR @Currency NOT IN (N'TL', N'USD') RETURN 4;

    DECLARE @Prefix NVARCHAR(520) =
        CASE WHEN LEN(LTRIM(RTRIM(ISNULL(@Notes, N'')))) > 0
             THEN LEFT(LTRIM(RTRIM(@Notes)), 400) + N' - '
             ELSE N'' END;

    DECLARE @IsDeleted BIT, @AvailableWeight DECIMAL(18,3), @GroupId UNIQUEIDENTIFIER = NEWID();

    BEGIN TRY
        BEGIN TRANSACTION;

        SELECT @IsDeleted = IsDeleted
        FROM dbo.Persons WITH (UPDLOCK, HOLDLOCK)
        WHERE PersonId = @PersonId;

        IF @IsDeleted IS NULL OR @IsDeleted = 1
        BEGIN
            ROLLBACK TRANSACTION;
            RETURN 7;
        END

        -- حساب الوزن المتاح للعيار
        SELECT @AvailableWeight = ISNULL(SUM(CASE WHEN OperationType = N'Buy' THEN Weight ELSE -Weight END), 0)
        FROM dbo.GoldTransactions
        WHERE PersonId = @PersonId AND Carat = @Carat AND IsCancelled = 0;

        IF @AvailableWeight < @Weight
        BEGIN
            ROLLBACK TRANSACTION;
            RETURN 6;
        END

        INSERT INTO dbo.GoldTransactions(PersonId, Weight, Carat, CostAmount, CostCurrency, OperationType, Notes, TransferGroupId)
        VALUES(@PersonId, @Weight, @Carat, @Amount, @Currency, N'Sell',
               @Prefix + N'تم تحويله الى الحساب المالي',
               @GroupId);
        SET @NewGoldId = CAST(SCOPE_IDENTITY() AS INT);

        INSERT INTO dbo.CashTransactions(PersonId, Amount, Currency, OperationType, Notes, TransferGroupId)
        VALUES(@PersonId, @Amount, @Currency, N'Deposit',
               @Prefix + N'تم بيع الذهب عيار ' + CAST(@Carat AS NVARCHAR(10))
               + N' وزن ' + CAST(@Weight AS NVARCHAR(20)) + N' من حساب الذهب وايداعه في الحساب المالي',
               @GroupId);
        SET @NewCashId = CAST(SCOPE_IDENTITY() AS INT);

        COMMIT TRANSACTION;
        RETURN 0;
    END TRY
    BEGIN CATCH
        IF XACT_STATE() <> 0 ROLLBACK TRANSACTION;
        THROW;
    END CATCH
END
GO

-- ============================================================
-- قسم لوحة المعلومات
-- جلب الاجماليات بالتجميع في استعلام واحد بدل استعلامين لكل شخص
-- IncludeCancelledAccounts  0 يستثني الحسابات الملغية  1 يشملها
-- ============================================================
CREATE OR ALTER PROCEDURE dbo.usp_Dashboard_GetCashTotals
    @IncludeCancelledAccounts BIT = 0
AS
BEGIN
    SET NOCOUNT ON;

    SELECT t.Currency,
           SUM(CASE WHEN t.OperationType = N'Deposit'  THEN t.Amount ELSE 0 END) AS TotalDeposit,
           SUM(CASE WHEN t.OperationType = N'Withdraw' THEN t.Amount ELSE 0 END) AS TotalWithdraw
    FROM dbo.CashTransactions AS t
    INNER JOIN dbo.Persons AS p ON p.PersonId = t.PersonId
    WHERE t.IsCancelled = 0
      AND (@IncludeCancelledAccounts = 1 OR p.IsDeleted = 0)
    GROUP BY t.Currency
    ORDER BY t.Currency;
END
GO

CREATE OR ALTER PROCEDURE dbo.usp_Dashboard_GetGoldTotals
    @IncludeCancelledAccounts BIT = 0
AS
BEGIN
    SET NOCOUNT ON;

    SELECT t.Carat,
           SUM(CASE WHEN t.OperationType = N'Buy'  THEN t.Weight ELSE 0 END) AS TotalBought,
           SUM(CASE WHEN t.OperationType = N'Sell' THEN t.Weight ELSE 0 END) AS TotalSold
    FROM dbo.GoldTransactions AS t
    INNER JOIN dbo.Persons AS p ON p.PersonId = t.PersonId
    WHERE t.IsCancelled = 0
      AND (@IncludeCancelledAccounts = 1 OR p.IsDeleted = 0)
    GROUP BY t.Carat
    ORDER BY t.Carat;
END
GO
