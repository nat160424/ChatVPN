using System;
using System.IO;

namespace ChatCommon
{
    [Serializable]
    public class FileDTO
    {
        public string FileName { get; set; }
        public string FileBase64 { get; set; }
        public long FileSize { get; set; }
        public string Sender { get; set; }
        public DateTime SentTime { get; set; }

        public static FileDTO FromFile(string filePath, string sender)
        {
            var bytes = File.ReadAllBytes(filePath);
            return new FileDTO
            {
                FileName = Path.GetFileName(filePath),
                FileBase64 = Convert.ToBase64String(bytes),
                FileSize = bytes.Length,
                Sender = sender,
                SentTime = DateTime.Now
            };
        }

        public byte[] GetFileBytes()
        {
            return Convert.FromBase64String(FileBase64);
        }
    }
}