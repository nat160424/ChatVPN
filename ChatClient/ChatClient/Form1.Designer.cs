namespace ChatClient
{
    partial class Form1
    {
        private System.ComponentModel.IContainer components = null;

        protected override void Dispose(bool disposing)
        {
            if (disposing && (components != null))
                components.Dispose();

            if (videoSource != null && videoSource.IsRunning)
            {
                videoSource.SignalToStop();
                videoSource.WaitForStop();
            }

            base.Dispose(disposing);
        }

        #region Windows Form Designer generated code

        private void InitializeComponent()
        {
            txtUsername = new TextBox();
            txtPassword = new TextBox();
            btnConnect = new Button();
            lblStatus = new Label();
            txtChat = new RichTextBox();
            txtMessage = new TextBox();
            btnSend = new Button();
            btnSendFile = new Button();
            lblUsername = new Label();
            lblPassword = new Label();
            btnVideoCall = new Button();
            panelVideo = new Panel();
            picVideo = new PictureBox();
            btnDisconnect = new Button();
            panelVideo.SuspendLayout();
            ((System.ComponentModel.ISupportInitialize)picVideo).BeginInit();
            SuspendLayout();
            // 
            // txtUsername
            // 
            txtUsername.BackColor = Color.PaleGreen;
            txtUsername.ForeColor = Color.Black;
            txtUsername.BorderStyle = BorderStyle.FixedSingle;
            txtUsername.Location = new Point(14, 37);
            txtUsername.Name = "txtUsername";
            txtUsername.Size = new Size(159, 27);
            txtUsername.TabIndex = 0;
            // 
            // txtPassword
            // 
            txtPassword.BackColor = Color.PaleGreen;
            txtPassword.ForeColor = Color.Black;
            txtPassword.BorderStyle = BorderStyle.FixedSingle;
            txtPassword.Location = new Point(181, 37);
            txtPassword.Name = "txtPassword";
            txtPassword.PasswordChar = '*';
            txtPassword.Size = new Size(159, 27);
            txtPassword.TabIndex = 1;
            // 
            // btnConnect
            // 
            btnConnect.BackColor = Color.LimeGreen;
            btnConnect.Font = new Font("Segoe UI", 12F, FontStyle.Bold);
            btnConnect.ForeColor = Color.White;
            btnConnect.Location = new Point(347, 16);
            btnConnect.Name = "btnConnect";
            btnConnect.Size = new Size(171, 67);
            btnConnect.TabIndex = 2;
            btnConnect.Text = "Kết nối";
            btnConnect.UseVisualStyleBackColor = false;
            btnConnect.Click += btnConnect_Click;
            // 
            // lblStatus
            // 
            lblStatus.AutoSize = true;
            lblStatus.Font = new Font("Segoe UI", 9F, FontStyle.Bold);
            lblStatus.ForeColor = Color.White;
            lblStatus.Location = new Point(14, 113);
            lblStatus.Name = "lblStatus";
            lblStatus.Size = new Size(123, 20);
            lblStatus.TabIndex = 3;
            lblStatus.Text = "🔴 Chưa kết nối";
            // 
            // txtChat
            // 
            txtChat.BackColor = Color.PaleGreen;
            txtChat.ForeColor = Color.Black;
            txtChat.Font = new Font("Segoe UI", 9F);
            txtChat.Location = new Point(526, 16);
            txtChat.Name = "txtChat";
            txtChat.ReadOnly = true;
            txtChat.Size = new Size(342, 532);
            txtChat.TabIndex = 4;
            txtChat.Text = "";
            txtChat.BorderStyle = BorderStyle.FixedSingle;
            // 
            // txtMessage
            // 
            txtMessage.BackColor = Color.PaleGreen;
            txtMessage.ForeColor = Color.Black;
            txtMessage.BorderStyle = BorderStyle.FixedSingle;
            txtMessage.Location = new Point(14, 147);
            txtMessage.Name = "txtMessage";
            txtMessage.Size = new Size(228, 27);
            txtMessage.TabIndex = 5;
            // 
            // btnSend
            // 
            btnSend.BackColor = Color.LimeGreen;
            btnSend.Font = new Font("Segoe UI", 9F, FontStyle.Bold);
            btnSend.ForeColor = Color.White;
            btnSend.Location = new Point(250, 140);
            btnSend.Name = "btnSend";
            btnSend.Size = new Size(103, 40);
            btnSend.TabIndex = 6;
            btnSend.Text = "Gửi";
            btnSend.UseVisualStyleBackColor = false;
            btnSend.Click += btnSend_Click;
            // 
            // btnSendFile
            // 
            btnSendFile.BackColor = Color.LimeGreen;
            btnSendFile.Font = new Font("Segoe UI", 9F, FontStyle.Bold);
            btnSendFile.ForeColor = Color.White;
            btnSendFile.Location = new Point(359, 140);
            btnSendFile.Name = "btnSendFile";
            btnSendFile.Size = new Size(103, 40);
            btnSendFile.TabIndex = 7;
            btnSendFile.Text = "📁 Gửi file";
            btnSendFile.UseVisualStyleBackColor = false;
            btnSendFile.Click += btnSendFile_Click;
            // 
            // lblUsername
            // 
            lblUsername.AutoSize = true;
            lblUsername.Font = new Font("Segoe UI", 9F, FontStyle.Bold);
            lblUsername.ForeColor = Color.White;
            lblUsername.Location = new Point(14, 13);
            lblUsername.Name = "lblUsername";
            lblUsername.Size = new Size(84, 20);
            lblUsername.TabIndex = 8;
            lblUsername.Text = "Username:";
            // 
            // lblPassword
            // 
            lblPassword.AutoSize = true;
            lblPassword.Font = new Font("Segoe UI", 9F, FontStyle.Bold);
            lblPassword.ForeColor = Color.White;
            lblPassword.Location = new Point(181, 13);
            lblPassword.Name = "lblPassword";
            lblPassword.Size = new Size(80, 20);
            lblPassword.TabIndex = 9;
            lblPassword.Text = "Password:";
            // 
            // btnVideoCall
            // 
            btnVideoCall.BackColor = Color.LimeGreen;
            btnVideoCall.Font = new Font("Segoe UI", 9F, FontStyle.Bold);
            btnVideoCall.ForeColor = Color.White;
            btnVideoCall.Location = new Point(359, 188);
            btnVideoCall.Name = "btnVideoCall";
            btnVideoCall.Size = new Size(103, 40);
            btnVideoCall.TabIndex = 10;
            btnVideoCall.Text = "📹 Video";
            btnVideoCall.UseVisualStyleBackColor = false;
            btnVideoCall.Click += btnVideoCall_Click;
            // 
            // panelVideo
            // 
            panelVideo.BackColor = Color.PaleGreen;
            panelVideo.BorderStyle = BorderStyle.FixedSingle;
            panelVideo.Controls.Add(picVideo);
            panelVideo.Location = new Point(14, 236);
            panelVideo.Name = "panelVideo";
            panelVideo.Size = new Size(448, 312);
            panelVideo.TabIndex = 11;
            // 
            // picVideo
            // 
            picVideo.BackColor = Color.Black;
            picVideo.Dock = DockStyle.Fill;
            picVideo.Location = new Point(0, 0);
            picVideo.Name = "picVideo";
            picVideo.Size = new Size(446, 310);
            picVideo.SizeMode = PictureBoxSizeMode.StretchImage;
            picVideo.TabIndex = 0;
            picVideo.TabStop = false;
            // 
            // btnDisconnect
            // 
            btnDisconnect.BackColor = Color.IndianRed;
            btnDisconnect.Enabled = false;
            btnDisconnect.Font = new Font("Segoe UI", 9F, FontStyle.Bold);
            btnDisconnect.ForeColor = Color.White;
            btnDisconnect.Location = new Point(347, 88);
            btnDisconnect.Name = "btnDisconnect";
            btnDisconnect.Size = new Size(171, 40);
            btnDisconnect.TabIndex = 13;
            btnDisconnect.Text = "Ngắt kết nối";
            btnDisconnect.UseVisualStyleBackColor = false;
           
            // 
            // Form1
            // 
            AutoScaleDimensions = new SizeF(8F, 20F);
            AutoScaleMode = AutoScaleMode.Font;
            BackColor = Color.LightSeaGreen;
            ClientSize = new Size(878, 565);
            Controls.Add(btnDisconnect);
            Controls.Add(panelVideo);
            Controls.Add(btnVideoCall);
            Controls.Add(lblPassword);
            Controls.Add(lblUsername);
            Controls.Add(btnSendFile);
            Controls.Add(btnSend);
            Controls.Add(txtMessage);
            Controls.Add(txtChat);
            Controls.Add(lblStatus);
            Controls.Add(btnConnect);
            Controls.Add(txtPassword);
            Controls.Add(txtUsername);
            FormBorderStyle = FormBorderStyle.FixedSingle;
            MaximizeBox = false;
            Name = "Form1";
            StartPosition = FormStartPosition.CenterScreen;
            Text = "Chat Client - Tiến Trọng Edition";
            panelVideo.ResumeLayout(false);
            ((System.ComponentModel.ISupportInitialize)picVideo).EndInit();
            ResumeLayout(false);
            PerformLayout();
        }

        #endregion

        private System.Windows.Forms.TextBox txtUsername;
        private System.Windows.Forms.TextBox txtPassword;
        private System.Windows.Forms.Button btnConnect;
        private System.Windows.Forms.Label lblStatus;
        private System.Windows.Forms.RichTextBox txtChat;
        private System.Windows.Forms.TextBox txtMessage;
        private System.Windows.Forms.Button btnSend;
        private System.Windows.Forms.Button btnSendFile;
        private System.Windows.Forms.Label lblUsername;
        private System.Windows.Forms.Label lblPassword;
        private System.Windows.Forms.Button btnVideoCall;
        private System.Windows.Forms.Panel panelVideo;
        private System.Windows.Forms.PictureBox picVideo;
        private System.Windows.Forms.Button btnDisconnect;
    }
}