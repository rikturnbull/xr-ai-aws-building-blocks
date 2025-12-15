using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net.WebSockets;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Newtonsoft.Json.Linq;
using UnityEngine;

namespace XrAiAws
{
    public static class TranscribeService
    {
        private const string SERVICE = "transcribe";
        private const string SERVICE_NAME = "transcribestreaming";
        private const string URL_TEMPLATE = "wss://{0}.{1}.amazonaws.com:8443/stream-transcription-websocket";

        public static async Task<TranscribeSession> StartStreamTranscriptionAsync(
            string accessKey,
            string secretKey,
            string region,
            string languageCode,
            int mediaSampleRateHertz,
            string mediaEncoding,
            CancellationToken cancellationToken = default)
        {
            var webSocket = new ClientWebSocket();
            
            var parameters = new System.Collections.Generic.SortedDictionary<string, string>(StringComparer.Ordinal)
            {
                { "language-code", languageCode },
                { "media-encoding", mediaEncoding },
                { "sample-rate", mediaSampleRateHertz.ToString() }
            };

            var finalUri = AWSSigner.GetAuthorizedQueryString(
                accessKey,
                secretKey,
                SERVICE,
                region,
                "GET",
                new Uri(string.Format(URL_TEMPLATE, SERVICE_NAME, region)),
                DateTime.UtcNow,
                parameters,
                ""
            );
            await webSocket.ConnectAsync(new Uri(finalUri), cancellationToken);
            
            return new TranscribeSession(webSocket);
        }
    }
}
