using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using AForge.Video;
using AForge.Video.DirectShow;
using NAudio.Wave;
using Accord.Video.FFMPEG;
using SocketChat.Common;
using SocketChat.Common.Utils;

namespace SocketChat.Client.Core
{
    /// <summary>
    /// Handles video and audio for calls
    /// </summary>
    public class VideoHandler : IDisposable
    {
        private VideoCaptureDevice _videoDevice;
        private WaveInEvent _audioDevice;
        private readonly ClientHandler _client;
        private string _callReceiver;
        private bool _isRecording;

        // Video recording
        private VideoFileWriter _videoWriter;
        private string _recordingPath;
        private DateTime _recordingStartTime;

        public event Action<Bitmap> LocalVideoFrameReceived;
        public event Action<Bitmap> RemoteVideoFrameReceived;
        public event Action<byte[]> AudioReceived;

        public bool IsVideoRunning { get; private set; }
        public bool IsCallActive { get; private set; }

        public VideoHandler(ClientHandler client)
        {
            _client = client;
            _client.VideoFrameReceived += OnRemoteVideoFrameReceived;
        }

        /// <summary>
        /// Start local camera
        /// </summary>
        public bool StartCamera()
        {
            try
            {
                // Get first available video device
                var videoDevices = new FilterInfoCollection(FilterCategory.VideoInputDevice);
                if (videoDevices.Count == 0)
                {
                    Logger.Warning("No video devices found", "VideoHandler");
                    return false;
                }

                _videoDevice = new VideoCaptureDevice(videoDevices[0].MonikerString);
                _videoDevice.NewFrame += OnNewVideoFrame;
                _videoDevice.Start();

                IsVideoRunning = true;
                Logger.Info("Camera started", "VideoHandler");
                return true;
            }
            catch (Exception ex)
            {
                Logger.Error("Error starting camera", "VideoHandler", ex);
                return false;
            }
        }

        /// <summary>
        /// Stop local camera
        /// </summary>
        public void StopCamera()
        {
            try
            {
                if (_videoDevice != null && _videoDevice.IsRunning)
                {
                    _videoDevice.SignalToStop();
                    _videoDevice.WaitForStop();
                    _videoDevice.NewFrame -= OnNewVideoFrame;
                    _videoDevice = null;
                }

                IsVideoRunning = false;
                Logger.Info("Camera stopped", "VideoHandler");
            }
            catch (Exception ex)
            {
                Logger.Error("Error stopping camera", "VideoHandler", ex);
            }
        }

        /// <summary>
        /// Start audio recording
        /// </summary>
        public bool StartAudio()
        {
            try
            {
                _audioDevice = new WaveInEvent();
                _audioDevice.WaveFormat = new WaveFormat(8000, 16, 1); // 8kHz, 16-bit, Mono
                _audioDevice.DataAvailable += OnAudioDataAvailable;
                _audioDevice.StartRecording();

                Logger.Info("Audio recording started", "VideoHandler");
                return true;
            }
            catch (Exception ex)
            {
                Logger.Error("Error starting audio", "VideoHandler", ex);
                return false;
            }
        }

        /// <summary>
        /// Stop audio recording
        /// </summary>
        public void StopAudio()
        {
            try
            {
                if (_audioDevice != null)
                {
                    _audioDevice.StopRecording();
                    _audioDevice.DataAvailable -= OnAudioDataAvailable;
                    _audioDevice.Dispose();
                    _audioDevice = null;
                }

                Logger.Info("Audio recording stopped", "VideoHandler");
            }
            catch (Exception ex)
            {
                Logger.Error("Error stopping audio", "VideoHandler", ex);
            }
        }

        /// <summary>
        /// Start video call
        /// </summary>
        public void StartCall(string receiver)
        {
            try
            {
                _callReceiver = receiver;
                IsCallActive = true;

                // Start camera if not already running
                if (!IsVideoRunning)
                {
                    StartCamera();
                }

                // Start audio
                StartAudio();

                // Recording disabled for now
                // StartRecording(receiver);

                // Send call request
                _client.SendCallSignal(receiver, "CALL_REQUEST");
                
                Logger.Info($"Video call started with {receiver}", "VideoHandler");
            }
            catch (Exception ex)
            {
                Logger.Error($"Error starting call with {receiver}", "VideoHandler", ex);
            }
        }

