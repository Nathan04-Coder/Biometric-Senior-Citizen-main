-- Add fingerprint columns to Seniors table
USE [Database2]
GO

-- Check if columns exist first, then add them if missing
IF NOT EXISTS (SELECT * FROM sys.columns WHERE object_id = OBJECT_ID(N'[dbo].[Seniors]') AND name = 'FingerprintTemplate')
BEGIN
    ALTER TABLE [dbo].[Seniors]
    ADD [FingerprintTemplate] VARBINARY(MAX) NULL
    PRINT 'Added FingerprintTemplate column'
END
ELSE
BEGIN
    PRINT 'FingerprintTemplate column already exists'
END

IF NOT EXISTS (SELECT * FROM sys.columns WHERE object_id = OBJECT_ID(N'[dbo].[Seniors]') AND name = 'FingerprintId')
BEGIN
    ALTER TABLE [dbo].[Seniors]
    ADD [FingerprintId] INT NULL
    PRINT 'Added FingerprintId column'
END
ELSE
BEGIN
    PRINT 'FingerprintId column already exists'
END

IF NOT EXISTS (SELECT * FROM sys.columns WHERE object_id = OBJECT_ID(N'[dbo].[Seniors]') AND name = 'FingerPosition')
BEGIN
    ALTER TABLE [dbo].[Seniors]
    ADD [FingerPosition] INT NULL
    PRINT 'Added FingerPosition column'
END
ELSE
BEGIN
    PRINT 'FingerPosition column already exists'
END

IF NOT EXISTS (SELECT * FROM sys.columns WHERE object_id = OBJECT_ID(N'[dbo].[Seniors]') AND name = 'IsFingerEnrolled')
BEGIN
    ALTER TABLE [dbo].[Seniors]
    ADD [IsFingerEnrolled] BIT NOT NULL DEFAULT 0
    PRINT 'Added IsFingerEnrolled column'
END
ELSE
BEGIN
    PRINT 'IsFingerEnrolled column already exists'
END

PRINT 'Database schema update complete!'
GO

-- Verify the columns were added
SELECT 
    COLUMN_NAME, 
    DATA_TYPE, 
    IS_NULLABLE,
    CHARACTER_MAXIMUM_LENGTH
FROM INFORMATION_SCHEMA.COLUMNS
WHERE TABLE_NAME = 'Seniors'
    AND COLUMN_NAME IN ('FingerprintTemplate', 'FingerprintId', 'FingerPosition', 'IsFingerEnrolled')
ORDER BY ORDINAL_POSITION
GO
