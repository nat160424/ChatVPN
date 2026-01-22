using System;
using System.Net.Sockets;
using System.Text;
using System.Threading;
using Newtonsoft.Json;
using SocketChat.Common;
using SocketChat.Common.Crypto;
using SocketChat.Common.Utils;

namespace SocketChat.Client.Core
{
    /// <summary>
    /// Handles TCP connection to server
    /// </summary>
    public class ClientHandler
    {
        private TcpClient _client;
        private NetworkStream _stream;
        private Thread _receiveThread;
        private bool _isConnected;

        public string Username { get; private set; }
        public string PrivateKey { get; private set; }
        public string PublicKey { get; private set; }

        public event Action<bool, string> AuthenticationResponse;
        public event Action<bool, string> RegistrationResponse;
        public event Action<MessageDto> MessageReceived;
        public event Action<FileDto> FileReceived;
        public event Action<CallDto> CallSignalReceived;
        public event Action<CallDto> VideoFrameReceived;
        public event Action Disconnected;

        public bool IsConnected => _isConnected && _client?.Connected == true;

        public ClientHandler()
        {
            // Generate RSA key pair for this client
            var keys = CryptoHelper.GenerateRSAKeys();
            PublicKey = keys.publicKey;
            PrivateKey = keys.privateKey;
        }

        /// <summary>
        /// Connect to server
        /// </summary>
        public bool Connect(string serverIP, int port)
        {
            try
            {
                _client = new TcpClient();
                _client.Connect(serverIP, port);
                _stream = _client.GetStream();
                _isConnected = true;

                _receiveThread = new Thread(ReceiveData);
                _receiveThread.IsBackground = true;
                _receiveThread.Start();

                Logger.Info($"Connected to server {serverIP}:{port}", "ClientHandler");
                return true;
            }
            catch (Exception ex)
            {
                Logger.Error($"Failed to connect to {serverIP}:{port}", "ClientHandler", ex);
                return false;
            }
        }

        /// <summary>
        /// Disconnect from server
        /// </summary>
        public void Disconnect()
        {
            try
            {
                _isConnected = false;
                _stream?.Close();
                _client?.Close();
                
                Logger.Info("Disconnected from server", "ClientHandler");
                Disconnected?.Invoke();
            }
            catch (Exception ex)
            {
                Logger.Error("Error disconnecting", "ClientHandler", ex);
            }
        }

        /// <summary>
        /// Authenticate with username and password
        /// </summary>
        public void Authenticate(string username, string password)
        {
            try
            {
                var command = new
                {
                    Type = "AUTH",
                    Username = username,
                    Password = password,
                    PublicKey = PublicKey
                };

                SendData(JsonConvert.SerializeObject(command));
                Logger.Info($"Authentication request sent for {username}", "ClientHandler");
            }
            catch (Exception ex)
            {
                Logger.Error("Authentication error", "ClientHandler", ex);
                AuthenticationResponse?.Invoke(false, "Failed to send authentication request");
            }
        }

        /// <summary>
        /// Register new user
        /// </summary>
        public void Register(string username, string password)
        {
            try
            {
                var command = new
                {
                    Type = "REGISTER",
                    Username = username,
                    Password = password
                };

                SendData(JsonConvert.SerializeObject(command));
                Logger.Info($"Registration request sent for {username}", "ClientHandler");
            }
            catch (Exception ex)
            {
                Logger.Error("Registration error", "ClientHandler", ex);
                RegistrationResponse?.Invoke(false, "Failed to send registration request");
            }
        }

        /// <summary>
        /// Send encrypted message
        /// </summary>
        public void SendMessage(string receiver, string plainText, string receiverPublicKey)
        {
            try
            {
                // Send plain text (server will encrypt before saving to DB)
                var command = new
                {
                    Type = "MESSAGE",
                    Receiver = receiver,
                    CipherText = plainText,  // Send as plain text
                    AESKeyEncrypted = "",
                    IV = ""
                };

                SendData(JsonConvert.SerializeObject(command));
                Logger.Info($"Message sent to {receiver}", "ClientHandler");
            }
            catch (Exception ex)
            {
                Logger.Error($"Error sending message to {receiver}", "ClientHandler", ex);
            }
        }

