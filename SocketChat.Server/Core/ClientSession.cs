using System;
using System.Net.Sockets;
using System.Threading;
using SocketChat.Common;
using SocketChat.Common.Utils;

namespace SocketChat.Server.Core
{
    /// <summary>
    /// Manages individual client session
    /// </summary>
    public class ClientSession
    {
        public string Username { get; set; }
        public TcpClient Client { get; private set; }
        public NetworkStream Stream { get; private set; }
        public bool IsAuthenticated { get; set; }
        public DateTime ConnectedAt { get; private set; }
        public string PublicKey { get; set; }
        
        private Thread _receiveThread;
        private bool _isActive;
        
        public event Action<ClientSession, string> DataReceived;
        public event Action<ClientSession> Disconnected;

        public ClientSession(TcpClient client)
        {
            Client = client;
            Stream = client.GetStream();
            ConnectedAt = DateTime.Now;
            IsAuthenticated = false;
            _isActive = true;
        }

        /// <summary>
        /// Start listening for data from client
        /// </summary>
        public void StartListening()
        {
            _receiveThread = new Thread(ReceiveData);
            _receiveThread.IsBackground = true;
            _receiveThread.Start();
        }

        /// <summary>
        /// Receive data from client
        /// </summary>
        private void ReceiveData()
        {
            byte[] buffer = new byte[Config.BufferSize];
            System.Text.StringBuilder messageBuffer = new System.Text.StringBuilder();
            
            try
            {
                while (_isActive && Client.Connected)
                {
                    int bytesRead = Stream.Read(buffer, 0, buffer.Length);
                    if (bytesRead == 0)
                    {
                        break; // Connection closed
                    }

                    string chunk = System.Text.Encoding.UTF8.GetString(buffer, 0, bytesRead);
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
                            DataReceived?.Invoke(this, completeMessage);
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
                Logger.Error($"Error receiving data from {Username ?? "unknown"}", "ClientSession", ex);
            }
            finally
            {
                Close();
            }
        }

        /// <summary>
        /// Send data to client
        /// </summary>
        public bool SendData(string data)
        {
            try
            {
                if (Client?.Connected == true && Stream != null)
                {
                    // Add delimiter to mark end of message
                    string dataWithDelimiter = data + "\n";
                    byte[] buffer = System.Text.Encoding.UTF8.GetBytes(dataWithDelimiter);
                    Stream.Write(buffer, 0, buffer.Length);
                    Stream.Flush();
                    return true;
                }
                return false;
            }
            catch (Exception ex)
            {
                Logger.Error($"Error sending data to {Username ?? "unknown"}", "ClientSession", ex);
                return false;
            }
        }

        /// <summary>
        /// Send byte array to client (for files/images)
        /// </summary>
        public bool SendBytes(byte[] data)
        {
            try
            {
                if (Client?.Connected == true && Stream != null)
                {
                    Stream.Write(data, 0, data.Length);
                    Stream.Flush();
                    return true;
                }
                return false;
            }
            catch (Exception ex)
            {
                Logger.Error($"Error sending bytes to {Username ?? "unknown"}", "ClientSession", ex);
                return false;
            }
        }

        /// <summary>
        /// Close the session
        /// </summary>
        public void Close()
        {
            try
            {
                _isActive = false;
                
                Stream?.Close();
                Client?.Close();
                
                Disconnected?.Invoke(this);
                Logger.Info($"Client session closed: {Username ?? "unknown"}", "ClientSession");
            }
            catch (Exception ex)
            {
                Logger.Error($"Error closing client session: {Username ?? "unknown"}", "ClientSession", ex);
            }
        }

        public override string ToString()
        {
            return $"{Username ?? "Not authenticated"} - {Client?.Client?.RemoteEndPoint}";
        }
    }
}

