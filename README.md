# SocketChat - Secure Chat Application with Video Calls

A comprehensive chat application built with C# WinForms (.NET Framework 4.8) featuring encrypted messaging, file transfer, and video calling capabilities.

## 📋 Features

### 🔒 Security
- **AES-256 Encryption** for message and file content
- **RSA-2048 Encryption** for key exchange
- **SHA-256** password hashing
- End-to-end encrypted communications

### 💬 Messaging
- Real-time text messaging
- Encrypted file transfer
- Image sharing
- Message history stored in database

### 📹 Video Calling
- Webcam support via **AForge.Video**
- Audio capture via **NAudio**
- Video call recording to MP4 (via **Accord.Video.FFMPEG**)
- Real-time video/audio streaming

### 👥 Multi-Client Support
- Multiple simultaneous client connections
- User authentication system
- Session management
- Client presence tracking

## 🏗️ Project Structure

```
SocketChat/
├── SocketChat.Common/          # Shared library
│   ├── DTOs/                   # Data Transfer Objects
│   │   ├── UserDto.cs
│   │   ├── MessageDto.cs
│   │   ├── FileDto.cs
│   │   └── CallDto.cs
│   ├── Crypto/
│   │   └── CryptoHelper.cs    # AES-256 & RSA-2048 encryption
│   └── Utils/
│       ├── Logger.cs           # File logging
│       └── Config.cs           # Configuration management
│
├── SocketChat.Server/          # Server application
│   ├── FormServer.cs           # Server UI
│   ├── Core/
│   │   ├── ServerListener.cs  # TCP listener & client management
│   │   ├── AuthManager.cs     # User authentication
│   │   └── ClientSession.cs   # Individual client session
│   └── Data/
│       └── DbAccess.cs         # Database operations
│
└── SocketChat.Client/          # Client application
    ├── FormClient.cs           # Client UI
    ├── Core/
    │   ├── ClientHandler.cs    # TCP connection handler
    │   ├── FileTransfer.cs     # File send/receive
    │   └── VideoHandler.cs     # Webcam & audio capture
    └── UIHelpers/
        └── ChatRenderer.cs     # Chat message rendering
```

## 🔧 Prerequisites

### Software Requirements
- **Visual Studio 2017 or later** (with .NET Framework 4.8)
- **SQL Server LocalDB** (included with Visual Studio)
- **Windows 7 or later**

### Hardware Requirements
- Webcam (for video calling feature)
- Microphone (for audio in video calls)
- Minimum 4GB RAM
- 500MB free disk space

## 🚀 Installation & Setup

