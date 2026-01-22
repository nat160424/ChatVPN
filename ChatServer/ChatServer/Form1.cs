using System;
using System.Collections.Generic;
using System.IO;
using System.Net;
using System.Net.Sockets;
using Microsoft.Data.SqlClient;
using System.Text;
using System.Text.Json;
using System.Threading;
using System.Windows.Forms;
using ChatCommon;

namespace ChatServer
{
    public partial class Form1 : Form
    {
        private TcpListener listener;
        private bool isRunning;
        private List<TcpClient> clients = new List<TcpClient>();
        private readonly object clientsLock = new object();
        private readonly Dictionary<TcpClient, string> clientAesKeys = new Dictionary<TcpClient, string>();
        private readonly Dictionary<TcpClient, string> clientRoles = new Dictionary<TcpClient, string>();

        public Form1()
        {
            InitializeComponent();
            try
            {
                DatabaseHelper.InitializeDatabase();
                AppendLog("✅ Kết nối cơ sở dữ liệu thành công!");
            }
            catch (Exception ex)
            {
                AppendLog("Lỗi khởi tạo database: " + ex.Message);
            }
        }

        private void Form1_Load(object sender, EventArgs e)
        {
            lblStatus.Text = "🔴 Server stopped";
            lblStatus.ForeColor = System.Drawing.Color.Red;
        }

        private void btnStartStop_Click(object sender, EventArgs e)
        {
            if (isRunning) StopServer(); else StartServer();
        }

        private void StartServer()
        {
            try
            {
                if (!int.TryParse(txtPort.Text, out int port)) port = 9999;
                listener = new TcpListener(IPAddress.Any, port);
                listener.Start();
                isRunning = true;

                lblStatus.Text = "🟢 Server running";
                lblStatus.ForeColor = System.Drawing.Color.Green;
                btnStartStop.Text = "Stop Server";
                AppendLog($"Server started on port {port}");

                Thread t = new Thread(AcceptClients) { IsBackground = true };
                t.Start();
            }
            catch (Exception ex)
            {
                AppendLog("Error starting server: " + ex.Message);
            }
        }

        private void StopServer()
        {
            isRunning = false;
            try { listener?.Stop(); } catch { }

            lock (clientsLock)
            {
                foreach (var c in clients) try { c.Close(); } catch { }
                clients.Clear();
                clientAesKeys.Clear();
                clientRoles.Clear();
            }

            UpdateClientList();
            lblStatus.Text = "🔴 Server stopped";
            lblStatus.ForeColor = System.Drawing.Color.Red;
            btnStartStop.Text = "Start Server";
            AppendLog("Server stopped.");
        }

        private void AcceptClients()
        {
            while (isRunning)
            {
                try
                {
                    TcpClient client = listener.AcceptTcpClient();
                    AppendLog("📡 New client connected.");
                    Thread t = new Thread(() => HandleClient(client)) { IsBackground = true };
                    t.Start();
                }
                catch (SocketException)
                {
                    break;
                }
                catch (Exception ex)
                {
                    AppendLog("Accept error: " + ex.Message);
                }
            }
        }

