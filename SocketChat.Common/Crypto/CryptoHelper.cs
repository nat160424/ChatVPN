using System;
using System.IO;
using System.Security.Cryptography;
using System.Text;

namespace SocketChat.Common.Crypto
{
    /// <summary>
    /// Provides AES-256 and RSA-2048 encryption/decryption functionality
    /// </summary>
    public static class CryptoHelper
    {
        private const int AES_KEY_SIZE = 256;
        private const int RSA_KEY_SIZE = 2048;

        #region RSA Encryption

        /// <summary>
        /// Generate RSA key pair (public and private keys)
        /// </summary>
        public static (string publicKey, string privateKey) GenerateRSAKeys()
        {
            using (var rsa = new RSACryptoServiceProvider(RSA_KEY_SIZE))
            {
                string publicKey = rsa.ToXmlString(false); // Public key only
                string privateKey = rsa.ToXmlString(true); // Public + Private key
                return (publicKey, privateKey);
            }
        }

        /// <summary>
        /// Encrypt byte array using RSA public key
        /// </summary>
        public static byte[] EncryptRSA(byte[] data, string publicKey)
        {
            try
            {
                using (var rsa = new RSACryptoServiceProvider(RSA_KEY_SIZE))
                {
                    rsa.FromXmlString(publicKey);
                    return rsa.Encrypt(data, false);
                }
            }
            catch (Exception ex)
            {
                throw new CryptographicException("RSA encryption failed: " + ex.Message, ex);
            }
        }

        /// <summary>
        /// Decrypt byte array using RSA private key
        /// </summary>
        public static byte[] DecryptRSA(byte[] data, string privateKey)
        {
            try
            {
                using (var rsa = new RSACryptoServiceProvider(RSA_KEY_SIZE))
                {
                    rsa.FromXmlString(privateKey);
                    return rsa.Decrypt(data, false);
                }
            }
            catch (Exception ex)
            {
                throw new CryptographicException("RSA decryption failed: " + ex.Message, ex);
            }
        }

        /// <summary>
        /// Encrypt data using RSA public key
        /// </summary>
        public static string RSAEncrypt(string plainText, string publicKey)
        {
            try
            {
                using (var rsa = new RSACryptoServiceProvider(RSA_KEY_SIZE))
                {
                    rsa.FromXmlString(publicKey);
                    byte[] dataToEncrypt = Encoding.UTF8.GetBytes(plainText);
                    byte[] encryptedData = rsa.Encrypt(dataToEncrypt, false);
                    return Convert.ToBase64String(encryptedData);
                }
            }
            catch (Exception ex)
            {
                throw new CryptographicException("RSA encryption failed: " + ex.Message, ex);
            }
        }

        /// <summary>
        /// Decrypt data using RSA private key
        /// </summary>
        public static string RSADecrypt(string cipherText, string privateKey)
        {
            try
            {
                using (var rsa = new RSACryptoServiceProvider(RSA_KEY_SIZE))
                {
                    rsa.FromXmlString(privateKey);
                    byte[] dataToDecrypt = Convert.FromBase64String(cipherText);
                    byte[] decryptedData = rsa.Decrypt(dataToDecrypt, false);
                    return Encoding.UTF8.GetString(decryptedData);
                }
            }
            catch (Exception ex)
            {
                throw new CryptographicException("RSA decryption failed: " + ex.Message, ex);
            }
        }

        #endregion

        #region AES Encryption

        /// <summary>
        /// Generate random AES key and IV
        /// </summary>
        public static (byte[] key, byte[] iv) GenerateAESKey()
        {
            using (var aes = Aes.Create())
            {
                aes.KeySize = AES_KEY_SIZE;
                aes.GenerateKey();
                aes.GenerateIV();
                return (aes.Key, aes.IV);
            }
        }

        /// <summary>
        /// Encrypt string using AES with provided key and IV
        /// </summary>
        public static byte[] EncryptAES(string plainText, byte[] key, byte[] iv)
        {
            try
            {
                using (var aes = Aes.Create())
                {
                    aes.KeySize = AES_KEY_SIZE;
                    aes.Key = key;
                    aes.IV = iv;
                    aes.Mode = CipherMode.CBC;
                    aes.Padding = PaddingMode.PKCS7;

                    using (var encryptor = aes.CreateEncryptor(aes.Key, aes.IV))
                    using (var msEncrypt = new MemoryStream())
                    {
                        using (var csEncrypt = new CryptoStream(msEncrypt, encryptor, CryptoStreamMode.Write))
                        using (var swEncrypt = new StreamWriter(csEncrypt))
                        {
                            swEncrypt.Write(plainText);
                        }
                        return msEncrypt.ToArray();
                    }
                }
            }
            catch (Exception ex)
            {
                throw new CryptographicException("AES encryption failed: " + ex.Message, ex);
            }
        }

        /// <summary>
        /// Decrypt byte array using AES with provided key and IV
        /// </summary>
        public static string DecryptAES(byte[] cipherData, byte[] key, byte[] iv)
        {
            try
            {
                using (var aes = Aes.Create())
                {
                    aes.KeySize = AES_KEY_SIZE;
                    aes.Key = key;
                    aes.IV = iv;
                    aes.Mode = CipherMode.CBC;
                    aes.Padding = PaddingMode.PKCS7;

                    using (var decryptor = aes.CreateDecryptor(aes.Key, aes.IV))
                    using (var msDecrypt = new MemoryStream(cipherData))
                    using (var csDecrypt = new CryptoStream(msDecrypt, decryptor, CryptoStreamMode.Read))
                    using (var srDecrypt = new StreamReader(csDecrypt))
                    {
                        return srDecrypt.ReadToEnd();
                    }
                }
            }
            catch (Exception ex)
            {
                throw new CryptographicException("AES decryption failed: " + ex.Message, ex);
            }
        }

