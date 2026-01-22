using System;
using System.Drawing;
using System.IO;
using System.Windows.Forms;
using SocketChat.Client.Core;
using SocketChat.Client.UIHelpers;
using SocketChat.Common;
using SocketChat.Common.Utils;

namespace SocketChat.Client
{
    public partial class FormClient : Form
    {
        private ClientHandler _client;
        private FileTransfer _fileTransfer;
        private VideoHandler _videoHandler;
        private string _currentReceiver;
        private string _receiverPublicKey; // Should be retrieved from server
        private System.Collections.Generic.List<MessageDto> _allMessages = new System.Collections.Generic.List<MessageDto>();

        public FormClient()
        {
            InitializeComponent();
            _client = new ClientHandler();
            _fileTransfer = new FileTransfer(_client);
            _videoHandler = new VideoHandler(_client);

            // Wire up events
            _client.AuthenticationResponse += OnAuthenticationResponse;
            _client.RegistrationResponse += OnRegistrationResponse;
            _client.MessageReceived += OnMessageReceived;
            _client.CallSignalReceived += OnCallSignalReceived;
            _client.Disconnected += OnDisconnected;
            
            _fileTransfer.FileReceived += OnFileReceived;
            
            _videoHandler.LocalVideoFrameReceived += OnLocalVideoFrame;
            _videoHandler.RemoteVideoFrameReceived += OnRemoteVideoFrame;
        }

        private void FormClient_Load(object sender, EventArgs e)
        {
            txtServerIP.Text = Config.ServerIP;
            txtServerPort.Text = Config.ServerPort.ToString();
            cboQuickLogin.SelectedIndex = 0;
            
            UpdateUIState(UIState.Disconnected);
            AppendSystemMessage("Welcome to SocketChat! Please connect and login.");
        }

        private void cboQuickLogin_SelectedIndexChanged(object sender, EventArgs e)
        {
            switch (cboQuickLogin.SelectedIndex)
            {
                case 1: // user1 / 1234
                    txtUsername.Text = "user1";
                    txtPassword.Text = "1234";
                    break;
                case 2: // user2 / 1234
                    txtUsername.Text = "user2";
                    txtPassword.Text = "1234";
                    break;
                default:
                    txtUsername.Clear();
                    txtPassword.Clear();
                    break;
            }
        }

        #region Connection Management