        /// <summary>
        /// Send file
        /// </summary>
        public void SendFile(string receiver, string fileName, byte[] fileData, string receiverPublicKey)
        {
            try
            {
                // Send file as Base64 (no encryption for simplicity)
                var command = new
                {
                    Type = "FILE",
                    Receiver = receiver,
                    FileName = fileName,
                    FileSize = fileData.Length,
                    FileData = Convert.ToBase64String(fileData),  // Plain Base64
                    Sender = Username
                };

                SendData(JsonConvert.SerializeObject(command));
                Logger.Info($"File sent to {receiver}: {fileName} ({fileData.Length} bytes)", "ClientHandler");
            }
            catch (Exception ex)
            {
                Logger.Error($"Error sending file to {receiver}", "ClientHandler", ex);
            }
        }

        /// <summary>
        /// Send call signal
        /// </summary>
        public void SendCallSignal(string receiver, string signalType)
        {
            try
            {
                var command = new
                {
                    Type = "CALL_SIGNAL",
                    Receiver = receiver,
                    SignalType = signalType
                };

                SendData(JsonConvert.SerializeObject(command));
                Logger.Info($"Call signal sent to {receiver}: {signalType}", "ClientHandler");
            }
            catch (Exception ex)
            {
                Logger.Error($"Error sending call signal", "ClientHandler", ex);
            }
        }

        /// <summary>
        /// Send video frame
        /// </summary>
        public void SendVideoFrame(string receiver, byte[] videoFrame, byte[] audioData)
        {
            try
            {
                var command = new
                {
                    Type = "VIDEO_FRAME",
                    Receiver = receiver,
                    VideoFrame = videoFrame != null ? Convert.ToBase64String(videoFrame) : null,
                    AudioData = audioData != null ? Convert.ToBase64String(audioData) : null
                };

                SendData(JsonConvert.SerializeObject(command));
            }
            catch (Exception ex)
            {
                Logger.Error($"Error sending video frame", "ClientHandler", ex);
            }
        }

        /// <summary>
        /// Receive data from server
        /// </summary>
        private void ReceiveData()
        {
            byte[] buffer = new byte[Config.BufferSize];
            StringBuilder messageBuffer = new StringBuilder();

            try
            {
                while (_isConnected && _client.Connected)
                {
                    int bytesRead = _stream.Read(buffer, 0, buffer.Length);
                    if (bytesRead == 0)
                    {
                        break; // Connection closed
                    }

                    string chunk = Encoding.UTF8.GetString(buffer, 0, bytesRead);
                    messageBuffer.Append(chunk);

                    // Process complete messages (delimited by \n)
                    string fullData = messageBuffer.ToString();
                    int delimiterIndex;
                    
                    while ((delimiterIndex = fullData.IndexOf('\n')) >= 0)
                    {
                        // Extract one complete message
                        string completeMessage = fullData.Substring(0, delimiterIndex);
                        
                        if (!string.IsNullOrWhiteSpace(completeMessage))
                        {
                            ProcessReceivedData(completeMessage);
                        }
                        
                        // Remove processed message from buffer
                        fullData = fullData.Substring(delimiterIndex + 1);
                        messageBuffer.Clear();
                        messageBuffer.Append(fullData);
                    }
                }
            }
            catch (Exception ex)
            {
                if (_isConnected) // Only log if we didn't intentionally disconnect
                {
                    Logger.Error("Error receiving data", "ClientHandler", ex);
                }
            }
            finally
            {
                Disconnect();
            }
        }

        /// <summary>
        /// Process received data from server
        /// </summary>
        private void ProcessReceivedData(string data)
        {
            try
            {
                var response = JsonConvert.DeserializeObject<dynamic>(data);
                string type = response.Type?.ToString();

                // DEBUG: Log all received message types
                Logger.Info($"Received message type: {type}", "ClientHandler");

                switch (type)
                {
                    case "AUTH_RESPONSE":
                        HandleAuthResponse(response);
                        break;
                    case "REGISTER_RESPONSE":
                        HandleRegisterResponse(response);
                        break;
                    case "MESSAGE":
                        HandleMessage(response);
                        break;
                    case "FILE":
                        Logger.Info("FILE message received, calling HandleFile()", "ClientHandler");
                        HandleFile(response);
                        break;
                    case "CALL_SIGNAL":
                        HandleCallSignal(response);
                        break;
                    case "VIDEO_FRAME":
                        HandleVideoFrame(response);
                        break;
                    default:
                        Logger.Warning($"Unknown response type: {type}", "ClientHandler");
                        break;
                }
            }
            catch (Exception ex)
            {
                Logger.Error("Error processing received data", "ClientHandler", ex);
            }
        }

