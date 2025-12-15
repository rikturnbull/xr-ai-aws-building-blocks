using System;
using System.Collections.Generic;
using System.IO;
using System.Net.WebSockets;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace XrAiAws
{
    public class TranscribeWebSocketStream : Stream
    {
        private readonly ClientWebSocket _webSocket;

        public TranscribeWebSocketStream(ClientWebSocket webSocket)
        {
            _webSocket = webSocket;
        }

        public override bool CanRead => false;
        public override bool CanSeek => false;
        public override bool CanWrite => true;
        public override long Length => throw new NotSupportedException();
        public override long Position { get; set; }

        public override void Flush() { }

        public override int Read(byte[] buffer, int offset, int count) => throw new NotSupportedException();

        public override long Seek(long offset, SeekOrigin origin) => throw new NotSupportedException();

        public override void SetLength(long value) => throw new NotSupportedException();

        public override void Write(byte[] buffer, int offset, int count)
        {
            WriteAsync(buffer, offset, count).GetAwaiter().GetResult();
        }

        public override async Task WriteAsync(byte[] buffer, int offset, int count, CancellationToken cancellationToken)
        {
            if (_webSocket.State != WebSocketState.Open)
                return;

            // Empty write signals end of stream - send empty AudioEvent
            if (count == 0)
            {
                byte[] emptyEvent = CreateAudioEventMessage(Array.Empty<byte>());
                await _webSocket.SendAsync(
                    new ArraySegment<byte>(emptyEvent),
                    WebSocketMessageType.Binary,
                    true,
                    cancellationToken);
                return;
            }

            const int maxChunkSize = 8192;
            int bytesRemaining = count;
            int currentOffset = offset;
            
            while (bytesRemaining > 0)
            {
                int chunkSize = Math.Min(maxChunkSize, bytesRemaining);
                byte[] audioChunk = new byte[chunkSize];
                Array.Copy(buffer, currentOffset, audioChunk, 0, chunkSize);
                
                byte[] eventMessage = CreateAudioEventMessage(audioChunk);
                
                await _webSocket.SendAsync(
                    new ArraySegment<byte>(eventMessage),
                    WebSocketMessageType.Binary,
                    true,
                    cancellationToken);
                
                currentOffset += chunkSize;
                bytesRemaining -= chunkSize;
                
                if (bytesRemaining > 0)
                {
                    await Task.Delay(20, cancellationToken);
                }
            }
        }
        
        private byte[] CreateAudioEventMessage(byte[] audioData)
        {
            // AWS Event Stream format:
            // Prelude (12 bytes): total length, headers length, prelude CRC
            // Headers: event-type, content-type
            // Payload: audio data
            // Message CRC (4 bytes)
            
            using (var ms = new MemoryStream())
            using (var writer = new BinaryWriter(ms))
            {
                // Event headers
                var headers = new List<byte>();
                
                AddHeader(headers, ":message-type", "event");
                
                AddHeader(headers, ":event-type", "AudioEvent");
                
                AddHeader(headers, ":content-type", "application/octet-stream");
                
                int headerLength = headers.Count;
                int totalLength = 12 + headerLength + audioData.Length + 4;
                
                writer.Write(System.Net.IPAddress.HostToNetworkOrder(totalLength));
                writer.Write(System.Net.IPAddress.HostToNetworkOrder(headerLength));
                
                byte[] preludeBytes = ms.ToArray();
                uint preludeCrc = CalculateCRC32(preludeBytes, 0, 8);
                writer.Write(System.Net.IPAddress.HostToNetworkOrder((int)preludeCrc));
                
                writer.Write(headers.ToArray());
                
                writer.Write(audioData);
                
                byte[] messageBytes = ms.ToArray();
                uint messageCrc = CalculateCRC32(messageBytes, 0, messageBytes.Length);
                writer.Write(System.Net.IPAddress.HostToNetworkOrder((int)messageCrc));
                
                return ms.ToArray();
            }
        }
        
        private void AddHeader(List<byte> headers, string name, string value)
        {
            byte[] nameBytes = Encoding.UTF8.GetBytes(name);
            byte[] valueBytes = Encoding.UTF8.GetBytes(value);
            
            headers.Add((byte)nameBytes.Length);
            headers.AddRange(nameBytes);
            headers.Add(7);
            headers.Add((byte)((valueBytes.Length >> 8) & 0xFF));
            headers.Add((byte)(valueBytes.Length & 0xFF));
            headers.AddRange(valueBytes);
        }
        
        private uint CalculateCRC32(byte[] data, int offset, int count)
        {
            uint crc = 0xFFFFFFFF;
            for (int i = offset; i < offset + count; i++)
            {
                crc ^= data[i];
                for (int j = 0; j < 8; j++)
                {
                    if ((crc & 1) != 0)
                        crc = (crc >> 1) ^ 0xEDB88320;
                    else
                        crc >>= 1;
                }
            }
            return ~crc;
        }
    }
}
