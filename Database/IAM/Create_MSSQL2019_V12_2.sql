IF DB_ID('IAMGateway') IS NULL CREATE DATABASE IAMGateway;
GO

USE IAMGateway;
GO

IF OBJECT_ID('LoginRecord') IS NULL
CREATE TABLE LoginRecord(
    Id INT IDENTITY PRIMARY KEY,
    Account NVARCHAR(100),
    UserName NVARCHAR(100),
    Dept NVARCHAR(100),
    AdPassed BIT,
    CardPassed BIT,
    Success BIT,
    RawResponse NVARCHAR(MAX),
    CreateTime DATETIME DEFAULT GETDATE()
);
GO

IF OBJECT_ID('MenuRole') IS NULL
CREATE TABLE MenuRole(
    Id INT IDENTITY PRIMARY KEY,
    RoleCode NVARCHAR(50),
    RoleName NVARCHAR(100),
    MenuText NVARCHAR(100),
    MenuUrl NVARCHAR(500),
    ApiUrl NVARCHAR(500),
    Enabled BIT DEFAULT 1,
    UpdateTime DATETIME DEFAULT GETDATE()
);
GO

IF OBJECT_ID('UserRoleAssign') IS NULL
CREATE TABLE UserRoleAssign(
    Id INT IDENTITY PRIMARY KEY,
    UserGuid NVARCHAR(80),
    UserName NVARCHAR(100),
    RoleCode NVARCHAR(50),
    Enabled BIT DEFAULT 1,
    UpdateTime DATETIME DEFAULT GETDATE()
);
GO