        private void HandleAuthResponse(dynamic response)
        {
            bool success = response.Success;
            string message = response.Message?.ToString();
            
            if (success)
            {
                Username = response.Username?.ToString();
                
                // Load message history if provided
                if (response.MessageHistory != null)
                {
                    foreach (var msg in response.MessageHistory)
                    {
                        var messageDto = new MessageDto
                        {
                            Sender = msg.Sender?.ToString(),
                            Receiver = msg.Receiver?.ToString(),
                            CipherText = msg.CipherText?.ToString(), // Plain text (temp, no encryption)
                            Timestamp = msg.Timestamp != null ? (DateTime)msg.Timestamp : DateTime.Now
                        };
                        
                        MessageReceived?.Invoke(messageDto);
                    }
                    
                    int count = response.MessageHistory.Count;
                    Logger.Info($"Authentication successful: {Username} (loaded {count} messages)", "ClientHandler");
                }
                else
                {
                    Logger.Info($"Authentication successful: {Username}", "ClientHandler");
                }
            }
            
            AuthenticationResponse?.Invoke(success, message);
        }

        private void HandleRegisterResponse(dynamic response)
        {
            bool success = response.Success;
            string message = response.Message?.ToString();
            RegistrationResponse?.Invoke(success, message);
        }

        private void HandleMessage(dynamic response)
        {
            try
            {
                // Receive plain text directly (no decryption needed)
                string plainText = response.CipherText?.ToString();

                var messageDto = new MessageDto
                {
                    Sender = response.Sender?.ToString(),
                    Receiver = response.Receiver?.ToString(),
                    CipherText = plainText, // Plain text from server
                    Timestamp = response.Timestamp != null ? (DateTime)response.Timestamp : DateTime.Now
                };

                MessageReceived?.Invoke(messageDto);
            }
            catch (Exception ex)
            {
                Logger.Error("Error receiving message", "ClientHandler", ex);
            }
        }

        private void HandleFile(dynamic response)
        {
            try
            {
                Logger.Info("HandleFile() called", "ClientHandler");
                
                // Receive plain Base64 file data (no decryption)
                string fileName = response.FileName?.ToString();
                string sender = response.Sender?.ToString();
                string fileDataBase64 = response.FileData?.ToString();
                
                Logger.Info($"File details: {fileName} from {sender}, Base64 length: {fileDataBase64?.Length ?? 0}", "ClientHandler");
                
                byte[] fileData = Convert.FromBase64String(fileDataBase64);
                Logger.Info($"File decoded: {fileData.Length} bytes", "ClientHandler");

                var fileDto = new FileDto
                {
                    FileName = fileName,
                    Sender = sender,
                    Receiver = response.Receiver?.ToString(),
                    FileData = fileData,
                    FileSize = fileData.Length
                };

                Logger.Info($"Invoking FileReceived event for {fileName}", "ClientHandler");
                FileReceived?.Invoke(fileDto);
                Logger.Info($"File received and event fired: {fileDto.FileName} from {fileDto.Sender}", "ClientHandler");
            }
            catch (Exception ex)
            {
                Logger.Error("Error receiving file", "ClientHandler", ex);
            }
        }

        private void HandleCallSignal(dynamic response)
        {
            var callDto = new CallDto
            {
                Caller = response.Sender?.ToString(),
                Callee = response.Receiver?.ToString(),
                SignalType = response.SignalType?.ToString()
            };

            CallSignalReceived?.Invoke(callDto);
        }

        private void HandleVideoFrame(dynamic response)
        {
            try
            {
                var callDto = new CallDto
                {
                    Caller = response.Sender?.ToString(),
                    VideoFrame = response.VideoFrame != null ? Convert.FromBase64String(response.VideoFrame.ToString()) : null,
                    AudioData = response.AudioData != null ? Convert.FromBase64String(response.AudioData.ToString()) : null
                };

                VideoFrameReceived?.Invoke(callDto);
            }
            catch (Exception ex)
            {
                Logger.Error("Error processing video frame", "ClientHandler", ex);
            }
        }

        private void SendData(string data)
        {
            if (!IsConnected)
            {
                throw new InvalidOperationException("Not connected to server");
            }

            // Add delimiter to mark end of message
            string dataWithDelimiter = data + "\n";
            byte[] buffer = Encoding.UTF8.GetBytes(dataWithDelimiter);
            _stream.Write(buffer, 0, buffer.Length);
            _stream.Flush();
        }
    }
}

