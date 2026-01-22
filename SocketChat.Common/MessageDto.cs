using System;

namespace SocketChat.Common
{
    /// <summary>
    /// Data Transfer Object for encrypted messages
    /// </summary>
    [Serializable]
    public class MessageDto
    {
        public int Id { get; set; }
        public string Sender { get; set; }
        public string Receiver { get; set; }
        
        // Encrypted message content
        public string CipherText { get; set; }
        
        // AES key encrypted with RSA
        public string AESKeyEncrypted { get; set; }
        
        // Initialization Vector for AES
        public string IV { get; set; }
        
        public DateTime Timestamp { get; set; }
        
        // For transmission purposes (not encrypted)
        public string MessageType { get; set; } // "TEXT", "IMAGE", "FILE", "VIDEO_CALL", "CALL_SIGNAL"

        public MessageDto()
        {
            Timestamp = DateTime.Now;
            MessageType = "TEXT";
        }

        public MessageDto(string sender, string receiver, string cipherText, string aesKeyEncrypted, string iv)
        {
            Sender = sender;
            Receiver = receiver;
            CipherText = cipherText;
            AESKeyEncrypted = aesKeyEncrypted;
            IV = iv;
            Timestamp = DateTime.Now;
            MessageType = "TEXT";
        }
    }
}



