using System;
using System.IO;
using System.Security.Cryptography;
using System.Text;

namespace ChatCommon
{
    public static class EncryptionHelper
    {
        public static string AES_Encrypt(string text, string key)
        {
            using (Aes aes = Aes.Create())
            {
                aes.Key = Encoding.UTF8.GetBytes(PadKey(key));
                aes.IV = new byte[16];
                aes.Mode = CipherMode.CBC;
                aes.Padding = PaddingMode.PKCS7;

                using (var encryptor = aes.CreateEncryptor())
                {
                    byte[] input = Encoding.UTF8.GetBytes(text);
                    byte[] encrypted = encryptor.TransformFinalBlock(input, 0, input.Length);
                    return Convert.ToBase64String(encrypted);
                }
            }
        }

        public static string AES_Decrypt(string cipherText, string key)
        {
            using (Aes aes = Aes.Create())
            {
                aes.Key = Encoding.UTF8.GetBytes(PadKey(key));
                aes.IV = new byte[16];
                aes.Mode = CipherMode.CBC;
                aes.Padding = PaddingMode.PKCS7;

                using (var decryptor = aes.CreateDecryptor())
                {
                    byte[] input = Convert.FromBase64String(cipherText);
                    byte[] decrypted = decryptor.TransformFinalBlock(input, 0, input.Length);
                    return Encoding.UTF8.GetString(decrypted);
                }
            }
        }

        private static string PadKey(string key)
        {
            if (key.Length > 16) return key.Substring(0, 16);
            return key.PadRight(16, '0');
        }
    }
}