        private void btnConnect_Click(object sender, EventArgs e)
        {
            try
            {
                string serverIP = txtServerIP.Text;
                if (!int.TryParse(txtServerPort.Text, out int port))
                {
                    MessageBox.Show("Invalid port number", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                    return;
                }

                AppendSystemMessage($"Connecting to {serverIP}:{port}...");
                
                if (_client.Connect(serverIP, port))
                {
                    AppendSystemMessage("✓ Connected to server");
                    UpdateUIState(UIState.Connected);
                }
                else
                {
                    MessageBox.Show("Failed to connect to server", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Connection error: {ex.Message}", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                Logger.Error("Connection error", "FormClient", ex);
            }
        }

        private void btnDisconnect_Click(object sender, EventArgs e)
        {
            _client.Disconnect();
            UpdateUIState(UIState.Disconnected);
            AppendSystemMessage("Disconnected from server");
        }

        private void OnDisconnected()
        {
            if (InvokeRequired)
            {
                Invoke(new Action(OnDisconnected));
                return;
            }

            UpdateUIState(UIState.Disconnected);
            AppendSystemMessage("Connection lost");
            MessageBox.Show("Disconnected from server", "Info", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }

        #endregion

        #region Authentication

        private void btnLogin_Click(object sender, EventArgs e)
        {
            string username = txtUsername.Text.Trim();
            string password = txtPassword.Text;

            if (string.IsNullOrEmpty(username) || string.IsNullOrEmpty(password))
            {
                MessageBox.Show("Please enter username and password", "Validation", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            AppendSystemMessage($"Authenticating as {username}...");
            _client.Authenticate(username, password);
        }

        private void btnRegister_Click(object sender, EventArgs e)
        {
            string username = txtUsername.Text.Trim();
            string password = txtPassword.Text;

            if (string.IsNullOrEmpty(username) || string.IsNullOrEmpty(password))
            {
                MessageBox.Show("Please enter username and password", "Validation", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            if (username.Length < 3 || password.Length < 4)
            {
                MessageBox.Show("Username must be at least 3 characters and password at least 4 characters", 
                    "Validation", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            AppendSystemMessage($"Registering user {username}...");
            _client.Register(username, password);
        }

        private void OnAuthenticationResponse(bool success, string message)
        {
            if (InvokeRequired)
            {
                Invoke(new Action<bool, string>(OnAuthenticationResponse), success, message);
                return;
            }

            if (success)
            {
                AppendSystemMessage($"✓ Logged in as {_client.Username}");
                UpdateUIState(UIState.Authenticated);
                this.Text = $"SocketChat Client - {_client.Username}";
            }
            else
            {
                AppendSystemMessage($"✗ Login failed: {message}");
                MessageBox.Show(message, "Login Failed", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }

        private void OnRegistrationResponse(bool success, string message)
        {
            if (InvokeRequired)
            {
                Invoke(new Action<bool, string>(OnRegistrationResponse), success, message);
                return;
            }

            if (success)
            {
                AppendSystemMessage($"✓ Registration successful! You can now login.");
                MessageBox.Show("Registration successful! Please login.", "Success", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            else
            {
                AppendSystemMessage($"✗ Registration failed: {message}");
                MessageBox.Show(message, "Registration Failed", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }

        #endregion

        #region Messaging

        private void btnSendMessage_Click(object sender, EventArgs e)
        {
            SendMessage();
        }

        private void txtMessageInput_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Enter && !e.Shift)
            {
                e.SuppressKeyPress = true;
                SendMessage();
            }
        }

        private void SendMessage()
        {
            string message = txtMessageInput.Text.Trim();
            if (string.IsNullOrEmpty(message))
                return;

            try
            {
                string receiver = txtReceiver.Text.Trim();
                
                if (string.IsNullOrEmpty(receiver))
                {
                    // BROADCAST MESSAGE - Send to all users
                    _receiverPublicKey = _receiverPublicKey ?? _client.PublicKey;
                    _client.SendMessage("", message, _receiverPublicKey); // Empty receiver = broadcast
                    AppendSystemMessage($"[Broadcast] {message}");
                }
                else
                {
                    // PRIVATE MESSAGE - Send to specific user
                    _receiverPublicKey = _receiverPublicKey ?? _client.PublicKey;
                    _client.SendMessage(receiver, message, _receiverPublicKey);
                    ChatRenderer.AppendSentMessage(rtbChat, message, DateTime.Now);
                }
                
                txtMessageInput.Clear();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error sending message: {ex.Message}", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                Logger.Error("Error sending message", "FormClient", ex);
            }
        }

        private void OnMessageReceived(MessageDto message)
        {
            if (InvokeRequired)
            {
                Invoke(new Action<MessageDto>(OnMessageReceived), message);
                return;
            }

            // Store message in history
            _allMessages.Add(message);

            // Check if this is a broadcast message
            bool isBroadcast = string.IsNullOrEmpty(message.Receiver);

            // Display message only if it matches current filter
            string currentFilter = txtReceiver.Text.Trim().ToLower();
            bool shouldDisplay = false;

            if (isBroadcast)
            {
                // BROADCAST MESSAGE - Always show to everyone
                shouldDisplay = true;
            }
            else if (string.IsNullOrEmpty(currentFilter))
            {
                // No filter - show all messages (broadcast + private)
                shouldDisplay = true;
            }
            else
            {
                // Filter by receiver - show only messages between me and specified user
                if (message.Sender == _client.Username && message.Receiver.ToLower() == currentFilter)
                {
                    // Message sent by me to the filtered user
                    shouldDisplay = true;
                }
                else if (message.Sender.ToLower() == currentFilter && message.Receiver == _client.Username)
                {
                    // Message received from the filtered user
                    shouldDisplay = true;
                }
            }

            if (shouldDisplay)
            {
                // Display message based on type
                if (isBroadcast)
                {
                    // Broadcast message - show with [Broadcast] prefix
                    string broadcastMsg = $"[Broadcast] {message.CipherText}";
                    ChatRenderer.AppendReceivedMessage(rtbChat, message.Sender, broadcastMsg, message.Timestamp);
                }
                else if (message.Sender == _client.Username)
                {
                    // Private message sent by me
                    ChatRenderer.AppendSentMessage(rtbChat, message.CipherText, message.Timestamp);
                }
                else
                {
                    // Private message received from someone
                    ChatRenderer.AppendReceivedMessage(rtbChat, message.Sender, message.CipherText, message.Timestamp);
                }
            }

            // Auto-fill receiver for private messages (not for broadcast)
            if (!isBroadcast && string.IsNullOrEmpty(txtReceiver.Text))
            {
                if (message.Sender == _client.Username && !string.IsNullOrEmpty(message.Receiver))
                {
                    txtReceiver.Text = message.Receiver;
                    _currentReceiver = message.Receiver;
                }
                else if (message.Sender != _client.Username)
                {
                    txtReceiver.Text = message.Sender;
                    _currentReceiver = message.Sender;
                }
            }
        }

        private void txtReceiver_TextChanged(object sender, EventArgs e)
        {
            _currentReceiver = txtReceiver.Text.Trim();
            RefreshChatDisplay();
        }

        private void RefreshChatDisplay()
        {
            // Clear and redisplay messages based on current filter
            rtbChat.Clear();

            string currentFilter = txtReceiver.Text.Trim().ToLower();

            foreach (var message in _allMessages)
            {
                bool isBroadcast = string.IsNullOrEmpty(message.Receiver);
                bool shouldDisplay = false;

                if (isBroadcast)
                {
                    // BROADCAST - Always show
                    shouldDisplay = true;
                }
                else if (string.IsNullOrEmpty(currentFilter))
                {
                    // No filter - show all messages
                    shouldDisplay = true;
                }
                else
                {
                    // Filter by receiver - show only messages between me and specified user
                    if (message.Sender == _client.Username && message.Receiver.ToLower() == currentFilter)
                    {
                        shouldDisplay = true;
                    }
                    else if (message.Sender.ToLower() == currentFilter && message.Receiver == _client.Username)
                    {
                        shouldDisplay = true;
                    }
                }

                if (shouldDisplay)
                {
                    if (isBroadcast)
                    {
                        // Broadcast message
                        string broadcastMsg = $"[Broadcast] {message.CipherText}";
                        ChatRenderer.AppendReceivedMessage(rtbChat, message.Sender, broadcastMsg, message.Timestamp);
                    }
                    else if (message.Sender == _client.Username)
                    {
                        // Private message sent by me
                        ChatRenderer.AppendSentMessage(rtbChat, message.CipherText, message.Timestamp);
                    }
                    else
                    {
                        // Private message received
                        ChatRenderer.AppendReceivedMessage(rtbChat, message.Sender, message.CipherText, message.Timestamp);
                    }
                }
            }
        }

        #endregion

        #region File Transfer

        private void btnSendFile_Click(object sender, EventArgs e)
        {
            if (string.IsNullOrEmpty(_currentReceiver))
            {
                MessageBox.Show("Please enter a receiver username", "Validation", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            using (var openFileDialog = new OpenFileDialog())
            {
                openFileDialog.Title = "Select file to send";
                openFileDialog.Filter = "All files (*.*)|*.*";
                
                if (openFileDialog.ShowDialog() == DialogResult.OK)
                {
                    try
                    {
                        _receiverPublicKey = _receiverPublicKey ?? _client.PublicKey;
                        _fileTransfer.SendFile(_currentReceiver, openFileDialog.FileName, _receiverPublicKey);
                        
                        string fileName = Path.GetFileName(openFileDialog.FileName);
                        ChatRenderer.AppendFileMessage(rtbChat, _client.Username, fileName, true, DateTime.Now);
                        AppendSystemMessage($"File sent: {fileName}");
                    }
                    catch (Exception ex)
                    {
                        MessageBox.Show($"Error sending file: {ex.Message}", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                    }
                }
            }
        }

        private void OnFileReceived(string fileName, string filePath)
        {
            try
            {
                if (InvokeRequired)
                {
                    Invoke(new Action<string, string>(OnFileReceived), fileName, filePath);
                    return;
                }

                // Log for debugging
                Logger.Info($"OnFileReceived called: {fileName} → {filePath}", "FormClient");
                
                // Check if file actually exists
                if (!System.IO.File.Exists(filePath))
                {
                    AppendSystemMessage($"⚠️ WARNING: File not found at {filePath}");
                    Logger.Warning($"File not found: {filePath}", "FormClient");
                    return;
                }

                // Check if file is an image
                string ext = Path.GetExtension(fileName).ToLower();
                bool isImage = (ext == ".jpg" || ext == ".jpeg" || ext == ".png" || ext == ".gif" || ext == ".bmp");

                if (isImage)
                {
                    // HIỂN THỊ ẢNH TRONG CHAT
                    try
                    {
                        // Get sender name from filename (format: sender_filename)
                        string sender = Path.GetFileNameWithoutExtension(fileName).Split('_')[0];
                        
                        // Add header text
                        rtbChat.SelectionStart = rtbChat.TextLength;
                        rtbChat.SelectionLength = 0;
                        rtbChat.SelectionColor = Color.Gray;
                        rtbChat.SelectionAlignment = HorizontalAlignment.Left;
                        rtbChat.AppendText($"📷 Image from {sender} [{DateTime.Now:HH:mm}]:\n");
                        
                        // Load and resize image
                        Image img = Image.FromFile(filePath);
                        int maxSize = 300;
                        Image displayImg = img;
                        
                        if (img.Width > maxSize || img.Height > maxSize)
                        {
                            double ratio = Math.Min((double)maxSize / img.Width, (double)maxSize / img.Height);
                            int newWidth = (int)(img.Width * ratio);
                            int newHeight = (int)(img.Height * ratio);
                            displayImg = new Bitmap(img, newWidth, newHeight);
                        }

                        // Insert image using Clipboard
                        Clipboard.SetDataObject(displayImg, true);
                        rtbChat.SelectionStart = rtbChat.TextLength;
                        rtbChat.Paste();
                        
                        // Add footer
                        rtbChat.SelectionStart = rtbChat.TextLength;
                        rtbChat.SelectionColor = Color.Blue;
                        rtbChat.AppendText($"\n📁 Saved to: {filePath}\n\n");
                        rtbChat.SelectionColor = rtbChat.ForeColor; // Reset color
                        
                        rtbChat.ScrollToCaret();

                        Logger.Info($"Image displayed in chat: {fileName}", "FormClient");
                    }
                    catch (Exception ex)
                    {
                        AppendSystemMessage($"📷 Image received: {fileName}\n💾 Saved to: {filePath}\n⚠️ (Cannot display: {ex.Message})");
                        Logger.Error("Cannot display image in chat", "FormClient", ex);
                    }
                }
                else
                {
                    // FILE KHÁC (không phải ảnh) - Hiện system message
                    AppendSystemMessage($"📎 File received: {fileName}\nSaved to: {filePath}");
                    
                    // Show popup
                    var result = MessageBox.Show(
                        $"📎 File received: {fileName}\n" +
                        $"📁 Saved to: {filePath}\n\n" +
                        $"Open file?",
                        "File Received",
                        MessageBoxButtons.YesNo,
                        MessageBoxIcon.Information);
                    
                    if (result == DialogResult.Yes)
                    {
                        try
                        {
                            System.Diagnostics.Process.Start(filePath);
                        }
                        catch (Exception ex)
                        {
                            MessageBox.Show($"Cannot open file: {ex.Message}", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                AppendSystemMessage($"❌ ERROR receiving file: {ex.Message}");
                Logger.Error($"OnFileReceived error: {fileName}", "FormClient", ex);
            }
        }

        #endregion

        #region Video Call

        private void btnStartCamera_Click(object sender, EventArgs e)
        {
            if (!_videoHandler.IsVideoRunning)
            {
                if (_videoHandler.StartCamera())
                {
                    btnStartCamera.Text = "Stop Camera";
                    AppendSystemMessage("Camera started");
                }
                else
                {
                    MessageBox.Show("Failed to start camera. Please check if a webcam is connected.", 
                        "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            }
            else
            {
                _videoHandler.StopCamera();
                btnStartCamera.Text = "Start Camera";
                pictureBox1.Image = null;
                AppendSystemMessage("Camera stopped");
            }
        }

        private void btnCallVideo_Click(object sender, EventArgs e)
        {
            if (string.IsNullOrEmpty(_currentReceiver))
            {
                MessageBox.Show("Please enter a receiver username", "Validation", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            if (!_videoHandler.IsCallActive)
            {
                _videoHandler.StartCall(_currentReceiver);
                btnCallVideo.Text = "End Call";
                AppendSystemMessage($"Calling {_currentReceiver}...");
            }
            else
            {
                _videoHandler.EndCall();
                btnCallVideo.Text = "Call Video";
                pictureBox2.Image = null;
                AppendSystemMessage("Call ended");
            }
        }

        private void OnLocalVideoFrame(Bitmap frame)
        {
            if (pictureBox1.InvokeRequired)
            {
                pictureBox1.Invoke(new Action<Bitmap>(OnLocalVideoFrame), frame);
                return;
            }

            pictureBox1.Image?.Dispose();
            pictureBox1.Image = new Bitmap(frame, pictureBox1.Size);
        }

        private void OnRemoteVideoFrame(Bitmap frame)
        {
            if (pictureBox2.InvokeRequired)
            {
                pictureBox2.Invoke(new Action<Bitmap>(OnRemoteVideoFrame), frame);
                return;
            }

            pictureBox2.Image?.Dispose();
            pictureBox2.Image = new Bitmap(frame, pictureBox2.Size);
        }

        private void OnCallSignalReceived(CallDto call)
        {
            if (InvokeRequired)
            {
                Invoke(new Action<CallDto>(OnCallSignalReceived), call);
                return;
            }

            switch (call.SignalType)
            {
                case "CALL_REQUEST":
                    var result = MessageBox.Show($"{call.Caller} is calling you. Accept video call?", 
                        "Incoming Call", MessageBoxButtons.YesNo, MessageBoxIcon.Question);
                    
                    if (result == DialogResult.Yes)
                    {
                        _currentReceiver = call.Caller;
                        txtReceiver.Text = call.Caller;
                        
                        // Start camera first if not running
                        if (!_videoHandler.IsVideoRunning)
                        {
                            AppendSystemMessage("Starting camera...");
                            if (_videoHandler.StartCamera())
                            {
                                btnStartCamera.Text = "Stop Camera";
                                AppendSystemMessage("Camera started successfully");
                            }
                            else
                            {
                                AppendSystemMessage("ERROR: Failed to start camera!");
                            }
                        }
                        
                        _videoHandler.AcceptCall(call.Caller);
                        btnCallVideo.Text = "End Call";
                        AppendSystemMessage($"Call accepted from {call.Caller}");
                    }
                    else
                    {
                        _videoHandler.RejectCall(call.Caller);
                        AppendSystemMessage($"Call rejected from {call.Caller}");
                    }
                    break;

                case "CALL_ACCEPT":
                    AppendSystemMessage($"{call.Caller} accepted your call");
                    break;

                case "CALL_REJECT":
                    AppendSystemMessage($"{call.Caller} rejected your call");
                    btnCallVideo.Text = "Call Video";
                    break;

                case "CALL_END":
                    AppendSystemMessage($"{call.Caller} ended the call");
                    _videoHandler.EndCall();
                    btnCallVideo.Text = "Call Video";
                    pictureBox2.Image = null;
                    break;
            }
        }

        #endregion

        #region UI Management

        private enum UIState
        {
            Disconnected,
            Connected,
            Authenticated
        }

        private void UpdateUIState(UIState state)
        {
            switch (state)
            {
                case UIState.Disconnected:
                    grpConnection.Enabled = true;
                    grpAuth.Enabled = false;
                    grpChat.Enabled = false;
                    grpVideo.Enabled = false;
                    btnDisconnect.Enabled = false;
                    break;

                case UIState.Connected:
                    grpConnection.Enabled = true;
                    grpAuth.Enabled = true;
                    grpChat.Enabled = false;
                    grpVideo.Enabled = false;
                    btnDisconnect.Enabled = true;
                    break;

                case UIState.Authenticated:
                    grpConnection.Enabled = true;
                    grpAuth.Enabled = false;
                    grpChat.Enabled = true;
                    grpVideo.Enabled = true;
                    btnDisconnect.Enabled = true;
                    break;
            }
        }

        private void AppendSystemMessage(string message)
        {
            ChatRenderer.AppendSystemMessage(rtbChat, message);
        }

        #endregion

        private void FormClient_FormClosing(object sender, FormClosingEventArgs e)
        {
            if (_videoHandler.IsCallActive)
            {
                _videoHandler.EndCall();
            }

            if (_videoHandler.IsVideoRunning)
            {
                _videoHandler.StopCamera();
            }

            _videoHandler?.Dispose();
            _client?.Disconnect();
        }
    }
}

