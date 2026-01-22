using System;
using System.Drawing;
using System.Windows.Forms;
using SocketChat.Common.Utils;
using SocketChat.Server.Core;

namespace SocketChat.Server
{
    public partial class FormServer : Form
    {
        private ServerListener _server;
        private bool _isRunning = false;

        public FormServer()
        {
            InitializeComponent();
            _server = new ServerListener();
            _server.LogMessage += OnServerLog;
            _server.ClientConnected += OnClientConnected;
            _server.ClientDisconnected += OnClientDisconnected;
            _server.UserAuthenticated += OnUserAuthenticated;
        }

        private void FormServer_Load(object sender, EventArgs e)
        {
            txtPort.Text = Config.ServerPort.ToString();
            UpdateUI();
            AppendLog("Server ready to start");
            AppendLog($"Database: {Config.DBConnectionString}");
        }

        private void btnStartServer_Click(object sender, EventArgs e)
        {
            try
            {
                if (!int.TryParse(txtPort.Text, out int port) || port < 1024 || port > 65535)
                {
                    MessageBox.Show("Please enter a valid port number (1024-65535)", 
                        "Invalid Port", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }

                if (_server.Start(port))
                {
                    _isRunning = true;
                    UpdateUI();
                    AppendLog($"✓ Server started successfully on port {port}");
                }
                else
                {
                    MessageBox.Show("Failed to start server. Check logs for details.", 
                        "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error starting server: {ex.Message}", 
                    "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                Logger.Error("Error starting server from UI", "FormServer", ex);
            }
        }

        private void btnStopServer_Click(object sender, EventArgs e)
        {
            try
            {
                _server.Stop();
                _isRunning = false;
                UpdateUI();
                lstClients.Items.Clear();
                AppendLog("✓ Server stopped");
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error stopping server: {ex.Message}", 
                    "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                Logger.Error("Error stopping server from UI", "FormServer", ex);
            }
        }

        private void OnServerLog(string message)
        {
            AppendLog(message);
        }

        private void OnClientConnected(ClientSession session)
        {
            if (InvokeRequired)
            {
                Invoke(new Action<ClientSession>(OnClientConnected), session);
                return;
            }

            UpdateClientsList();
            lblClientCount.Text = $"Clients: {_server.ClientCount}";
        }

        private void OnClientDisconnected(ClientSession session)
        {
            if (InvokeRequired)
            {
                Invoke(new Action<ClientSession>(OnClientDisconnected), session);
                return;
            }

            UpdateClientsList();
            lblClientCount.Text = $"Clients: {_server.ClientCount}";
        }

        private void OnUserAuthenticated(ClientSession session)
        {
            if (InvokeRequired)
            {
                Invoke(new Action<ClientSession>(OnUserAuthenticated), session);
                return;
            }

            // Update clients list when user authenticates (now has username)
            UpdateClientsList();
        }

        private void UpdateClientsList()
        {
            if (InvokeRequired)
            {
                Invoke(new Action(UpdateClientsList));
                return;
            }

            lstClients.Items.Clear();
            var clients = _server.GetConnectedClients();
            foreach (var client in clients)
            {
                lstClients.Items.Add(client);
            }
        }

        private void UpdateUI()
        {
            btnStartServer.Enabled = !_isRunning;
            btnStopServer.Enabled = _isRunning;
            txtPort.Enabled = !_isRunning;
            
            if (_isRunning)
            {
                this.Text = $"SocketChat Server - Running on Port {_server.Port}";
                lblStatus.Text = "Status: Running";
                lblStatus.ForeColor = Color.Green;
            }
            else
            {
                this.Text = "SocketChat Server - Stopped";
                lblStatus.Text = "Status: Stopped";
                lblStatus.ForeColor = Color.Red;
            }
        }

        private void AppendLog(string message)
        {
            if (txtLog.InvokeRequired)
            {
                txtLog.Invoke(new Action<string>(AppendLog), message);
                return;
            }

            txtLog.AppendText(message + Environment.NewLine);
            txtLog.ScrollToCaret();
        }

        private void btnClearLog_Click(object sender, EventArgs e)
        {
            txtLog.Clear();
            AppendLog("Log cleared");
        }

        private void FormServer_FormClosing(object sender, FormClosingEventArgs e)
        {
            if (_isRunning)
            {
                var result = MessageBox.Show(
                    "Server is still running. Do you want to stop it and exit?",
                    "Confirm Exit",
                    MessageBoxButtons.YesNo,
                    MessageBoxIcon.Question);

                if (result == DialogResult.Yes)
                {
                    _server.Stop();
                }
                else
                {
                    e.Cancel = true;
                }
            }
        }

        private void btnCreateTestUser_Click(object sender, EventArgs e)
        {
            try
            {
                var authManager = new AuthManager(new Data.DbAccess());
                
                // Create test users
                bool user1 = authManager.Register("user1", "1234");
                bool user2 = authManager.Register("user2", "1234");
                
                if (user1 || user2)
                {
                    AppendLog("✓ Test users created:");
                    if (user1) AppendLog("  - user1 / 1234");
                    if (user2) AppendLog("  - user2 / 1234");
                    
                    MessageBox.Show("Test users created successfully!\n\nuser1 / 1234\nuser2 / 1234", 
                        "Success", MessageBoxButtons.OK, MessageBoxIcon.Information);
                }
                else
                {
                    AppendLog("Test users already exist or failed to create");
                    MessageBox.Show("Test users may already exist.", 
                        "Info", MessageBoxButtons.OK, MessageBoxIcon.Information);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error creating test users: {ex.Message}", 
                    "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                Logger.Error("Error creating test users", "FormServer", ex);
            }
        }
    }
}

