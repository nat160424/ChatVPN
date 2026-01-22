using System;
using SocketChat.Common;
using SocketChat.Common.Crypto;
using SocketChat.Common.Utils;
using SocketChat.Server.Data;

namespace SocketChat.Server.Core
{
    /// <summary>
    /// Manages user authentication
    /// </summary>
    public class AuthManager
    {
        private readonly DbAccess _db;

        public AuthManager(DbAccess db)
        {
            _db = db;
        }

        /// <summary>
        /// Authenticate user with username and password
        /// </summary>
        public UserDto Authenticate(string username, string password)
        {
            try
            {
                string passwordHash = CryptoHelper.HashPassword(password);
                var user = _db.AuthenticateUser(username, passwordHash);
                
                if (user != null)
                {
                    _db.UpdateLastLogin(username);
                    Logger.Info($"User authenticated: {username}", "AuthManager");
                }
                else
                {
                    Logger.Warning($"Failed authentication attempt for: {username}", "AuthManager");
                }
                
                return user;
            }
            catch (Exception ex)
            {
                Logger.Error($"Authentication error for {username}", "AuthManager", ex);
                return null;
            }
        }

        /// <summary>
        /// Register new user
        /// </summary>
        public bool Register(string username, string password, string role = "User")
        {
            try
            {
                // Validate input
                if (string.IsNullOrWhiteSpace(username) || string.IsNullOrWhiteSpace(password))
                {
                    Logger.Warning("Registration failed: empty username or password", "AuthManager");
                    return false;
                }

                if (username.Length < 3 || password.Length < 4)
                {
                    Logger.Warning("Registration failed: username/password too short", "AuthManager");
                    return false;
                }

                string passwordHash = CryptoHelper.HashPassword(password);
                bool success = _db.RegisterUser(username, passwordHash, role);
                
                if (success)
                {
                    Logger.Info($"New user registered: {username}", "AuthManager");
                }
                else
                {
                    Logger.Warning($"Failed to register user: {username} (may already exist)", "AuthManager");
                }
                
                return success;
            }
            catch (Exception ex)
            {
                Logger.Error($"Registration error for {username}", "AuthManager", ex);
                return false;
            }
        }

        /// <summary>
        /// Update user's public key for RSA encryption
        /// </summary>
        public void UpdatePublicKey(string username, string publicKey)
        {
            try
            {
                _db.UpdatePublicKey(username, publicKey);
                Logger.Info($"Public key updated for {username}", "AuthManager");
            }
            catch (Exception ex)
            {
                Logger.Error($"Failed to update public key for {username}", "AuthManager", ex);
            }
        }
    }
}



