using System;
using System.Buffers.Binary;
using System.IO;
using System.Net.WebSockets;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace XrAiAws
{
    public class TranscribeSession : IDisposable
    {
        private readonly ClientWebSocket _webSocket;
        private readonly TranscribeWebSocketStream _stream;

        internal TranscribeSession(ClientWebSocket webSocket)
        {
            _webSocket = webSocket;
            _stream = new TranscribeWebSocketStream(_webSocket);
        }

        public Stream Stream => _stream;

        public async Task<JsonResponse> ReceiveTranscriptionAsync(CancellationToken cancellationToken = default)
        {
            if (_webSocket?.State != WebSocketState.Open)
            {
                return JsonResponse.EndOfStream;
            }

            var buffer = new byte[16384];
            var result = await _webSocket.ReceiveAsync(new ArraySegment<byte>(buffer), cancellationToken);
            
            if (result.MessageType == WebSocketMessageType.Close)
            {
                return JsonResponse.EndOfStream;
            }
            
            if (result.MessageType == WebSocketMessageType.Binary)
            {
                try
                {
                    string jsonPayload = ExtractJsonFromEventStream(buffer, result.Count);
                    if (!string.IsNullOrEmpty(jsonPayload))
                    {
                        return new JsonResponse(jsonPayload, "$");
                    }
                    else
                    {
                        return null;
                    }
                }
                catch (Exception)
                {
                    return null;
                }
            }
            
            if (result.MessageType == WebSocketMessageType.Text)
            {
                var json = Encoding.UTF8.GetString(buffer, 0, result.Count);
                return new JsonResponse(json, "$");
            }
            
            return null;
        }

        private string ExtractJsonFromEventStream(byte[] buffer, int count)
        {
            if (count < 12)
            {
                return null;
            }

            int totalLength = GetTotalLength(buffer);
            int headersLength = GetHeadersLength(buffer);
            
            int payloadOffset = 12 + headersLength;
            int payloadLength = totalLength - 12 - headersLength - 4;
            
            return GetPayloadText(buffer, count, payloadOffset, payloadLength);
        }

        private int GetTotalLength(byte[] buffer)
        {
            if (buffer.Length < 4) return 0;
            return BinaryPrimitives.ReadInt32BigEndian(buffer.AsSpan(0, 4));
        }

        private int GetHeadersLength(byte[] buffer)
        {
            if (buffer.Length < 8) return 0;
            return BinaryPrimitives.ReadInt32BigEndian(buffer.AsSpan(4, 4));
        }

        private string GetPayloadText(byte[] buffer, int count, int payloadOffset, int payloadLength)
        {
            if (payloadOffset + payloadLength > count)
            {
                return null;
            }

            return Encoding.UTF8.GetString(buffer, payloadOffset, payloadLength);
        }

        public async Task SendAudioAsync(byte[] audioData, CancellationToken cancellationToken = default)
        {
            await Stream.WriteAsync(audioData, 0, audioData.Length, cancellationToken);
            await Stream.FlushAsync();
            
            await SendEndOfStreamAsync(cancellationToken);
        }

        public async Task SendEndOfStreamAsync(CancellationToken cancellationToken = default)
        {
            if (_webSocket?.State == WebSocketState.Open)
            {
                // Send empty audio event to signal end of stream (same format as audio data)
                // This tells Transcribe to finalize and send IsPartial=false
                await _stream.WriteAsync(Array.Empty<byte>(), 0, 0, cancellationToken);
            }
        }

        public async Task CloseAsync(CancellationToken cancellationToken = default)
        {
            if (_webSocket?.State == WebSocketState.Open)
            {
                await _webSocket.CloseAsync(WebSocketCloseStatus.NormalClosure, "Completed", cancellationToken);
            }
        }

        public void Dispose()
        {
            _stream?.Dispose();
            _webSocket?.Dispose();
        }
    }
}
