using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Net.Sockets;
using System.Threading;
using Newtonsoft.Json;
using SocketChat.Common;
using SocketChat.Common.Crypto;
using SocketChat.Common.Utils;
using SocketChat.Server.Data;

namespace SocketChat.Server.Core
{
    /// <summary>
    /// Manages TCP listener and multiple client connections
    /// </summary>
    public class ServerListener
    {
        private TcpListener _listener;
        private Thread _listenerThread;
        private bool _isRunning;
        private readonly List<ClientSession> _clients;
        private readonly object _clientsLock = new object();
        
        private readonly DbAccess _db;
        private readonly AuthManager _authManager;

        public event Action<string> LogMessage;
        public event Action<ClientSession> ClientConnected;
        public event Action<ClientSession> ClientDisconnected;
        public event Action<ClientSession> UserAuthenticated;

        public int Port { get; private set; }
        public int ClientCount 
        { 
            get 
            { 
                lock (_clientsLock) 
                { 
                    return _clients.Count; 
                } 
            } 
        }

        public ServerListener()
        {
            _clients = new List<ClientSession>();
            _db = new DbAccess();
            _authManager = new AuthManager(_db);
        }

        /// <summary>
        /// Start the server on specified port
        /// </summary>
        public bool Start(int port)
        {
            try
            {
                if (_isRunning)
                {
                    Log("Server is already running");
                    return false;
                }

                // Initialize database
                if (!_db.InitializeDatabase())
                {
                    Log("ERROR: Failed to initialize database");
                    return false;
                }

                Port = port;
                _listener = new TcpListener(IPAddress.Any, port);
                _listener.Start();
                _isRunning = true;

                _listenerThread = new Thread(ListenForClients);
                _listenerThread.IsBackground = true;
                _listenerThread.Start();

                Log($"Server started on port {port}");
                Logger.Info($"Server started on port {port}", "ServerListener");
                return true;
            }
            catch (Exception ex)
            {
                Log($"ERROR starting server: {ex.Message}");
                Logger.Error("Failed to start server", "ServerListener", ex);
                return false;
            }
        }

        /// <summary>
        /// Stop the server
        /// </summary>
        public void Stop()
        {
            try
            {
                _isRunning = false;
                _listener?.Stop();

                // Disconnect all clients
                lock (_clientsLock)
                {
                    foreach (var client in _clients.ToList())
                    {
                        client.Close();
                    }
                    _clients.Clear();
                }

                Log("Server stopped");
                Logger.Info("Server stopped", "ServerListener");
            }
            catch (Exception ex)
            {
                Log($"ERROR stopping server: {ex.Message}");
                Logger.Error("Error stopping server", "ServerListener", ex);
            }
        }

        /// <summary>
        /// Listen for incoming client connections
        /// </summary>
        private void ListenForClients()
        {
            try
            {
                while (_isRunning)
                {
                    if (_listener.Pending())
                    {
                        TcpClient tcpClient = _listener.AcceptTcpClient();
                        Log($"New connection from {tcpClient.Client.RemoteEndPoint}");

                        var session = new ClientSession(tcpClient);
                        session.DataReceived += OnClientDataReceived;
                        session.Disconnected += OnClientDisconnected;

                        lock (_clientsLock)
                        {
                            _clients.Add(session);
                        }

                        session.StartListening();
                        ClientConnected?.Invoke(session);
                    }
                    else
                    {
                        Thread.Sleep(100); // Avoid busy waiting
                    }
                }
            }
            catch (Exception ex)
            {
                if (_isRunning) // Only log if we didn't intentionally stop
                {
                    Log($"ERROR in listener: {ex.Message}");
                    Logger.Error("Listener thread error", "ServerListener", ex);
                }
            }
        }

        /// <summary>
        /// Handle data received from client
        /// </summary>
        private void OnClientDataReceived(ClientSession session, string data)
        {
            try
            {
                // Parse JSON command
                var command = JsonConvert.DeserializeObject<dynamic>(data);
                string type = command.Type?.ToString();

                switch (type)
                {
                    case "AUTH":
                        HandleAuthentication(session, command);
                        break;
                    case "REGISTER":
                        HandleRegistration(session, command);
                        break;
                    case "MESSAGE":
                        HandleMessage(session, command);
                        break;
                    case "FILE":
                        HandleFileTransfer(session, command);
                        break;
                    case "CALL_SIGNAL":
                        HandleCallSignal(session, command);
                        break;
                    case "VIDEO_FRAME":
                        HandleVideoFrame(session, command);
                        break;
                    default:
                        Log($"Unknown command type from {session.Username}: {type}");
                        break;
                }
            }
            catch (Exception ex)
            {
                Log($"ERROR processing data from {session.Username ?? "unknown"}: {ex.Message}");
                Logger.Error($"Error processing client data", "ServerListener", ex);
            }
        }

