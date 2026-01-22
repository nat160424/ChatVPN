using System;

namespace SocketChat.Common
{
    /// <summary>
    /// Data Transfer Object for User information
    /// </summary>
    [Serializable]
    public class UserDto
    {
        public int Id { get; set; }
        public string Username { get; set; }
        public string PasswordHash { get; set; }
        public string Role { get; set; }
        public string PublicKey { get; set; }
        public DateTime CreatedAt { get; set; }
        public DateTime? LastLogin { get; set; }

        public UserDto()
        {
            CreatedAt = DateTime.Now;
        }

        public UserDto(string username, string passwordHash, string role)
        {
            Username = username;
            PasswordHash = passwordHash;
            Role = role;
            CreatedAt = DateTime.Now;
        }
    }
}



