using System;
using System.IO;
using System.Net.Sockets;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Threading;
using System.Windows.Forms;
using ChatCommon;
using AForge.Video;
using AForge.Video.DirectShow;
using System.Drawing;

namespace ChatClient
{
    public partial class Form1 : Form
    {
        private TcpClient client;
        private NetworkStream stream;
        private Thread receiveThread;
        private volatile bool isReceiving;

        private const string SERVER_HOST = "127.0.0.1";
        private const int SERVER_PORT = 9999;

        private string AES_KEY = null;
        private string username;

        // --- Video Call ---
        private FilterInfoCollection videoDevices;
        private VideoCaptureDevice videoSource;

        public Form1()
        {
            InitializeComponent();
            btnSend.Enabled = false;
            btnSendFile.Enabled = false;
            btnVideoCall.Enabled = false;
            lblStatus.Text = "🔴 Chưa kết nối";
            this.FormClosing += Form1_FormClosing;

            // --- Đồng bộ màu sắc với server ---
            this.BackColor = Color.LightSeaGreen;
            txtChat.BackColor = Color.LightGreen;
            txtChat.ForeColor = Color.Black;
            txtMessage.BackColor = Color.PaleGreen;
            txtMessage.ForeColor = Color.Black;
            txtUsername.BackColor = Color.PaleGreen;
            txtPassword.BackColor = Color.PaleGreen;
            txtUsername.ForeColor = Color.Black;
            txtPassword.ForeColor = Color.Black;
            lblUsername.ForeColor = Color.White;
            lblPassword.ForeColor = Color.White;
            lblStatus.ForeColor = Color.White;

            btnConnect.BackColor = Color.LimeGreen;
            btnConnect.ForeColor = Color.White;
            btnSend.BackColor = Color.LimeGreen;
            btnSend.ForeColor = Color.White;
            btnSendFile.BackColor = Color.LimeGreen;
            btnSendFile.ForeColor = Color.White;
            btnVideoCall.BackColor = Color.LimeGreen;
            btnVideoCall.ForeColor = Color.White;
        }

