using System;
using System.Drawing;
using System.Windows.Forms;

namespace SocketChat.Client.UIHelpers
{
    /// <summary>
    /// Helper class for rendering chat messages in RichTextBox
    /// </summary>
    public static class ChatRenderer
    {
        private static readonly Color SentMessageColor = Color.LightBlue;
        private static readonly Color ReceivedMessageColor = Color.LightGreen;
        private static readonly Color SystemMessageColor = Color.LightYellow;
        private static readonly Color TimestampColor = Color.Gray;

        /// <summary>
        /// Append sent message (right-aligned)
        /// </summary>
        public static void AppendSentMessage(RichTextBox rtb, string message, DateTime timestamp)
        {
            AppendMessage(rtb, "You", message, timestamp, SentMessageColor, HorizontalAlignment.Right);
        }

        /// <summary>
        /// Append received message (left-aligned)
        /// </summary>
        public static void AppendReceivedMessage(RichTextBox rtb, string sender, string message, DateTime timestamp)
        {
            AppendMessage(rtb, sender, message, timestamp, ReceivedMessageColor, HorizontalAlignment.Left);
        }

        /// <summary>
        /// Append system message (center-aligned)
        /// </summary>
        public static void AppendSystemMessage(RichTextBox rtb, string message)
        {
            AppendMessage(rtb, "System", message, DateTime.Now, SystemMessageColor, HorizontalAlignment.Center);
        }

        /// <summary>
        /// Append message to RichTextBox
        /// </summary>
        private static void AppendMessage(RichTextBox rtb, string sender, string message, 
            DateTime timestamp, Color backColor, HorizontalAlignment alignment)
        {
            if (rtb.InvokeRequired)
            {
                rtb.Invoke(new Action(() => AppendMessage(rtb, sender, message, timestamp, backColor, alignment)));
                return;
            }

            // Save current position
            int start = rtb.TextLength;

            // Add timestamp
            string timeStr = timestamp.ToString("HH:mm");
            rtb.SelectionStart = rtb.TextLength;
            rtb.SelectionColor = TimestampColor;
            rtb.SelectionFont = new Font(rtb.Font.FontFamily, 8, FontStyle.Italic);
            rtb.AppendText($"[{timeStr}] ");

            // Add sender name
            rtb.SelectionColor = Color.Black;
            rtb.SelectionFont = new Font(rtb.Font.FontFamily, 9, FontStyle.Bold);
            rtb.AppendText($"{sender}:\n");

            // Add message content
            rtb.SelectionColor = Color.Black;
            rtb.SelectionFont = new Font(rtb.Font.FontFamily, 10, FontStyle.Regular);
            rtb.AppendText($"{message}\n");

            // Set background color for entire message block
            int end = rtb.TextLength;
            rtb.Select(start, end - start);
            rtb.SelectionBackColor = backColor;
            rtb.SelectionAlignment = alignment;

            // Add spacing
            rtb.SelectionStart = rtb.TextLength;
            rtb.SelectionBackColor = rtb.BackColor;
            rtb.AppendText("\n");

            // Scroll to bottom
            rtb.SelectionStart = rtb.TextLength;
            rtb.ScrollToCaret();
        }

        /// <summary>
        /// Append file transfer message
        /// </summary>
        public static void AppendFileMessage(RichTextBox rtb, string sender, string fileName, 
            bool isSent, DateTime timestamp)
        {
            Color color = isSent ? SentMessageColor : ReceivedMessageColor;
            HorizontalAlignment alignment = isSent ? HorizontalAlignment.Right : HorizontalAlignment.Left;
            string prefix = isSent ? "You sent" : $"{sender} sent";
            
            AppendMessage(rtb, prefix, $"📎 {fileName}", timestamp, color, alignment);
        }

        /// <summary>
        /// Append image message
        /// </summary>
        public static void AppendImageMessage(RichTextBox rtb, string sender, string fileName, 
            bool isSent, DateTime timestamp)
        {
            Color color = isSent ? SentMessageColor : ReceivedMessageColor;
            HorizontalAlignment alignment = isSent ? HorizontalAlignment.Right : HorizontalAlignment.Left;
            string prefix = isSent ? "You sent" : $"{sender} sent";
            
            AppendMessage(rtb, prefix, $"🖼️ {fileName}", timestamp, color, alignment);
        }

        /// <summary>
        /// Clear all messages
        /// </summary>
        public static void Clear(RichTextBox rtb)
        {
            rtb.Clear();
        }
    }
}



