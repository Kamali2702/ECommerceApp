USE ECommerceDB;
GO

SELECT TABLE_NAME
FROM INFORMATION_SCHEMA.TABLES
WHERE TABLE_TYPE = 'BASE TABLE'
ORDER BY TABLE_NAME;

SELECT
    UserId,
    CustomerId,
    Email,
    Role,
    IsActive,
    CreatedAt
FROM dbo.Users;

SELECT
    MigrationId,
    ProductVersion
FROM dbo.__EFMigrationsHistory
ORDER BY MigrationId;