        // ============================================
        // KẾT NỐI
        // ============================================
        private void btnConnect_Click(object sender, EventArgs e)
        {
            if (client != null && client.Connected)
            {
                Disconnect();
                return;
            }

            username = txtUsername.Text.Trim();
            string password = txtPassword.Text.Trim();

            if (string.IsNullOrEmpty(username) || string.IsNullOrEmpty(password))
            {
                MessageBox.Show("Vui lòng nhập Username và Password.");
                return;
            }

            try
            {
                client = new TcpClient();
                client.Connect(SERVER_HOST, SERVER_PORT);
                stream = client.GetStream();

                // Nhận public key từ server
                byte[] buffer = new byte[4096];
                int bytesRead = stream.Read(buffer, 0, buffer.Length);
                if (bytesRead == 0) throw new Exception("Không nhận được public key từ server.");
                string serverPublicKey = Encoding.UTF8.GetString(buffer, 0, bytesRead);
                AppendMessage("🔑 Nhận public key từ server.");

                AES_KEY = GenerateRandomAesKey(16);
                string encryptedAes = RSAHelper.Encrypt(AES_KEY, serverPublicKey);
                byte[] aesData = Encoding.UTF8.GetBytes(encryptedAes);
                stream.Write(aesData, 0, aesData.Length);
                stream.Flush();

                // Gửi thông tin đăng nhập
                var auth = new AuthDTO { Username = username, Password = password };
                string authJson = JsonSerializer.Serialize(auth);
                string authEncrypted = EncryptionHelper.AES_Encrypt(authJson, AES_KEY);
                byte[] authData = Encoding.UTF8.GetBytes(authEncrypted);
                stream.Write(authData, 0, authData.Length);
                stream.Flush();

                // Nhận phản hồi
                byte[] respBuf = new byte[1024];
                int r = stream.Read(respBuf, 0, respBuf.Length);
                if (r == 0) throw new Exception("Không nhận được phản hồi từ server.");
                string response = Encoding.UTF8.GetString(respBuf, 0, r).Trim();

                if (response == "AUTH_SUCCESS")
                {
                    AppendMessage("✅ Đăng nhập thành công.");
                    btnSend.Enabled = true;
                    btnSendFile.Enabled = true;
                    btnVideoCall.Enabled = true;
                    btnConnect.Text = "Ngắt kết nối";
                    lblStatus.Text = "🟢 Đã kết nối";

                    isReceiving = true;
                    receiveThread = new Thread(ReceiveMessages) { IsBackground = true };
                    receiveThread.Start();
                }
                else
                {
                    AppendMessage("❌ Đăng nhập thất bại.");
                    Disconnect();
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Lỗi kết nối: " + ex.Message);
                Disconnect();
            }
        }

        // Sinh key AES ngẫu nhiên
        private string GenerateRandomAesKey(int length)
        {
            byte[] bytes = new byte[length];
            using (var rng = RandomNumberGenerator.Create())
                rng.GetBytes(bytes);

            // base64 rồi lấy 16 ký tự an toàn
            string b64 = Convert.ToBase64String(bytes);
            if (b64.Length < 16) return b64.PadRight(16, '0');
            return b64.Substring(0, 16);
        }

        // ============================================
        // NHẬN TIN NHẮN / FILE
        // ============================================
        private void ReceiveMessages()
        {
            byte[] buffer = new byte[65536];
            try
            {
                while (isReceiving)
                {
                    int bytesRead = 0;
                    try
                    {
                        bytesRead = stream.Read(buffer, 0, buffer.Length);
                    }
                    catch (IOException)
                    {
                        // network error
                        break;
                    }

                    if (bytesRead == 0) break;

                    string encryptedMsg;
                    try
                    {
                        encryptedMsg = Encoding.UTF8.GetString(buffer, 0, bytesRead);
                    }
                    catch
                    {
                        AppendMessage("⚠️ Lỗi khi đọc dữ liệu từ stream.");
                        continue;
                    }

                    string decrypted = null;
                    try
                    {
                        decrypted = EncryptionHelper.AES_Decrypt(encryptedMsg, AES_KEY);
                    }
                    catch (Exception ex)
                    {
                        // Nếu giải mã thất bại, log debug và skip (hoặc hiển thị raw nếu muốn)
                        AppendMessage($"⚠️ Lỗi giải mã AES: {ex.Message} — dữ liệu thô hiển thị tạm:");
                        AppendMessage(encryptedMsg.Length > 200 ? encryptedMsg.Substring(0, 200) + "..." : encryptedMsg);
                        continue;
                    }

                    if (string.IsNullOrEmpty(decrypted))
                    {
                        AppendMessage("⚠️ Dữ liệu giải mã rỗng.");
                        continue;
                    }

                    // Nếu là file (cú pháp FILE:filename|base64data)
                    if (decrypted.StartsWith("FILE:", StringComparison.Ordinal))
                    {
                        ProcessIncomingFile(decrypted);
                        continue;
                    }

                    // Thông thường: hiển thị tin nhắn
                    AppendMessage(decrypted);
                }
            }
            catch (Exception ex)
            {
                if (isReceiving)
                    AppendMessage("⚠️ Mất kết nối: " + ex.Message);
            }
            finally
            {
                Disconnect();
            }
        }

        // Xử lý payload file dạng "FILE:filename|base64data"
        private void ProcessIncomingFile(string decrypted)
        {
            try
            {
                // Cắt bỏ "FILE:" và tách phần tên và base64
                string payload = decrypted.Substring(5); // bỏ "FILE:"
                int sep = payload.IndexOf('|');
                if (sep <= 0)
                {
                    AppendMessage("⚠️ Định dạng file không hợp lệ (thiếu '|').");
                    return;
                }

                string fileName = payload.Substring(0, sep);
                string base64 = payload.Substring(sep + 1);

                if (string.IsNullOrWhiteSpace(fileName) || string.IsNullOrWhiteSpace(base64))
                {
                    AppendMessage("⚠️ Thông tin file không đầy đủ.");
                    return;
                }

                // Kiểm tra base64 hợp lệ
                byte[] fileBytes;
                try
                {
                    fileBytes = Convert.FromBase64String(base64);
                }
                catch (FormatException)
                {
                    AppendMessage("⚠️ Dữ liệu file không đúng Base64.");
                    return;
                }

                // Lưu file vào Desktop, nếu trùng tên thêm timestamp
                string desktop = Environment.GetFolderPath(Environment.SpecialFolder.Desktop);
                string safeName = MakeFileNameSafe(fileName);
                string savePath = Path.Combine(desktop, safeName);
                if (File.Exists(savePath))
                {
                    string nameOnly = Path.GetFileNameWithoutExtension(safeName);
                    string ext = Path.GetExtension(safeName);
                    savePath = Path.Combine(desktop, $"{nameOnly}_{DateTime.Now:yyyyMMddHHmmss}{ext}");
                }

                File.WriteAllBytes(savePath, fileBytes);
                AppendMessage($"📥 Nhận file: {Path.GetFileName(savePath)} — đã lưu vào Desktop ({savePath}).");
            }
            catch (Exception ex)
            {
                AppendMessage("⚠️ Lỗi xử lý file: " + ex.Message);
            }
        }

        // làm tên file an toàn
        private string MakeFileNameSafe(string name)
        {
            foreach (char c in Path.GetInvalidFileNameChars())
                name = name.Replace(c, '_');
            return name;
        }

        // ============================================
        // GỬI TIN NHẮN
        // ============================================
        private void btnSend_Click(object sender, EventArgs e)
        {
            if (client == null || !client.Connected) return;
            string msg = txtMessage.Text.Trim();
            if (string.IsNullOrEmpty(msg)) return;

            try
            {
                string fullMsg = $"{DateTime.Now:HH:mm:ss} | {username}: {msg}";
                string enc = EncryptionHelper.AES_Encrypt(fullMsg, AES_KEY);
                byte[] data = Encoding.UTF8.GetBytes(enc);
                stream.Write(data, 0, data.Length);
                txtMessage.Clear();
                AppendMessage($"Bạn: {msg}");
            }
            catch (Exception ex)
            {
                AppendMessage("❌ Gửi lỗi: " + ex.Message);
            }
        }

        // ============================================
        // GỬI FILE
        // ============================================
        private void btnSendFile_Click(object sender, EventArgs e)
        {
            if (client == null || !client.Connected)
            {
                MessageBox.Show("Vui lòng kết nối trước!");
                return;
            }

            using (OpenFileDialog ofd = new OpenFileDialog())
            {
                ofd.Title = "Chọn file để gửi";
                ofd.Filter = "All Files (*.*)|*.*"; // Hỗ trợ mọi file
                if (ofd.ShowDialog() == DialogResult.OK)
                {
                    try
                    {
                        byte[] fileBytes = File.ReadAllBytes(ofd.FileName);
                        string fileName = Path.GetFileName(ofd.FileName);
                        string fileData = Convert.ToBase64String(fileBytes);
                        string fileMsg = $"FILE:{fileName}|{fileData}";
                        string encrypted = EncryptionHelper.AES_Encrypt(fileMsg, AES_KEY);
                        byte[] data = Encoding.UTF8.GetBytes(encrypted);
                        stream.Write(data, 0, data.Length);
                        stream.Flush();
                        AppendMessage($"📤 Gửi file: {fileName} - Thành công!");
                    }
                    catch (Exception ex)
                    {
                        AppendMessage($"❌ Lỗi gửi file: {ex.Message}");
                    }
                }
            }
        }

        // ============================================
        // VIDEO CALL (tạm giữ nguyên)
        // ============================================
        private void btnVideoCall_Click(object sender, EventArgs e)
        {
            if (videoSource != null && videoSource.IsRunning)
            {
                EndVideoCall();
                return;
            }

            try
            {
                videoDevices = new FilterInfoCollection(FilterCategory.VideoInputDevice);
                if (videoDevices.Count == 0)
                {
                    MessageBox.Show("Không tìm thấy camera!");
                    return;
                }

                videoSource = new VideoCaptureDevice(videoDevices[0].MonikerString);
                videoSource.NewFrame += new NewFrameEventHandler(Video_NewCall);
                videoSource.Start();
                AppendMessage("📹 Bắt đầu video call...");

                btnVideoCall.Text = "📴 Kết thúc";
                btnVideoCall.BackColor = Color.Red;
                btnVideoCall.ForeColor = Color.White;
            }
            catch (Exception ex)
            {
                AppendMessage("❌ Lỗi camera: " + ex.Message);
            }
        }

        private void EndVideoCall()
        {
            try
            {
                videoSource?.SignalToStop();
                videoSource?.WaitForStop();
                AppendMessage("📴 Đã kết thúc video call.");
            }
            catch { }
            finally
            {
                btnVideoCall.Text = "📹 Video Call";
                btnVideoCall.BackColor = Color.LimeGreen;
                btnVideoCall.ForeColor = Color.White;
            }
        }

        private void Video_NewCall(object sender, NewFrameEventArgs e)
        {
            try
            {
                Bitmap frame = (Bitmap)e.Frame.Clone();
                if (picVideo.InvokeRequired)
                    picVideo.Invoke(new MethodInvoker(() => picVideo.Image = frame));
                else
                    picVideo.Image = frame;
            }
            catch { }
        }

        // ============================================
        // TIỆN ÍCH
        // ============================================
        private void AppendMessage(string msg)
        {
            try
            {
                if (txtChat.InvokeRequired)
                {
                    txtChat.Invoke(new Action(() =>
                    {
                        txtChat.SelectionColor = Color.Black;
                        txtChat.AppendText($"[{DateTime.Now:HH:mm:ss}] {msg}\r\n");
                    }));
                }
                else
                {
                    txtChat.SelectionColor = Color.Black;
                    txtChat.AppendText($"[{DateTime.Now:HH:mm:ss}] {msg}\r\n");
                }
            }
            catch { /* ignore UI errors */ }
        }

        private void Disconnect()
        {
            isReceiving = false;
            try
            {
                stream?.Close();
                client?.Close();
                videoSource?.SignalToStop();
            }
            catch { }

            btnSend.Enabled = false;
            btnSendFile.Enabled = false;
            btnVideoCall.Enabled = false;
            btnConnect.Text = "Kết nối";
            lblStatus.Text = "🔴 Ngắt kết nối";
        }

        private void Form1_FormClosing(object sender, FormClosingEventArgs e)
        {
            EndVideoCall();
            Disconnect();
        }
    }
}
