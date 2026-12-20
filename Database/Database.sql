SET ANSI_NULLS ON;
SET QUOTED_IDENTIFIER ON;
GO
IF DB_ID(N'QRTableOrderingDB') IS NULL CREATE DATABASE QRTableOrderingDB;
GO
USE QRTableOrderingDB;
GO

IF OBJECT_ID(N'dbo.Roles', N'U') IS NULL CREATE TABLE dbo.Roles (
    RoleID int IDENTITY PRIMARY KEY, RoleName nvarchar(80) NOT NULL UNIQUE,
    IsSystem bit NOT NULL CONSTRAINT DF_Roles_IsSystem DEFAULT(0), IsActive bit NOT NULL CONSTRAINT DF_Roles_IsActive DEFAULT(1));
IF OBJECT_ID(N'dbo.Permissions', N'U') IS NULL CREATE TABLE dbo.Permissions (
    PermissionID int IDENTITY PRIMARY KEY, PermissionCode nvarchar(100) NOT NULL UNIQUE, Description nvarchar(250) NULL);
IF OBJECT_ID(N'dbo.RolePermissions', N'U') IS NULL CREATE TABLE dbo.RolePermissions (
    RoleID int NOT NULL REFERENCES dbo.Roles(RoleID), PermissionID int NOT NULL REFERENCES dbo.Permissions(PermissionID),
    CONSTRAINT PK_RolePermissions PRIMARY KEY(RoleID, PermissionID));
IF OBJECT_ID(N'dbo.Users', N'U') IS NULL CREATE TABLE dbo.Users (
    UserID int IDENTITY PRIMARY KEY, UserName nvarchar(80) NOT NULL UNIQUE, DisplayName nvarchar(120) NOT NULL,
    PasswordHash nvarchar(300) NOT NULL, Email nvarchar(254) NULL, Phone nvarchar(20) NULL,
    RoleID int NOT NULL REFERENCES dbo.Roles(RoleID), IsActive bit NOT NULL CONSTRAINT DF_Users_IsActive DEFAULT(1),
    FailedLoginCount int NOT NULL CONSTRAINT DF_Users_Failed DEFAULT(0), LockedUntil datetime NULL,
    CreatedAt datetime NOT NULL CONSTRAINT DF_Users_Created DEFAULT(GETUTCDATE()), UpdatedAt datetime NULL);
IF OBJECT_ID(N'dbo.DiningTables', N'U') IS NULL CREATE TABLE dbo.DiningTables (
    TableID int IDENTITY PRIMARY KEY, TableCode nvarchar(30) NOT NULL UNIQUE, TableName nvarchar(80) NOT NULL,
    AreaName nvarchar(80) NULL, Status nvarchar(20) NOT NULL CONSTRAINT DF_Tables_Status DEFAULT('Available'),
    IsOrderingEnabled bit NOT NULL CONSTRAINT DF_Tables_Ordering DEFAULT(1), QrTokenHash char(64) NOT NULL UNIQUE,
    IsActive bit NOT NULL CONSTRAINT DF_Tables_Active DEFAULT(1), CreatedAt datetime NOT NULL CONSTRAINT DF_Tables_Created DEFAULT(GETUTCDATE()),
    CONSTRAINT CK_Tables_Status CHECK(Status IN ('Available','Occupied','Locked')));
IF OBJECT_ID(N'dbo.TableSessions', N'U') IS NULL CREATE TABLE dbo.TableSessions (
    TableSessionID bigint IDENTITY PRIMARY KEY, TableID int NOT NULL REFERENCES dbo.DiningTables(TableID),
    CustomerName nvarchar(120) NULL, CustomerPhone nvarchar(20) NULL, StartedAt datetime NOT NULL CONSTRAINT DF_TableSessions_Start DEFAULT(GETUTCDATE()),
    EndedAt datetime NULL, IsActive bit NOT NULL CONSTRAINT DF_TableSessions_Active DEFAULT(1));
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE object_id=OBJECT_ID(N'dbo.TableSessions') AND name=N'UX_TableSessions_ActiveTable')
    CREATE UNIQUE INDEX UX_TableSessions_ActiveTable ON dbo.TableSessions(TableID) WHERE IsActive=1;
IF OBJECT_ID(N'dbo.Categories', N'U') IS NULL CREATE TABLE dbo.Categories (
    CategoryID int IDENTITY PRIMARY KEY, CategoryName nvarchar(100) NOT NULL, DisplayOrder int NOT NULL DEFAULT(0), IsActive bit NOT NULL DEFAULT(1));