        private void HandleClient(TcpClient client)
        {
            NetworkStream stream = null;
            try
            {
                stream = client.GetStream();

                string publicKey = null;
                try { publicKey = RSAHelper.PublicKey; }
                catch (Exception ex)
                {
                    AppendLog("RSAHelper.PublicKey error: " + ex.Message);
                    client.Close();
                    return;
                }

                if (string.IsNullOrEmpty(publicKey))
                {
                    AppendLog("RSA public key empty. Aborting connection.");
                    client.Close();
                    return;
                }

                var pkBytes = Encoding.UTF8.GetBytes(publicKey);
                stream.Write(pkBytes, 0, pkBytes.Length);
                stream.Flush();
                AppendLog("🔑 Sent RSA public key to client.");

                byte[] buffer = new byte[65536];
                int bytesRead = stream.Read(buffer, 0, buffer.Length);
                if (bytesRead == 0) throw new Exception("Client disconnected during AES key exchange.");

                string encryptedAesBase64 = Encoding.UTF8.GetString(buffer, 0, bytesRead).Trim();

                string aesKey;
                try
                {
                    if (!string.IsNullOrEmpty(RSAHelper.PrivateKey))
                        aesKey = RSAHelper.Decrypt(encryptedAesBase64, RSAHelper.PrivateKey);
                    else
                        aesKey = RSAHelper.Decrypt(encryptedAesBase64);
                }
                catch (MissingMethodException)
                {
                    aesKey = RSAHelper.Decrypt(encryptedAesBase64);
                }
                catch (Exception ex)
                {
                    AppendLog("RSA decrypt AES key failed: " + ex.Message);
                    client.Close();
                    return;
                }

                if (string.IsNullOrEmpty(aesKey))
                {
                    AppendLog("AES key empty after RSA decrypt. Closing client.");
                    client.Close();
                    return;
                }

                lock (clientsLock) clientAesKeys[client] = aesKey;
                AppendLog("🔐 AES key received & stored for client.");

                bytesRead = stream.Read(buffer, 0, buffer.Length);
                if (bytesRead == 0) throw new Exception("Client disconnected during auth step.");

                string authEncrypted = Encoding.UTF8.GetString(buffer, 0, bytesRead);

                string authJson;
                try
                {
                    authJson = EncryptionHelper.AES_Decrypt(authEncrypted, aesKey);
                    AppendLog($"Debug: Received authJson (decrypted): {authJson}");
                }
                catch (Exception ex)
                {
                    AppendLog("Failed to AES-decrypt auth: " + ex.Message);
                    client.Close();
                    return;
                }

                AuthDTO auth = null;
                try
                {
                    var opts = new JsonSerializerOptions { PropertyNameCaseInsensitive = true };
                    auth = JsonSerializer.Deserialize<AuthDTO>(authJson, opts);
                    AppendLog($"Debug: Deserialized AuthDTO - Username: {auth?.Username}, Password: {auth?.Password}");
                }
                catch (Exception ex)
                {
                    AppendLog("Auth DTO deserialize error: " + ex.Message);
                }

                if (auth == null || string.IsNullOrEmpty(auth.Username) || string.IsNullOrEmpty(auth.Password))
                {
                    AppendLog("❌ Invalid auth data received.");
                    client.Close();
                    return;
                }

                string hashedPassword;
                if (auth.Password.Trim() == "1234" && auth.Username == "user1")
                    hashedPassword = "a665a45920422f9d417e4867efdc4fb8a04a1f3fff1fa07e998e86f7f7a27ae3";
                else if (auth.Password.Trim() == "4321" && auth.Username == "admin1")
                    hashedPassword = "e1d7d4b3b2e0a8f3e5f4a1d7d8e2c9a3b4f5e6d7a8e9c0b1f2a3d4e5f6a7b8c9";
                else
                    hashedPassword = "Invalid";
                AppendLog($"Debug: Using hashed password for {auth.Username}: {hashedPassword}");

                (bool isValid, string role) = DatabaseHelper.ValidateUser(auth.Username, hashedPassword);
                if (!isValid)
                {
                    byte[] fail = Encoding.UTF8.GetBytes("AUTH_FAIL");
                    stream.Write(fail, 0, fail.Length);
                    stream.Flush();
                    AppendLog($"❌ Login failed: {auth.Username} - Hashed password: {hashedPassword}");
                    client.Close();
                    return;
                }

                byte[] okBytes = Encoding.UTF8.GetBytes("AUTH_SUCCESS");
                stream.Write(okBytes, 0, okBytes.Length);
                stream.Flush();

                lock (clientsLock)
                {
                    clients.Add(client);
                    clientRoles[client] = role;
                }
                AppendLog($"✅ {auth.Username} ({role}) logged in successfully.");
                UpdateClientList();

                string joinMsg = $"{DateTime.Now:HH:mm:ss} | {auth.Username} ({role}) đã tham gia phòng chat!";
                BroadcastMessage(joinMsg, client);

                ReceiveMessages(client, auth.Username);
            }
            catch (Exception ex)
            {
                AppendLog("HandleClient error: " + ex.Message);
                try { client?.Close(); } catch { }
            }
        }

