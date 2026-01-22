using System;

namespace ChatCommon
{
    [Serializable]
    public class AuthDTO
    {
        public string Username { get; set; }
        public string Password { get; set; }
    }
}