IF NOT EXISTS(SELECT 1 FROM dbo.Categories) INSERT dbo.Categories(CategoryName,DisplayOrder,IsActive) VALUES(N'Món chính',0,1);
IF OBJECT_ID(N'dbo.Products', N'U') IS NULL CREATE TABLE dbo.Products (
    ProductID int IDENTITY PRIMARY KEY, ProductCode nvarchar(40) NOT NULL UNIQUE, ProductName nvarchar(160) NOT NULL,
    CategoryID int NOT NULL REFERENCES dbo.Categories(CategoryID), Description nvarchar(1000) NULL,
    Price decimal(18,2) NOT NULL, ImagePath nvarchar(500) NULL, IsAvailable bit NOT NULL DEFAULT(1),
    DisplayOrder int NOT NULL DEFAULT(0), IsDeleted bit NOT NULL DEFAULT(0), CreatedAt datetime NOT NULL DEFAULT(GETUTCDATE()), UpdatedAt datetime NULL,
    CONSTRAINT CK_Products_Price CHECK(Price >= 0));
IF OBJECT_ID(N'dbo.Orders', N'U') IS NULL CREATE TABLE dbo.Orders (
    OrderID bigint IDENTITY PRIMARY KEY, OrderCode nvarchar(30) NOT NULL UNIQUE,
    TableID int NOT NULL REFERENCES dbo.DiningTables(TableID), TableSessionID bigint NOT NULL REFERENCES dbo.TableSessions(TableSessionID),
    CustomerName nvarchar(120) NOT NULL, CustomerPhone nvarchar(20) NOT NULL,
    PaymentStatus nvarchar(24) NOT NULL DEFAULT('Pending'), OrderStatus nvarchar(24) NOT NULL DEFAULT('PendingPayment'),
    TotalAmount decimal(18,2) NOT NULL, RejectReason nvarchar(500) NULL,
    CreatedAt datetime NOT NULL DEFAULT(GETUTCDATE()), UpdatedAt datetime NULL,
    CONSTRAINT CK_Orders_Total CHECK(TotalAmount > 0),
    CONSTRAINT CK_Orders_PaymentStatus CHECK(PaymentStatus IN ('Pending','Paid','Failed','RefundPending','Refunded')),
    CONSTRAINT CK_Orders_OrderStatus CHECK(OrderStatus IN ('PendingPayment','PendingApproval','Approved','Preparing','Ready','Completed','Rejected','Cancelled')));
IF OBJECT_ID(N'dbo.CK_Orders_Total',N'C') IS NOT NULL ALTER TABLE dbo.Orders DROP CONSTRAINT CK_Orders_Total;
ALTER TABLE dbo.Orders ADD CONSTRAINT CK_Orders_Total CHECK(TotalAmount > 0);
IF OBJECT_ID(N'dbo.OrderItems', N'U') IS NULL CREATE TABLE dbo.OrderItems (
    OrderItemID bigint IDENTITY PRIMARY KEY, OrderID bigint NOT NULL REFERENCES dbo.Orders(OrderID),
    ProductID int NOT NULL REFERENCES dbo.Products(ProductID), ProductName nvarchar(160) NOT NULL,
    UnitPrice decimal(18,2) NOT NULL, Quantity int NOT NULL, LineTotal AS (UnitPrice * Quantity) PERSISTED,
    CONSTRAINT CK_OrderItems_Quantity CHECK(Quantity BETWEEN 1 AND 99), CONSTRAINT CK_OrderItems_Price CHECK(UnitPrice >= 0));
IF OBJECT_ID(N'dbo.Payments', N'U') IS NULL CREATE TABLE dbo.Payments (
    PaymentID bigint IDENTITY PRIMARY KEY, OrderID bigint NOT NULL REFERENCES dbo.Orders(OrderID), Provider nvarchar(30) NOT NULL DEFAULT('MoMo'),
    RequestId nvarchar(100) NOT NULL UNIQUE, TransactionId nvarchar(100) NULL, Amount decimal(18,2) NOT NULL,
    Status nvarchar(24) NOT NULL DEFAULT('Created'), PayUrl nvarchar(1000) NULL, RawResult nvarchar(max) NULL,
    RefundTransactionId nvarchar(100) NULL, RefundNote nvarchar(500) NULL,
    CreatedAt datetime NOT NULL DEFAULT(GETUTCDATE()), UpdatedAt datetime NULL,
    CONSTRAINT CK_Payments_Status CHECK(Status IN ('Created','Pending','Succeeded','Failed','RefundPending','Refunded')));
IF OBJECT_ID(N'dbo.Banners', N'U') IS NULL CREATE TABLE dbo.Banners (
    BannerID int IDENTITY PRIMARY KEY, Title nvarchar(160) NOT NULL, ImagePath nvarchar(500) NOT NULL, LinkUrl nvarchar(500) NULL,
    Content nvarchar(2000) NULL, DisplayOrder int NOT NULL DEFAULT(0), StartsAt datetime NULL, EndsAt datetime NULL,
    IsActive bit NOT NULL DEFAULT(1), IsDeleted bit NOT NULL DEFAULT(0));