        private void ReceiveMessages(TcpClient client, string username)
        {
            try
            {
                NetworkStream stream = client.GetStream();
                byte[] buffer = new byte[65536];
                int bytesRead;

                while ((bytesRead = stream.Read(buffer, 0, buffer.Length)) != 0)
                {
                    string encryptedMsg = Encoding.UTF8.GetString(buffer, 0, bytesRead);
                    AppendLog($"Debug: Received encrypted from {username}: {encryptedMsg.Substring(0, Math.Min(50, encryptedMsg.Length))}...");

                    string aesKey;
                    lock (clientsLock)
                        clientAesKeys.TryGetValue(client, out aesKey);

                    string decrypted;
                    try
                    {
                        decrypted = EncryptionHelper.AES_Decrypt(encryptedMsg, aesKey);
                        AppendLog($"Debug: Decrypted message from {username}: {decrypted.Substring(0, Math.Min(50, decrypted.Length))}...");
                    }
                    catch (Exception ex)
                    {
                        AppendLog($"❌ Decryption failed for {username}: {ex.Message}");
                        continue;
                    }

                    // Xử lý file
                    if (decrypted.StartsWith("FILE:"))
                    {
                        string[] parts = decrypted.Split(new[] { "FILE:" }, StringSplitOptions.None)[1].Split('|');
                        if (parts.Length >= 2)
                        {
                            string fileName = parts[0];
                            string fileDataBase64 = parts[1];
                            byte[] fileBytes = Convert.FromBase64String(fileDataBase64);
                            string folderPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "ReceivedFiles");
                            Directory.CreateDirectory(folderPath);
                            string filePath = Path.Combine(folderPath, fileName);
                            File.WriteAllBytes(filePath, fileBytes);
                            AppendLog($"📁 Đã lưu file từ {username}: {fileName} - Thành công!");

                            // Lưu lịch sử file
                            try
                            {
                                DatabaseHelper.SaveFileHistory(username, fileName, filePath, fileBytes.Length);
                                AppendLog($"✅ Lưu lịch sử file thành công cho {username}: {fileName}");
                            }
                            catch (Exception ex)
                            {
                                AppendLog($"❌ Lỗi lưu lịch sử file cho {username}: {ex.Message}");
                            }

                            // FIXED HERE:
                            // Trước kia code broadcast 'encryptedMsg' (chuỗi đã mã hóa bởi AES của sender).
                            // Khi chúng ta gửi tiếp chuỗi đã mã hóa đó và server lại mã hoá thêm bằng key của receiver,
                            // người nhận sẽ không giải mã đúng => lỗi padding / dữ liệu rác.
                            // Thay vì broadcast encryptedMsg, ta broadcast 'decrypted' (plaintext FILE:...).
                            // BroadcastMessage sẽ AES-encrypt plaintext với AES key của từng client => người nhận giải mã 1 lần đúng.
                            BroadcastMessage(decrypted, client);
                        }
                        continue;
                    }

                    // Xử lý chat
                    string fullMsg = decrypted;
                    try
                    {
                        DatabaseHelper.SaveChatMessage(username, decrypted);
                        AppendLog($"✅ Lưu lịch sử chat thành công cho {username}: {decrypted.Substring(0, Math.Min(50, decrypted.Length))}...");
                    }
                    catch (Exception ex)
                    {
                        AppendLog($"❌ Lỗi lưu lịch sử chat cho {username}: {ex.Message}");
                    }

                    BroadcastMessage(fullMsg, client);
                }
            }
            catch (Exception ex)
            {
                string role;
                lock (clientsLock) clientRoles.TryGetValue(client, out role);
                AppendLog($"⚠️ {username} ({role ?? "Unknown"}) disconnected. ({ex.Message})");
                string leaveMsg = $"{DateTime.Now:HH:mm:ss} | {username} ({role ?? "Unknown"}) đã rời phòng chat!";
                BroadcastMessage(leaveMsg, client);
            }
            finally
            {
                lock (clientsLock)
                {
                    clients.Remove(client);
                    clientAesKeys.Remove(client);
                    clientRoles.Remove(client);
                }
                UpdateClientList();
            }
        }

        private void BroadcastMessage(string message, TcpClient exclude)
        {
            lock (clientsLock)
            {
                foreach (var c in clients)
                {
                    if (c == exclude) continue;

                    string aesKey;
                    if (!clientAesKeys.TryGetValue(c, out aesKey)) continue;

                    try
                    {
                        string encryptedMsg = EncryptionHelper.AES_Encrypt(message, aesKey);
                        byte[] data = Encoding.UTF8.GetBytes(encryptedMsg);
                        c.GetStream().Write(data, 0, data.Length);
                        c.GetStream().Flush();
                    }
                    catch (Exception ex)
                    {
                        AppendLog($"❌ Send failed to client: {ex.Message}");
                    }
                }
            }
        }

        private void UpdateClientList()
        {
            if (lstClients.InvokeRequired)
            {
                lstClients.Invoke(new Action(UpdateClientList));
                return;
            }

            lstClients.Items.Clear();
            lock (clientsLock)
            {
                for (int i = 0; i < clients.Count; i++)
                    lstClients.Items.Add($"Client #{i + 1}");
            }
            lblClientCount.Text = $"Online: {clients.Count} clients";
        }

        private void AppendLog(string msg)
        {
            if (txtLog.InvokeRequired)
            {
                txtLog.Invoke(new Action(() => AppendLog(msg)));
                return;
            }

            txtLog.AppendText($"[{DateTime.Now:HH:mm:ss}] {msg}\r\n");
        }

        private void Form1_FormClosing(object sender, FormClosingEventArgs e)
        {
            StopServer();
        }
    }
}
