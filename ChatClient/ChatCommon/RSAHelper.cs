using System;
using System.Security.Cryptography;
using System.Text;

namespace ChatCommon
{
    /// <summary>
    /// Lớp hỗ trợ mã hoá RSA: tạo, lưu cặp khoá RSA (Public/Private)
    /// Dùng để mã hoá AES key và xác thực client-server.
    /// </summary>
    public static class RSAHelper
    {
        private static readonly string _publicKeyBase64;
        private static readonly string _privateKeyBase64;

        // ⚙️ Khi class được load, tự động tạo cặp khóa RSA 2048-bit
        static RSAHelper()
        {
            using (RSA rsa = RSA.Create(2048))
            {
                // Xuất public & private key (PKCS#1)
                var pub = rsa.ExportRSAPublicKey();     // byte[]
                var priv = rsa.ExportRSAPrivateKey();   // byte[]

                _publicKeyBase64 = Convert.ToBase64String(pub);
                _privateKeyBase64 = Convert.ToBase64String(priv);
            }
        }

        /// <summary>
        /// Public key (Base64) - dùng gửi cho Client.
        /// </summary>
        public static string PublicKey => _publicKeyBase64;

        /// <summary>
        /// Private key (Base64) - giữ bí mật ở Server để giải mã AES key.
        /// </summary>
        public static string PrivateKey => _privateKeyBase64;

        /// <summary>
        /// Mã hoá chuỗi bằng public key (Base64). Trả về Base64 ciphertext.
        /// </summary>
        public static string Encrypt(string plainText, string publicKeyBase64)
        {
            if (plainText == null) return null;
            byte[] pubBytes = Convert.FromBase64String(publicKeyBase64);

            using (RSA rsa = RSA.Create())
            {
                rsa.ImportRSAPublicKey(pubBytes, out _);
                byte[] cipher = rsa.Encrypt(Encoding.UTF8.GetBytes(plainText), RSAEncryptionPadding.OaepSHA256);
                return Convert.ToBase64String(cipher);
            }
        }

        /// <summary>
        /// Giải mã ciphertext (Base64) bằng private key (Base64). Trả về plaintext.
        /// </summary>
        public static string Decrypt(string cipherBase64, string privateKeyBase64)
        {
            if (cipherBase64 == null) return null;
            byte[] privBytes = Convert.FromBase64String(privateKeyBase64);

            using (RSA rsa = RSA.Create())
            {
                rsa.ImportRSAPrivateKey(privBytes, out _);
                byte[] cipherBytes = Convert.FromBase64String(cipherBase64);
                byte[] plain = rsa.Decrypt(cipherBytes, RSAEncryptionPadding.OaepSHA256);
                return Encoding.UTF8.GetString(plain);
            }
        }

        /// <summary>
        /// 👉 Overload tiện lợi: chỉ cần truyền ciphertext (server tự dùng PrivateKey)
        /// </summary>
        public static string Decrypt(string cipherBase64)
        {
            return Decrypt(cipherBase64, PrivateKey);
        }

        /// <summary>
        /// Tiện lợi: mã hoá bằng public key nội bộ (ít dùng)
        /// </summary>
        public static string EncryptWithLocalPublic(string plainText)
        {
            return Encrypt(plainText, PublicKey);
        }

        /// <summary>
        /// Tiện lợi: giải mã bằng private key nội bộ
        /// </summary>
        public static string DecryptWithLocalPrivate(string cipherBase64)
        {
            return Decrypt(cipherBase64, PrivateKey);
        }
    }
}