        /// <summary>
        /// End video call
        /// </summary>
        public void EndCall()
        {
            try
            {
                if (IsCallActive && !string.IsNullOrEmpty(_callReceiver))
                {
                    _client.SendCallSignal(_callReceiver, "CALL_END");
                }

                IsCallActive = false;
                StopAudio();
                
                // Recording disabled
                // StopRecording();

                Logger.Info("Video call ended", "VideoHandler");
            }
            catch (Exception ex)
            {
                Logger.Error("Error ending call", "VideoHandler", ex);
            }
        }

        /// <summary>
        /// Accept incoming call
        /// </summary>
        public void AcceptCall(string caller)
        {
            try
            {
                _callReceiver = caller;
                IsCallActive = true;

                // Try to start camera (may fail if already in use)
                if (!IsVideoRunning)
                {
                    bool cameraStarted = StartCamera();
                    if (!cameraStarted)
                    {
                        Logger.Warning("Camera not available (may be in use by another app)", "VideoHandler");
                    }
                }
                
                StartAudio();
                
                // Recording disabled for now
                // StartRecording(caller);

                _client.SendCallSignal(caller, "CALL_ACCEPT");
                
                Logger.Info($"Call accepted from {caller} (Camera: {IsVideoRunning})", "VideoHandler");
            }
            catch (Exception ex)
            {
                Logger.Error($"Error accepting call from {caller}", "VideoHandler", ex);
            }
        }

        /// <summary>
        /// Reject incoming call
        /// </summary>
        public void RejectCall(string caller)
        {
            _client.SendCallSignal(caller, "CALL_REJECT");
            Logger.Info($"Call rejected from {caller}", "VideoHandler");
        }

        /// <summary>
        /// Start recording call
        /// </summary>
        private void StartRecording(string otherUser)
        {
            try
            {
                string recordingsDir = Path.Combine(Config.RecordingsDirectory, _client.Username);
                if (!Directory.Exists(recordingsDir))
                {
                    Directory.CreateDirectory(recordingsDir);
                }

                string timestamp = DateTime.Now.ToString("yyyyMMdd_HHmmss");
                _recordingPath = Path.Combine(recordingsDir, $"{_client.Username}_{otherUser}_{timestamp}.mp4");
                
                // Create video writer (320x240 @ 10fps)
                _videoWriter = new VideoFileWriter();
                _videoWriter.Open(_recordingPath, 320, 240, 10, VideoCodec.MPEG4);
                
                _isRecording = true;
                _recordingStartTime = DateTime.Now;
                
                Logger.Info($"Recording started: {_recordingPath}", "VideoHandler");
            }
            catch (Exception ex)
            {
                Logger.Error("Error starting recording", "VideoHandler", ex);
                _videoWriter = null;
                _isRecording = false;
            }
        }

        /// <summary>
        /// Stop recording call
        /// </summary>
        private void StopRecording()
        {
            try
            {
                if (_isRecording && _videoWriter != null)
                {
                    _videoWriter.Close();
                    _videoWriter.Dispose();
                    _videoWriter = null;
                    _isRecording = false;
                    
                    // Calculate call duration
                    TimeSpan duration = DateTime.Now - _recordingStartTime;
                    
                    Logger.Info($"Recording saved: {_recordingPath} (Duration: {duration.TotalSeconds:F1}s)", "VideoHandler");
                }
            }
            catch (Exception ex)
            {
                Logger.Error("Error stopping recording", "VideoHandler", ex);
            }
        }

        /// <summary>
        /// Handle new video frame from camera
        /// </summary>
        private void OnNewVideoFrame(object sender, NewFrameEventArgs eventArgs)
        {
            try
            {
                Bitmap frame = (Bitmap)eventArgs.Frame.Clone();
                
                // Display local video
                LocalVideoFrameReceived?.Invoke(frame);

                // If in a call, send frame to other user
                if (IsCallActive && !string.IsNullOrEmpty(_callReceiver))
                {
                    byte[] frameData = BitmapToJpegBytes(frame);
                    _client.SendVideoFrame(_callReceiver, frameData, null);
                    
                    // Debug log (disabled - too much spam)
                    // Logger.Info($"Sending video frame to {_callReceiver} ({frameData.Length} bytes)", "VideoHandler");

                    // Recording disabled - no file saving
                    // Code removed for stability
                }
            }
            catch (Exception ex)
            {
                Logger.Error("Error processing video frame", "VideoHandler", ex);
            }
        }

