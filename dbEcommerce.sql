USE ECommerceDB;
GO

SELECT
    UserId,
    Email,
    NormalizedEmail,
    Role,
    IsActive,
    CustomerId,
    CreatedAt
FROM dbo.Users
ORDER BY UserId;
