using System;

namespace SocketChat.Common
{
    /// <summary>
    /// Data Transfer Object for video/audio calls
    /// </summary>
    [Serializable]
    public class CallDto
    {
        public int Id { get; set; }
        public string Caller { get; set; }
        public string Callee { get; set; }
        public DateTime StartTime { get; set; }
        public DateTime? EndTime { get; set; }
        public string RecordingPath { get; set; }
        public string Status { get; set; } // "Calling", "Active", "Ended", "Rejected", "Missed"
        
        // Real-time video/audio data
        public byte[] VideoFrame { get; set; }  // JPEG compressed frame
        public byte[] AudioData { get; set; }   // PCM audio data
        
        // Call signaling
        public string SignalType { get; set; } // "CALL_REQUEST", "CALL_ACCEPT", "CALL_REJECT", "CALL_END", "FRAME"
        
        public CallDto()
        {
            StartTime = DateTime.Now;
            Status = "Calling";
        }

        public CallDto(string caller, string callee, string signalType)
        {
            Caller = caller;
            Callee = callee;
            SignalType = signalType;
            StartTime = DateTime.Now;
            Status = "Calling";
        }
    }
}