        /// <summary>
        /// Handle audio data
        /// </summary>
        private void OnAudioDataAvailable(object sender, WaveInEventArgs e)
        {
            try
            {
                if (IsCallActive && !string.IsNullOrEmpty(_callReceiver))
                {
                    byte[] audioData = new byte[e.BytesRecorded];
                    Array.Copy(e.Buffer, audioData, e.BytesRecorded);
                    
                    _client.SendVideoFrame(_callReceiver, null, audioData);

                    // Note: Audio recording not implemented yet (only video is recorded)
                    // To add audio recording, would need to use separate audio file or mux with video
                }
            }
            catch (Exception ex)
            {
                Logger.Error("Error processing audio data", "VideoHandler", ex);
            }
        }

        /// <summary>
        /// Handle remote video frame
        /// </summary>
        private void OnRemoteVideoFrameReceived(CallDto callDto)
        {
            try
            {
                if (callDto.VideoFrame != null && callDto.VideoFrame.Length > 0)
                {
                    // Debug log (disabled - too much spam)
                    // Logger.Info($"Received video frame from {callDto.Caller} ({callDto.VideoFrame.Length} bytes)", "VideoHandler");
                    
                    using (var ms = new MemoryStream(callDto.VideoFrame))
                    {
                        Bitmap frame = new Bitmap(ms);
                        RemoteVideoFrameReceived?.Invoke(frame);
                    }
                }

                if (callDto.AudioData != null)
                {
                    AudioReceived?.Invoke(callDto.AudioData);
                }
            }
            catch (Exception ex)
            {
                Logger.Error("Error processing remote frame", "VideoHandler", ex);
            }
        }

        /// <summary>
        /// Convert Bitmap to JPEG byte array with compression
        /// </summary>
        private byte[] BitmapToJpegBytes(Bitmap bitmap)
        {
            using (var ms = new MemoryStream())
            {
                // Resize to smaller resolution for faster transfer
                int maxWidth = 320;
                int maxHeight = 240;
                
                if (bitmap.Width > maxWidth || bitmap.Height > maxHeight)
                {
                    double ratioX = (double)maxWidth / bitmap.Width;
                    double ratioY = (double)maxHeight / bitmap.Height;
                    double ratio = Math.Min(ratioX, ratioY);
                    
                    int newWidth = (int)(bitmap.Width * ratio);
                    int newHeight = (int)(bitmap.Height * ratio);
                    
                    using (var resized = new Bitmap(newWidth, newHeight))
                    {
                        using (var graphics = Graphics.FromImage(resized))
                        {
                            graphics.CompositingQuality = System.Drawing.Drawing2D.CompositingQuality.HighSpeed;
                            graphics.InterpolationMode = System.Drawing.Drawing2D.InterpolationMode.Low;
                            graphics.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.HighSpeed;
                            graphics.DrawImage(bitmap, 0, 0, newWidth, newHeight);
                        }
                        
                        // Save with low quality for smaller size
                        var encoderParams = new System.Drawing.Imaging.EncoderParameters(1);
                        encoderParams.Param[0] = new System.Drawing.Imaging.EncoderParameter(
                            System.Drawing.Imaging.Encoder.Quality, 30L); // Low quality = smaller size
                        
                        var jpegCodec = GetJpegCodec();
                        resized.Save(ms, jpegCodec, encoderParams);
                    }
                }
                else
                {
                    // Save with low quality
                    var encoderParams = new System.Drawing.Imaging.EncoderParameters(1);
                    encoderParams.Param[0] = new System.Drawing.Imaging.EncoderParameter(
                        System.Drawing.Imaging.Encoder.Quality, 30L);
                    
                    var jpegCodec = GetJpegCodec();
                    bitmap.Save(ms, jpegCodec, encoderParams);
                }
                
                return ms.ToArray();
            }
        }
        
        private System.Drawing.Imaging.ImageCodecInfo GetJpegCodec()
        {
            var codecs = System.Drawing.Imaging.ImageCodecInfo.GetImageEncoders();
            foreach (var codec in codecs)
            {
                if (codec.FormatID == ImageFormat.Jpeg.Guid)
                    return codec;
            }
            return null;
        }

        public void Dispose()
        {
            StopCamera();
            StopAudio();
            StopRecording();
            _videoWriter?.Dispose();
        }
    }
}