        /// <summary>
        /// Handle user authentication
        /// </summary>
        private void HandleAuthentication(ClientSession session, dynamic command)
        {
            try
            {
                string username = command.Username?.ToString();
                string password = command.Password?.ToString();
                string publicKey = command.PublicKey?.ToString();

                var user = _authManager.Authenticate(username, password);
                
                if (user != null)
                {
                    session.Username = username;
                    session.IsAuthenticated = true;
                    session.PublicKey = publicKey;

                    // Update public key if provided
                    if (!string.IsNullOrEmpty(publicKey))
                    {
                        _authManager.UpdatePublicKey(username, publicKey);
                    }

                    // Load message history
                    var messages = _db.GetUserMessages(username);

                    var response = new
                    {
                        Type = "AUTH_RESPONSE",
                        Success = true,
                        Username = username,
                        Message = "Authentication successful",
                        MessageHistory = messages
                    };
                    
                    session.SendData(JsonConvert.SerializeObject(response));
                    Log($"User authenticated: {username} (loaded {messages.Count} messages)");
                    
                    // Fire UserAuthenticated event to update UI
                    UserAuthenticated?.Invoke(session);
                }
                else
                {
                    var response = new
                    {
                        Type = "AUTH_RESPONSE",
                        Success = false,
                        Message = "Invalid username or password"
                    };
                    
                    session.SendData(JsonConvert.SerializeObject(response));
                    Log($"Failed authentication for: {username}");
                }
            }
            catch (Exception ex)
            {
                Logger.Error("Authentication handler error", "ServerListener", ex);
            }
        }

        /// <summary>
        /// Handle user registration
        /// </summary>
        private void HandleRegistration(ClientSession session, dynamic command)
        {
            try
            {
                string username = command.Username?.ToString();
                string password = command.Password?.ToString();

                bool success = _authManager.Register(username, password);
                
                var response = new
                {
                    Type = "REGISTER_RESPONSE",
                    Success = success,
                    Message = success ? "Registration successful" : "Registration failed (user may already exist)"
                };
                
                session.SendData(JsonConvert.SerializeObject(response));
                Log($"Registration attempt for {username}: {(success ? "Success" : "Failed")}");
            }
            catch (Exception ex)
            {
                Logger.Error("Registration handler error", "ServerListener", ex);
            }
        }

        /// <summary>
        /// Handle message forwarding between clients
        /// </summary>
        private void HandleMessage(ClientSession sender, dynamic command)
        {
            try
            {
                if (!sender.IsAuthenticated)
                {
                    Log($"Unauthenticated client tried to send message");
                    return;
                }

                string receiver = command.Receiver?.ToString();
                string plainText = command.CipherText?.ToString(); // Received as plain text

                // ENCRYPT message before saving to database
                string encryptedText = plainText;
                string aesKeyEncrypted = "";
                string iv = "";

                try
                {
                    // Generate AES key and IV
                    var (aesKey, aesIV) = CryptoHelper.GenerateAESKey();

                    // Encrypt message with AES
                    byte[] encryptedData = CryptoHelper.EncryptAES(plainText, aesKey, aesIV);
                    encryptedText = Convert.ToBase64String(encryptedData);

                    // For demo, encrypt AES key with server's own key (in real app, use receiver's public key)
                    aesKeyEncrypted = Convert.ToBase64String(aesKey);
                    iv = Convert.ToBase64String(aesIV);
                    
                    // Debug log
                    Logger.Info($"Message encrypted: '{plainText}' → '{encryptedText.Substring(0, Math.Min(20, encryptedText.Length))}...'", "ServerListener");
                }
                catch (Exception ex)
                {
                    Logger.Warning($"Encryption failed, saving plain text: {ex.Message}", "ServerListener");
                    Logger.Error("Encryption error details", "ServerListener", ex);
                }

                // Save ENCRYPTED message to database
                var messageDto = new MessageDto
                {
                    Sender = sender.Username,
                    Receiver = receiver,
                    CipherText = encryptedText,  // ENCRYPTED for DB
                    AESKeyEncrypted = aesKeyEncrypted,
                    IV = iv,
                    Timestamp = DateTime.Now
                };
                
                _db.SaveMessage(messageDto);

                // Forward PLAIN TEXT to clients
                var forward = new
                {
                    Type = "MESSAGE",
                    Sender = sender.Username,
                    Receiver = receiver,
                    CipherText = plainText,  // PLAIN TEXT for clients
                    AESKeyEncrypted = "",
                    IV = "",
                    Timestamp = DateTime.Now
                };
                string forwardJson = JsonConvert.SerializeObject(forward);

                // Check if this is a broadcast message (empty receiver)
                if (string.IsNullOrEmpty(receiver))
                {
                    // BROADCAST - Send to ALL authenticated clients (except sender)
                    int broadcastCount = 0;
                    lock (_clients)
                    {
                        foreach (var client in _clients)
                        {
                            if (client.IsAuthenticated && client.Username != sender.Username)
                            {
                                client.SendData(forwardJson);
                                broadcastCount++;
                            }
                        }
                    }
                    Log($"Broadcast message from {sender.Username} sent to {broadcastCount} clients");
                }
                else
                {
                    // PRIVATE MESSAGE - Forward to specific receiver
                    var receiverSession = GetClientByUsername(receiver);
                    if (receiverSession != null)
                    {
                        receiverSession.SendData(forwardJson);
                        Log($"Private message forwarded: {sender.Username} -> {receiver}");
                    }
                    else
                    {
                        Log($"Receiver {receiver} is offline, message saved to DB");
                    }
                }
            }
            catch (Exception ex)
            {
                Logger.Error("Message handler error", "ServerListener", ex);
            }
        }

