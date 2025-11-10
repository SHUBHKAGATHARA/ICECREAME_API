-- Add Status column to Orders table if it doesn't exist
IF NOT EXISTS (SELECT * FROM sys.columns WHERE object_id = OBJECT_ID(N'[dbo].[Orders]') AND name = 'Status')
BEGIN
    ALTER TABLE [dbo].[Orders] ADD [Status] NVARCHAR(50) NULL;
    PRINT 'Status column added to Orders table';
END
ELSE
BEGIN
    PRINT 'Status column already exists in Orders table';
END