### Step 1: Clone or Download the Project
Place all project files in a folder (e.g., `C:\VHU\New folder (2)\`)

### Step 2: Install NuGet Packages
The project uses several NuGet packages. They should restore automatically when you build, but you can manually install them:

```
Common project:
- Newtonsoft.Json 13.0.3

Server project:
- Newtonsoft.Json 13.0.3

Client project:
- Newtonsoft.Json 13.0.3
- AForge 2.2.5
- AForge.Video 2.2.5
- AForge.Video.DirectShow 2.2.5
- NAudio 2.1.0
- Accord 3.8.0
- Accord.Video.FFMPEG 3.8.0
```

### Step 3: Setup Database

#### Option A: Using SQL Script (Recommended)
1. Open **SQL Server Management Studio** or **Visual Studio SQL Server Object Explorer**
2. Connect to `(LocalDB)\MSSQLLocalDB`
3. Open and execute `Database_Setup.sql`
4. Verify that `ChatUsers` database and all tables were created

#### Option B: Automatic Setup
1. The server application will automatically create tables on first run
2. Use the "Create Test Users" button in the server UI to create test accounts

### Step 4: Build the Solution
1. Open `SocketChat.sln` in Visual Studio
2. Right-click on the solution → **Restore NuGet Packages**
3. Build the solution (F6 or Build → Build Solution)
4. Verify no errors in the Error List

## 📖 Usage Guide

### Starting the Server

1. Run **SocketChat.Server.exe** (or press F5 in Visual Studio with Server as startup project)
2. Set the port (default: 8888)
3. Click **"Start Server"**
4. The log will show: `Server started on port 8888`
5. Click **"Create Test Users"** to create demo accounts:
   - username: `user1` / password: `1234`
   - username: `user2` / password: `1234`

### Connecting Clients

1. Run **SocketChat.Client.exe** (you can run multiple instances)
2. **Connection:**
   - Server IP: `127.0.0.1` (for localhost)
   - Port: `8888`
   - Click **"Connect"**
3. **Login:**
   - Username: `user1`
   - Password: `1234`
   - Click **"Login"**
4. You should see: `✓ Logged in as user1`

### Sending Messages

1. Enter receiver's username in "Send To" field (e.g., `user2`)
2. Type your message in the text box at the bottom
3. Click **"Send"** or press Enter
4. Messages are encrypted with AES-256 before sending

### Sending Files

1. Click **"Send File"**
2. Select a file from your computer
3. File will be encrypted and sent to the receiver
4. Received files are saved to: `C:\SocketChatData\Files\{Username}\`

### Video Calling

1. **Start your camera:**
   - Click **"Start Camera"** to preview your webcam
   - Your video appears in the top PictureBox

2. **Initiate a call:**
   - Enter receiver's username
   - Click **"Call Video"**
   - Wait for the other user to accept

3. **Receive a call:**
   - A dialog will appear: "user2 is calling you. Accept video call?"
   - Click **Yes** to accept or **No** to reject
   - Remote video appears in the bottom PictureBox

4. **End the call:**
   - Click **"End Call"**
   - Recording is automatically saved to: `C:\SocketChatData\Recordings\{Username}_{DateTime}.mp4`

## 🗄️ Database Schema

### Users Table
```sql
CREATE TABLE Users (
    Id INT IDENTITY(1,1) PRIMARY KEY,
    Username NVARCHAR(100) NOT NULL UNIQUE,
    PasswordHash NVARCHAR(200) NOT NULL,
    Role NVARCHAR(20) NOT NULL,
    PublicKey NVARCHAR(MAX) NULL,
    CreatedAt DATETIME DEFAULT GETDATE(),
    LastLogin DATETIME NULL
);
```

### Messages Table
```sql
CREATE TABLE Messages (
    Id INT IDENTITY(1,1) PRIMARY KEY,
    Sender NVARCHAR(100),
    Receiver NVARCHAR(100),
    CipherText NVARCHAR(MAX),
    AESKeyEncrypted NVARCHAR(MAX),
    IV NVARCHAR(50),
    Timestamp DATETIME DEFAULT GETDATE()
);
```

### Files Table
```sql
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
```

### Calls Table
```sql
CREATE TABLE Calls (
    Id INT IDENTITY(1,1) PRIMARY KEY,
    Caller NVARCHAR(100),
    Callee NVARCHAR(100),
    StartTime DATETIME DEFAULT GETDATE(),
    EndTime DATETIME NULL,
    RecordingPath NVARCHAR(500),
    Status NVARCHAR(50) DEFAULT 'Ended'
);
```

## 🔐 Security Architecture

### Encryption Flow

#### Message Encryption:
1. Client generates random AES-256 key
2. Message is encrypted with AES-256-CBC
3. AES key is encrypted with receiver's RSA-2048 public key
4. Encrypted message + encrypted key + IV sent to server
5. Server forwards to receiver
6. Receiver decrypts AES key with their RSA private key
7. Receiver decrypts message with AES key

#### File Encryption:
- Same process as message encryption
- Files are encrypted in chunks for large files

#### Password Security:
- Passwords are hashed with SHA-256
- Only hashes are stored in database
- Hashes are compared during authentication

## 📁 File Locations

- **Config:** `%AppData%\SocketChat\config.json`
- **Logs:** `%AppData%\SocketChat\Logs\SocketChat_YYYYMMDD.log`
- **Database:** `{ProjectRoot}\SocketChat.Server\bin\Debug\App_Data\ChatUsers.mdf`
- **Received Files:** `C:\SocketChatData\Files\{Username}\`
- **Call Recordings:** `C:\SocketChatData\Recordings\{Username}_{DateTime}.mp4`

## 🐛 Troubleshooting

### Database Connection Error
**Problem:** "Cannot open database 'ChatUsers'"  
**Solution:**
1. Ensure SQL Server LocalDB is installed
2. Run `Database_Setup.sql` script
3. Check connection string in `Config.cs`

### Server Won't Start
**Problem:** "Port already in use"  
**Solution:**
1. Change port number (try 9999, 7777, etc.)
2. Or stop other applications using port 8888

### Camera Not Working
**Problem:** "Failed to start camera"  
**Solution:**
1. Ensure webcam is connected and not used by another application
2. Check webcam drivers
3. Grant camera permissions to the application

### Files Not Receiving
**Problem:** Files are sent but not saved  
**Solution:**
1. Check `C:\SocketChatData\Files\` directory exists
2. Verify write permissions
3. Check server logs for errors

### Video Call Issues
**Problem:** No video/audio during call  
**Solution:**
1. Both users must click "Start Camera" before calling
2. Ensure firewall allows the application
3. Check microphone permissions

## 🔧 Configuration

Edit `config.json` in `%AppData%\SocketChat\`:

```json
{
  "ServerIP": "127.0.0.1",
  "ServerPort": "8888",
  "BufferSize": "8192",
  "MaxClients": "100",
  "DBConnectionString": "Data Source=(LocalDB)\\MSSQLLocalDB;AttachDbFilename=|DataDirectory|\\ChatUsers.mdf;Integrated Security=True",
  "DataDirectory": "C:\\SocketChatData",
  "RecordingsDirectory": "C:\\SocketChatData\\Recordings",
  "FilesDirectory": "C:\\SocketChatData\\Files"
}
```

## 📝 API/Protocol

### Message Types

#### Authentication:
```json
{
  "Type": "AUTH",
  "Username": "user1",
  "Password": "1234",
  "PublicKey": "RSA_PUBLIC_KEY"
}
```

#### Message:
```json
{
  "Type": "MESSAGE",
  "Receiver": "user2",
  "CipherText": "ENCRYPTED_MESSAGE",
  "AESKeyEncrypted": "RSA_ENCRYPTED_AES_KEY",
  "IV": "INITIALIZATION_VECTOR"
}
```

#### File Transfer:
```json
{
  "Type": "FILE",
  "Receiver": "user2",
  "FileName": "document.pdf",
  "FileData": "BASE64_ENCRYPTED_DATA",
  "AESKeyEncrypted": "RSA_ENCRYPTED_AES_KEY",
  "IV": "INITIALIZATION_VECTOR"
}
```

#### Call Signal:
```json
{
  "Type": "CALL_SIGNAL",
  "Receiver": "user2",
  "SignalType": "CALL_REQUEST" // or CALL_ACCEPT, CALL_REJECT, CALL_END
}
```

## 🎯 Testing the Application

### Test Scenario 1: Two-User Chat
1. Start server
2. Run two client instances
3. Login as `user1` and `user2`
4. Send messages between them
5. Verify encryption in database (Messages table shows encrypted CipherText)

### Test Scenario 2: File Transfer
1. Login with two users
2. Send a file from user1 to user2
3. Check `C:\SocketChatData\Files\user2\` for received file
4. Verify file integrity

### Test Scenario 3: Video Call
1. Ensure both users have webcams
2. Start camera on both clients
3. User1 calls User2
4. Accept the call
5. Verify video streams on both sides
6. End call and check recording file

## 🛠️ Development

### Adding New Features
1. Define DTO in `SocketChat.Common` if needed
2. Implement server-side logic in `ServerListener.cs`
3. Implement client-side logic in `ClientHandler.cs`
4. Update UI in `FormClient.cs`

### Debugging Tips
- Check logs in `%AppData%\SocketChat\Logs\`
- Use Visual Studio debugger with breakpoints
- Monitor server log window in real-time
- Check database tables for stored data

## ⚠️ Known Limitations

1. Server supports one-to-one video calls (not group calls)
2. Video quality depends on network bandwidth
3. Large files may take time to encrypt/decrypt
4. LocalDB is for development; use SQL Server for production

## 📄 License

This project is created for educational purposes.

## 👨‍💻 Support

For issues or questions:
1. Check the troubleshooting section
2. Review log files in `%AppData%\SocketChat\Logs\`
3. Verify all prerequisites are installed
4. Ensure firewall allows the application

---

**Created:** 2025  
**Framework:** .NET Framework 4.8  
**Language:** C#  
**Platform:** Windows Desktop (WinForms)