IF OBJECT_ID(N'dbo.Articles', N'U') IS NULL CREATE TABLE dbo.Articles (
    ArticleID int IDENTITY PRIMARY KEY, Title nvarchar(200) NOT NULL, Slug nvarchar(220) NOT NULL UNIQUE,
    Summary nvarchar(500) NULL, Content nvarchar(max) NOT NULL, ImagePath nvarchar(500) NULL,
    Status nvarchar(20) NOT NULL DEFAULT('Draft'), PublishedAt datetime NULL, CreatedBy int NULL REFERENCES dbo.Users(UserID),
    CreatedAt datetime NOT NULL DEFAULT(GETUTCDATE()), UpdatedAt datetime NULL, IsDeleted bit NOT NULL DEFAULT(0),
    CONSTRAINT CK_Articles_Status CHECK(Status IN ('Draft','Published')));
IF OBJECT_ID(N'dbo.OrderStatusHistory', N'U') IS NULL CREATE TABLE dbo.OrderStatusHistory (
    HistoryID bigint IDENTITY PRIMARY KEY, OrderID bigint NOT NULL REFERENCES dbo.Orders(OrderID),
    OldStatus nvarchar(24) NULL, NewStatus nvarchar(24) NOT NULL, ChangedBy int NULL REFERENCES dbo.Users(UserID),
    Note nvarchar(500) NULL, CreatedAt datetime NOT NULL DEFAULT(GETUTCDATE()));
IF OBJECT_ID(N'dbo.AuditLogs', N'U') IS NULL CREATE TABLE dbo.AuditLogs (
    AuditLogID bigint IDENTITY PRIMARY KEY, UserID int NULL REFERENCES dbo.Users(UserID), Action nvarchar(100) NOT NULL,
    EntityName nvarchar(80) NULL, EntityID nvarchar(80) NULL, Details nvarchar(1000) NULL,
    IpAddress nvarchar(45) NULL, CreatedAt datetime NOT NULL DEFAULT(GETUTCDATE()));
IF OBJECT_ID(N'dbo.SystemSettings', N'U') IS NULL CREATE TABLE dbo.SystemSettings (
    SettingKey nvarchar(100) NOT NULL PRIMARY KEY, SettingValue nvarchar(500) NOT NULL,
    UpdatedBy int NULL REFERENCES dbo.Users(UserID), UpdatedAt datetime NOT NULL DEFAULT(GETUTCDATE()));

IF NOT EXISTS(SELECT 1 FROM dbo.Roles WHERE RoleName=N'Super Admin') INSERT dbo.Roles(RoleName,IsSystem) VALUES(N'Super Admin',1);
IF NOT EXISTS(SELECT 1 FROM dbo.Roles WHERE RoleName=N'Admin') INSERT dbo.Roles(RoleName,IsSystem) VALUES(N'Admin',1);
INSERT dbo.Permissions(PermissionCode,Description)
SELECT seed.PermissionCode,seed.Description FROM (VALUES
 (N'User.View',N'View users'),(N'User.Create',N'Create users'),(N'User.Update',N'Update users'),(N'User.Disable',N'Disable users'),
 (N'Role.Manage',N'Manage roles and permissions'),(N'Product.View',N'View products'),(N'Product.Create',N'Create products'),(N'Product.Update',N'Update products'),
 (N'Order.View',N'View orders'),(N'Order.Approve',N'Approve orders'),(N'Order.Cancel',N'Cancel or reject orders'),
 (N'Order.Customer.View',N'View customer contact information'),(N'Payment.Refund',N'Manage payment refunds'),
 (N'Table.Manage',N'Manage dining tables'),(N'Report.View',N'View reports'),(N'Banner.Manage',N'Manage banners'),
 (N'Article.Manage',N'Manage articles'),(N'Settings.Manage',N'Manage system settings'),(N'Audit.View',N'View audit logs')) AS seed(PermissionCode,Description)
WHERE NOT EXISTS(SELECT 1 FROM dbo.Permissions p WHERE p.PermissionCode=seed.PermissionCode);
INSERT dbo.RolePermissions(RoleID,PermissionID)
SELECT r.RoleID,p.PermissionID FROM dbo.Roles r CROSS JOIN dbo.Permissions p
WHERE r.RoleName=N'Super Admin'
AND NOT EXISTS(SELECT 1 FROM dbo.RolePermissions rp WHERE rp.RoleID=r.RoleID AND rp.PermissionID=p.PermissionID);
INSERT dbo.RolePermissions(RoleID,PermissionID)
SELECT r.RoleID,p.PermissionID FROM dbo.Roles r CROSS JOIN dbo.Permissions p
WHERE r.RoleName=N'Admin' AND p.PermissionCode IN (N'Order.View',N'Order.Approve',N'Order.Cancel',N'Product.View',N'Product.Create',N'Product.Update',N'Table.Manage',N'Banner.Manage',N'Article.Manage')
AND NOT EXISTS(SELECT 1 FROM dbo.RolePermissions rp WHERE rp.RoleID=r.RoleID AND rp.PermissionID=p.PermissionID);
GO
