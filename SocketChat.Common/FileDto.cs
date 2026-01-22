using System;

namespace SocketChat.Common
{
    /// <summary>
    /// Data Transfer Object for file transfers
    /// </summary>
    [Serializable]
    public class FileDto
    {
        public int Id { get; set; }
        public string FileName { get; set; }
        public string FilePath { get; set; }
        public long FileSize { get; set; }
        public string Sender { get; set; }
        public string Receiver { get; set; }
        
        // AES key encrypted with RSA for file encryption
        public string AESKeyEncrypted { get; set; }
        
        // File data in chunks (Base64 encoded encrypted data)
        public byte[] FileData { get; set; }
        
        public DateTime UploadTime { get; set; }
        
        // Transfer metadata
        public int ChunkNumber { get; set; }
        public int TotalChunks { get; set; }
        public string FileType { get; set; } // "IMAGE", "DOCUMENT", "VIDEO", etc.

        public FileDto()
        {
            UploadTime = DateTime.Now;
        }

        public FileDto(string fileName, string sender, string receiver, byte[] fileData)
        {
            FileName = fileName;
            Sender = sender;
            Receiver = receiver;
            FileData = fileData;
            FileSize = fileData?.Length ?? 0;
            UploadTime = DateTime.Now;
        }
    }
}



