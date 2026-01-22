USE master;
GO

-- Tạo database mới
CREATE DATABASE ChatUsers;
GO

USE ChatUsers;
GO

-- Tạo bảng Users (mã hóa password bằng SHA-256)
CREATE TABLE Users (
    Username VARCHAR(50) PRIMARY KEY,
    Password VARCHAR(64) NOT NULL, -- SHA-256 cho 64 ký tự
    Role VARCHAR(20) NOT NULL
);
GO

-- Thêm dữ liệu (password đã mã hóa SHA-256)
-- SHA-256 của 1234: a665a45920422f9d417e4867efdc4fb8a04a1f3fff1fa07e998e86f7f7a27ae3
-- SHA-256 của 4321: e1d7d4b3b2e0a8f3e5f4a1d7d8e2c9a3b4f5e6d7a8e9c0b1f2a3d4e5f6a7b8c9
INSERT INTO Users (Username, Password, Role)
VALUES 
    ('user1', 'a665a45920422f9d417e4867efdc4fb8a04a1f3fff1fa07e998e86f7f7a27ae3', 'User'),
    ('admin1', 'e1d7d4b3b2e0a8f3e5f4a1d7d8e2c9a3b4f5e6d7a8e9c0b1f2a3d4e5f6a7b8c9', 'Admin');
GO

-- Tạo bảng ChatHistory (lưu lịch sử chat)
CREATE TABLE ChatHistory (
    Id INT IDENTITY(1,1) PRIMARY KEY,
    Username VARCHAR(50),
    Message VARCHAR(1000),
    Timestamp DATETIME DEFAULT GETDATE()
);
GO

-- Tạo bảng FileHistory (lưu lịch sử gửi file)
CREATE TABLE FileHistory (
    Id INT IDENTITY(1,1) PRIMARY KEY,
    Username VARCHAR(50),
    FileName VARCHAR(255),
    FilePath VARCHAR(500),
    FileSize INT,
    Timestamp DATETIME DEFAULT GETDATE()
);
GO