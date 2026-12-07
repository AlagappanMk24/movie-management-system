-- ==========================================
-- STORED PROCEDURES (Updated for Id & IsDeleted)
-- ==========================================

-- Retrieves all active users
CREATE OR ALTER PROCEDURE SP_GetUsers
AS
BEGIN
    SET NOCOUNT ON;

    SELECT 
        Id,
        UserName,
        Email,
        PhoneNumber,
        Role,
        Created,
        Modified,
        IsDeleted
    FROM dbo.Users
    WHERE IsDeleted = 0;
END;
GO

-- Retrieves a single active user by ID
CREATE OR ALTER PROCEDURE SP_GetUserById
    @Id UNIQUEIDENTIFIER
AS
BEGIN
    SET NOCOUNT ON;

    SELECT 
        Id,
        UserName,
        Email,
        Password,
        PhoneNumber,
        Role,
        Created,
        Modified,
        IsDeleted
    FROM dbo.Users
    WHERE Id = @Id AND IsDeleted = 0 
END;
GO

DROP PROCEDURE IF EXISTS dbo.SP_CreateUser;
GO

-- Creates a new user
CREATE OR ALTER PROCEDURE dbo.SP_CreateUser
    @Id UNIQUEIDENTIFIER,
    @UserName NVARCHAR(150),
    @Email NVARCHAR(256),
    @Password NVARCHAR(MAX),
    @PhoneNumber NVARCHAR(50),
    @Role NVARCHAR(50) = 'User',
    @IsDeleted BIT
AS
BEGIN
    SET NOCOUNT ON;

    INSERT INTO dbo.Users (Id, UserName, Email, Password, PhoneNumber, Role, Created, Modified, IsDeleted)
    VALUES (@Id, @UserName, @Email, @Password, @PhoneNumber,  @Role, GETUTCDATE(), GETUTCDATE(), @IsDeleted);
END;
GO

-- Updates an existing active user
CREATE OR ALTER PROCEDURE SP_UpdateUser
    @Id UNIQUEIDENTIFIER,
    @UserName NVARCHAR(150),
    @Email NVARCHAR(256),
    @PhoneNumber NVARCHAR(50),
    @Role NVARCHAR(50),
    @Password NVARCHAR(MAX) = NULL 
AS
BEGIN
    SET NOCOUNT ON;

    UPDATE dbo.Users
    SET 
        UserName = @UserName,
        Email = @Email,
        PhoneNumber = @PhoneNumber,
        Role = @Role,
        Password = ISNULL(@Password, Password),
        Modified = GETUTCDATE()
      WHERE Id = @Id
      AND IsDeleted = 0;

    SELECT @@ROWCOUNT;
END;
GO

-- Soft-deletes a user by ID and revokes active refresh tokens
CREATE OR ALTER PROCEDURE SP_DeleteUser
    @Id UNIQUEIDENTIFIER,
    @Modified DATETIME2 = NULL
AS
BEGIN
    SET NOCOUNT ON;

    DECLARE @DeletedAt DATETIME2 = ISNULL(@Modified, SYSUTCDATETIME());

    UPDATE dbo.Users
    SET IsDeleted = 1, Modified = @DeletedAt
    WHERE Id = @Id AND IsDeleted = 0;

    DECLARE @RowsAffected INT = @@ROWCOUNT;

    IF @RowsAffected > 0
    BEGIN
        UPDATE dbo.RefreshTokens
        SET RevokedAt = @DeletedAt, Modified = @DeletedAt
        WHERE UserId = @Id AND RevokedAt IS NULL AND IsDeleted = 0;
    END;

    SELECT @RowsAffected;
END;
GO

-- Retrieves an active user by email address
CREATE OR ALTER PROCEDURE SP_GetUserByEmail
    @Email NVARCHAR(256)
AS
BEGIN
    SET NOCOUNT ON;

    SELECT 
        Id,
        UserName,
        Email,
        Password,
        PhoneNumber,
        Role,
        Created,
        Modified,
        IsDeleted
    FROM dbo.Users
   WHERE Email = @Email AND IsDeleted = 0;
END;
GO

-- ==========================================
-- REFRESH TOKENS
-- ==========================================

CREATE TABLE dbo.RefreshTokens
(
    Id UNIQUEIDENTIFIER PRIMARY KEY DEFAULT NEWID(),
    UserId UNIQUEIDENTIFIER NOT NULL,
    Token NVARCHAR(500) NOT NULL UNIQUE,
    ExpiresAt DATETIME2 NOT NULL,
    RevokedAt DATETIME2 NULL,
    ReplacedByToken NVARCHAR(500) NULL,
    CreatedByIp NVARCHAR(50) NULL,
    Created DATETIME2 NOT NULL DEFAULT SYSUTCDATETIME(),
    Modified DATETIME2 NOT NULL DEFAULT SYSUTCDATETIME(),
    IsDeleted BIT NOT NULL DEFAULT 0,
    CONSTRAINT FK_RefreshTokens_Users FOREIGN KEY (UserId) REFERENCES dbo.Users(Id) ON DELETE CASCADE
);
GO

CREATE OR ALTER PROCEDURE SP_GetRefreshTokenByToken
    @Token NVARCHAR(500)
AS
BEGIN
    SET NOCOUNT ON;
    SELECT Id, UserId, Token, ExpiresAt, RevokedAt, ReplacedByToken, CreatedByIp,
           Created, Modified, IsDeleted
    FROM dbo.RefreshTokens
    WHERE Token = @Token AND IsDeleted = 0;
END;
GO

CREATE OR ALTER PROCEDURE SP_CreateRefreshToken
    @Id UNIQUEIDENTIFIER = NULL,
    @UserId UNIQUEIDENTIFIER,
    @Token NVARCHAR(500),
    @ExpiresAt DATETIME2,
    @CreatedByIp NVARCHAR(50),
    @Created DATETIME2,
    @Modified DATETIME2
AS
BEGIN
    SET NOCOUNT ON;

    SET @Id = COALESCE(
        NULLIF(@Id, '00000000-0000-0000-0000-000000000000'),
        NEWID()
    );

    INSERT INTO dbo.RefreshTokens (Id, UserId, Token, ExpiresAt, CreatedByIp, Created, Modified, IsDeleted)
    VALUES (@Id, @UserId, @Token, @ExpiresAt, @CreatedByIp, @Created, @Modified, 0);

    SELECT @Id AS Id;
END;
GO

CREATE OR ALTER PROCEDURE SP_UpdateRefreshToken
    @Id UNIQUEIDENTIFIER,
    @RevokedAt DATETIME2,
    @ReplacedByToken NVARCHAR(500),
    @Modified DATETIME2
AS
BEGIN
    UPDATE dbo.RefreshTokens
    SET RevokedAt = @RevokedAt,
        ReplacedByToken = @ReplacedByToken,
        Modified = @Modified
    WHERE Id = @Id
    AND IsDeleted = 0;
END;
GO

DROP PROCEDURE IF EXISTS dbo.SP_RevokeAllRefreshTokensForUser;
GO

CREATE OR ALTER PROCEDURE SP_RevokeAllRefreshTokensForUser
    @UserId UNIQUEIDENTIFIER
AS
BEGIN
  UPDATE dbo.RefreshTokens
    SET RevokedAt = SYSUTCDATETIME(),
        Modified = SYSUTCDATETIME()
    WHERE UserId = @UserId AND RevokedAt IS NULL AND IsDeleted = 0;
END;
GO