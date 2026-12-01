-- ============================================================
-- الملف اعادة بناء قاعدة البيانات من الصفر
-- تحذير هذا الملف يحذف قاعدة البيانات بكل بياناتها
-- بعد تشغيله شغل الملفين التاليين بالترتيب
-- 01_Schema.sql
-- 02_Procedures.sql
-- ============================================================
USE master;
GO
IF DB_ID(N'GoldCashDB') IS NOT NULL
BEGIN
    ALTER DATABASE GoldCashDB SET SINGLE_USER WITH ROLLBACK IMMEDIATE;
    DROP DATABASE GoldCashDB;
END
GO