        /// <summary>
        /// Handle file transfer between clients
        /// </summary>
        private void HandleFileTransfer(ClientSession sender, dynamic command)
        {
            try
            {
                if (!sender.IsAuthenticated) return;

                string receiver = command.Receiver?.ToString();
                string fileName = command.FileName?.ToString();
                string fileData = command.FileData?.ToString();
                long fileSize = command.FileSize != null ? (long)command.FileSize : 0;
                
                // Save file metadata to database
                var fileDto = new FileDto
                {
                    FileName = fileName,
                    Sender = sender.Username,
                    Receiver = receiver,
                    FileSize = fileSize
                };
                
                _db.SaveFileMetadata(fileDto);

                // Forward file to receiver with sender info
                var forward = new
                {
                    Type = "FILE",
                    Sender = sender.Username,
                    Receiver = receiver,
                    FileName = fileName,
                    FileSize = fileSize,
                    FileData = fileData
                };

                var receiverSession = GetClientByUsername(receiver);
                if (receiverSession != null)
                {
                    receiverSession.SendData(JsonConvert.SerializeObject(forward));
                    Log($"File forwarded: {sender.Username} -> {receiver} ({fileName}, {fileSize} bytes)");
                }
                else
                {
                    Log($"Receiver {receiver} is offline, file metadata saved to DB");
                }
            }
            catch (Exception ex)
            {
                Logger.Error("File transfer handler error", "ServerListener", ex);
            }
        }

        /// <summary>
        /// Handle call signaling (call request, accept, reject, end)
        /// </summary>
        private void HandleCallSignal(ClientSession sender, dynamic command)
        {
            try
            {
                if (!sender.IsAuthenticated) return;

                string receiver = command.Receiver?.ToString();
                string signalType = command.SignalType?.ToString();

                // Forward signal to receiver
                var receiverSession = GetClientByUsername(receiver);
                if (receiverSession != null)
                {
                    var signal = new
                    {
                        Type = "CALL_SIGNAL",
                        Sender = sender.Username,
                        Receiver = receiver,
                        SignalType = signalType
                    };
                    
                    receiverSession.SendData(JsonConvert.SerializeObject(signal));
                    Log($"Call signal forwarded: {sender.Username} -> {receiver} ({signalType})");
                }
            }
            catch (Exception ex)
            {
                Logger.Error("Call signal handler error", "ServerListener", ex);
            }
        }

        /// <summary>
        /// Handle video frame forwarding
        /// </summary>
        private void HandleVideoFrame(ClientSession sender, dynamic command)
        {
            try
            {
                if (!sender.IsAuthenticated)
                {
                    Log($"Unauthenticated client tried to send video frame");
                    return;
                }

                string receiver = command.Receiver?.ToString();
                
                // Forward frame to receiver
                var receiverSession = GetClientByUsername(receiver);
                if (receiverSession != null)
                {
                    var frame = new
                    {
                        Type = "VIDEO_FRAME",
                        Sender = sender.Username,
                        VideoFrame = command.VideoFrame?.ToString(),
                        AudioData = command.AudioData?.ToString()
                    };
                    
                    bool sent = receiverSession.SendData(JsonConvert.SerializeObject(frame));
                    // Log disabled - too much spam
                    // Log($"Video frame forwarded: {sender.Username} -> {receiver} (success: {sent})");
                }
                else
                {
                    Log($"Video frame failed: receiver {receiver} not found (from {sender.Username})");
                }
            }
            catch (Exception ex)
            {
                Log($"ERROR forwarding video frame: {ex.Message}");
                Logger.Error("Video frame handler error", "ServerListener", ex);
            }
        }

        /// <summary>
        /// Handle client disconnection
        /// </summary>
        private void OnClientDisconnected(ClientSession session)
        {
            lock (_clientsLock)
            {
                _clients.Remove(session);
            }
            
            Log($"Client disconnected: {session.Username ?? "unknown"} (Total: {ClientCount})");
            ClientDisconnected?.Invoke(session);
        }

        /// <summary>
        /// Get client session by username
        /// </summary>
        private ClientSession GetClientByUsername(string username)
        {
            lock (_clientsLock)
            {
                return _clients.FirstOrDefault(c => c.Username == username && c.IsAuthenticated);
            }
        }

        /// <summary>
        /// Get list of connected clients
        /// </summary>
        public List<string> GetConnectedClients()
        {
            lock (_clientsLock)
            {
                return _clients
                    .Where(c => c.IsAuthenticated)
                    .Select(c => c.Username)
                    .ToList();
            }
        }

        /// <summary>
        /// Log message
        /// </summary>
        private void Log(string message)
        {
            LogMessage?.Invoke($"[{DateTime.Now:HH:mm:ss}] {message}");
        }
    }
}

