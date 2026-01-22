-- ============================================
-- SocketChat Database Setup Script
-- SQL Server LocalDB
-- ============================================

USE master;
GO

-- Create database if it doesn't exist
IF DB_ID('ChatUsers') IS NULL
BEGIN
    CREATE DATABASE ChatUsers;
    PRINT 'Database ChatUsers created successfully';
END
ELSE
BEGIN
    PRINT 'Database ChatUsers already exists';
END
GO

USE ChatUsers;
GO

-- ============================================
-- Create Users Table
-- ============================================
IF NOT EXISTS (SELECT * FROM sys.tables WHERE name = 'Users')
BEGIN
    CREATE TABLE Users (
        Id INT IDENTITY(1,1) PRIMARY KEY,
        Username NVARCHAR(100) NOT NULL UNIQUE,
        PasswordHash NVARCHAR(200) NOT NULL,
        Role NVARCHAR(20) NOT NULL,
        PublicKey NVARCHAR(MAX) NULL,
        CreatedAt DATETIME DEFAULT GETDATE(),
        LastLogin DATETIME NULL
    );
    PRINT 'Table Users created successfully';
END
GO

-- ============================================
-- Create Messages Table
-- ============================================
IF NOT EXISTS (SELECT * FROM sys.tables WHERE name = 'Messages')
BEGIN
    CREATE TABLE Messages (
        Id INT IDENTITY(1,1) PRIMARY KEY,
        Sender NVARCHAR(100),
        Receiver NVARCHAR(100),
        CipherText NVARCHAR(MAX),
        AESKeyEncrypted NVARCHAR(MAX),
        IV NVARCHAR(50),
        Timestamp DATETIME DEFAULT GETDATE()
    );
    PRINT 'Table Messages created successfully';
END
GO

-- ============================================
-- Create Files Table
-- ============================================
IF NOT EXISTS (SELECT * FROM sys.tables WHERE name = 'Files')
BEGIN
    CREATE TABLE Files (
        Id INT IDENTITY(1,1) PRIMARY KEY,
        FileName NVARCHAR(255),
        FilePath NVARCHAR(500),
        FileSize BIGINT,
        Sender NVARCHAR(100),
        Receiver NVARCHAR(100),
        AESKeyEncrypted NVARCHAR(MAX),
        UploadTime DATETIME DEFAULT GETDATE()
    );
    PRINT 'Table Files created successfully';
END
GO

-- ============================================
-- Create Calls Table
-- ============================================
IF NOT EXISTS (SELECT * FROM sys.tables WHERE name = 'Calls')
BEGIN
    CREATE TABLE Calls (
        Id INT IDENTITY(1,1) PRIMARY KEY,
        Caller NVARCHAR(100),
        Callee NVARCHAR(100),
        StartTime DATETIME DEFAULT GETDATE(),
        EndTime DATETIME NULL,
        RecordingPath NVARCHAR(500),
        Status NVARCHAR(50) DEFAULT 'Ended'
    );
    PRINT 'Table Calls created successfully';
END
GO

-- ============================================
-- Insert Test Users (Optional)
-- Password for all test users: "1234" (hashed with SHA-256)
-- ============================================
DECLARE @PasswordHash NVARCHAR(200) = 'A6xnQhbz4Vx2HuGl4lXwZ5U2I8iziLRFnhP5eNfIRvQ='; -- SHA-256 of "1234"

-- Check if test users exist
IF NOT EXISTS (SELECT * FROM Users WHERE Username = 'user1')
BEGIN
    INSERT INTO Users (Username, PasswordHash, Role, CreatedAt)
    VALUES ('user1', @PasswordHash, 'User', GETDATE());
    PRINT 'Test user1 created (password: 1234)';
END

IF NOT EXISTS (SELECT * FROM Users WHERE Username = 'user2')
BEGIN
    INSERT INTO Users (Username, PasswordHash, Role, CreatedAt)
    VALUES ('user2', @PasswordHash, 'User', GETDATE());
    PRINT 'Test user2 created (password: 1234)';
END

IF NOT EXISTS (SELECT * FROM Users WHERE Username = 'admin')
BEGIN
    INSERT INTO Users (Username, PasswordHash, Role, CreatedAt)
    VALUES ('admin', @PasswordHash, 'Admin', GETDATE());
    PRINT 'Test admin user created (password: 1234)';
END
GO

-- ============================================
-- Display summary
-- ============================================
PRINT '============================================';
PRINT 'Database Setup Complete!';
PRINT '============================================';
PRINT '';
PRINT 'Created Tables:';
SELECT name, create_date FROM sys.tables WHERE name IN ('Users', 'Messages', 'Files', 'Calls') ORDER BY name;
PRINT '';
PRINT 'Test Users:';
SELECT Username, Role, CreatedAt FROM Users;
PRINT '';
PRINT '============================================';
PRINT 'You can now run the SocketChat application!';
PRINT '============================================';
GO