        /// <summary>
        /// Encrypt string using AES-256
        /// </summary>
        public static (string cipherText, string iv) AESEncrypt(string plainText, byte[] key)
        {
            try
            {
                using (var aes = Aes.Create())
                {
                    aes.KeySize = AES_KEY_SIZE;
                    aes.Key = key;
                    aes.GenerateIV();
                    aes.Mode = CipherMode.CBC;
                    aes.Padding = PaddingMode.PKCS7;

                    using (var encryptor = aes.CreateEncryptor(aes.Key, aes.IV))
                    using (var msEncrypt = new MemoryStream())
                    {
                        using (var csEncrypt = new CryptoStream(msEncrypt, encryptor, CryptoStreamMode.Write))
                        using (var swEncrypt = new StreamWriter(csEncrypt))
                        {
                            swEncrypt.Write(plainText);
                        }
                        
                        string cipherText = Convert.ToBase64String(msEncrypt.ToArray());
                        string iv = Convert.ToBase64String(aes.IV);
                        return (cipherText, iv);
                    }
                }
            }
            catch (Exception ex)
            {
                throw new CryptographicException("AES encryption failed: " + ex.Message, ex);
            }
        }

        /// <summary>
        /// Decrypt string using AES-256
        /// </summary>
        public static string AESDecrypt(string cipherText, byte[] key, string ivBase64)
        {
            try
            {
                byte[] iv = Convert.FromBase64String(ivBase64);
                byte[] buffer = Convert.FromBase64String(cipherText);

                using (var aes = Aes.Create())
                {
                    aes.KeySize = AES_KEY_SIZE;
                    aes.Key = key;
                    aes.IV = iv;
                    aes.Mode = CipherMode.CBC;
                    aes.Padding = PaddingMode.PKCS7;

                    using (var decryptor = aes.CreateDecryptor(aes.Key, aes.IV))
                    using (var msDecrypt = new MemoryStream(buffer))
                    using (var csDecrypt = new CryptoStream(msDecrypt, decryptor, CryptoStreamMode.Read))
                    using (var srDecrypt = new StreamReader(csDecrypt))
                    {
                        return srDecrypt.ReadToEnd();
                    }
                }
            }
            catch (Exception ex)
            {
                throw new CryptographicException("AES decryption failed: " + ex.Message, ex);
            }
        }

        /// <summary>
        /// Encrypt byte array using AES-256 (for files/images)
        /// </summary>
        public static (byte[] cipherData, string iv) AESEncryptBytes(byte[] data, byte[] key)
        {
            try
            {
                using (var aes = Aes.Create())
                {
                    aes.KeySize = AES_KEY_SIZE;
                    aes.Key = key;
                    aes.GenerateIV();
                    aes.Mode = CipherMode.CBC;
                    aes.Padding = PaddingMode.PKCS7;

                    using (var encryptor = aes.CreateEncryptor(aes.Key, aes.IV))
                    using (var msEncrypt = new MemoryStream())
                    {
                        using (var csEncrypt = new CryptoStream(msEncrypt, encryptor, CryptoStreamMode.Write))
                        {
                            csEncrypt.Write(data, 0, data.Length);
                            csEncrypt.FlushFinalBlock();
                        }
                        
                        byte[] encrypted = msEncrypt.ToArray();
                        string iv = Convert.ToBase64String(aes.IV);
                        return (encrypted, iv);
                    }
                }
            }
            catch (Exception ex)
            {
                throw new CryptographicException("AES byte encryption failed: " + ex.Message, ex);
            }
        }

        /// <summary>
        /// Decrypt byte array using AES-256 (for files/images)
        /// </summary>
        public static byte[] AESDecryptBytes(byte[] cipherData, byte[] key, string ivBase64)
        {
            try
            {
                byte[] iv = Convert.FromBase64String(ivBase64);

                using (var aes = Aes.Create())
                {
                    aes.KeySize = AES_KEY_SIZE;
                    aes.Key = key;
                    aes.IV = iv;
                    aes.Mode = CipherMode.CBC;
                    aes.Padding = PaddingMode.PKCS7;

                    using (var decryptor = aes.CreateDecryptor(aes.Key, aes.IV))
                    using (var msDecrypt = new MemoryStream(cipherData))
                    using (var csDecrypt = new CryptoStream(msDecrypt, decryptor, CryptoStreamMode.Read))
                    using (var msPlain = new MemoryStream())
                    {
                        csDecrypt.CopyTo(msPlain);
                        return msPlain.ToArray();
                    }
                }
            }
            catch (Exception ex)
            {
                throw new CryptographicException("AES byte decryption failed: " + ex.Message, ex);
            }
        }

        #endregion

        #region Hashing

        /// <summary>
        /// Hash password using SHA-256
        /// </summary>
        public static string HashPassword(string password)
        {
            using (var sha256 = SHA256.Create())
            {
                byte[] bytes = Encoding.UTF8.GetBytes(password);
                byte[] hash = sha256.ComputeHash(bytes);
                return Convert.ToBase64String(hash);
            }
        }

        /// <summary>
        /// Verify password against hash
        /// </summary>
        public static bool VerifyPassword(string password, string hash)
        {
            string passwordHash = HashPassword(password);
            return passwordHash == hash;
        }

        #endregion
    }
}

