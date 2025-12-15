using System;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Newtonsoft.Json.Linq;
using UnityEngine;
using Meta.XR.BuildingBlocks.AIBlocks;

namespace XrAiAws
{
    /// <summary>
    /// AWS Transcribe speech-to-text provider implementing Meta AI Building Blocks ISpeechToTextTask interface.
    /// Uses streaming transcription for real-time results.
    /// </summary>
    [CreateAssetMenu(fileName = "AWSTranscribeProvider", menuName = "Meta/AI/Provider Assets/Cloud/AWS Transcribe")]
    public class AWSTranscribeProvider : AIProviderBase, ISpeechToTextTask
    {
        [Header("AWS Configuration")]
        [SerializeField] private string _accessKey;
        [SerializeField] private string _secretKey;
        [SerializeField] private string _region = "eu-west-1";

        [Header("Transcription Settings")]
        [Tooltip("Language code (e.g., en-US, en-GB, es-ES)")]
        [SerializeField] private string _languageCode = "en-US";
        
        private const int SAMPLE_RATE = 16000;
        private const string MEDIA_ENCODING = "pcm";

        protected override InferenceType DefaultSupportedTypes => InferenceType.Cloud;

        /// <summary>
        /// Implements ISpeechToTextTask.TranscribeAsync for the Meta AI Building Blocks interface.
        /// </summary>
        public async Task<string> TranscribeAsync(byte[] audioBytes, string language = null, CancellationToken ct = default)
        {
            if (string.IsNullOrEmpty(_accessKey) || string.IsNullOrEmpty(_secretKey))
                throw new InvalidOperationException("Transcribe: AWS credentials not configured.");

            if (audioBytes == null || audioBytes.Length == 0)
                throw new ArgumentException("TranscribeAsync: empty audio data.");

            // Strip WAV header if present - SpeechToTextAgent sends WAV but Transcribe expects raw PCM
            audioBytes = StripWavHeader(audioBytes);

            string effectiveLanguage = string.IsNullOrEmpty(language) ? _languageCode : language;

            using var cts = CancellationTokenSource.CreateLinkedTokenSource(ct);
            
            TranscribeSession session = await TranscribeService.StartStreamTranscriptionAsync(
                _accessKey,
                _secretKey,
                _region,
                effectiveLanguage,
                SAMPLE_RATE,
                MEDIA_ENCODING,
                cts.Token);

            try
            {
                await session.SendAudioAsync(audioBytes, cts.Token);

                string lastTranscript = null; // Track the most recent transcript (partial or final)

                while (!cts.Token.IsCancellationRequested)
                {
                    JsonResponse jsonResponse = null;
                    try
                    {
                        jsonResponse = await session.ReceiveTranscriptionAsync(cts.Token);
                    }
                    catch (Exception ex)
                    {
                        Debug.LogException(ex);
                        break;
                    }

                    // End of stream - Transcribe has finished processing
                    if (jsonResponse == null || jsonResponse.IsEndOfStream)
                    {
                        break;
                    }

                    if (jsonResponse.items?.Count > 0)
                    {
                        JToken transcriptToken = jsonResponse.items[0]["Transcript"];
                        if (transcriptToken != null)
                        {
                            JToken resultsToken = transcriptToken["Results"];
                            if (resultsToken is JArray resultsArray)
                            {
                                foreach (JToken resultToken in resultsArray)
                                {
                                    JToken alternativesToken = resultToken["Alternatives"];
                                    if (alternativesToken is JArray { Count: > 0 } alternativesArray)
                                    {
                                        string transcript = alternativesArray[0]["Transcript"]?.Value<string>();
                                        
                                        if (!string.IsNullOrEmpty(transcript))
                                        {
                                            // Always update - the last transcript received is the most complete
                                            lastTranscript = transcript;
                                        }
                                    }
                                }
                            }
                        }
                    }

                    await Task.Delay(50, cts.Token);
                }

                try { await session.CloseAsync(); } catch { }

                if (string.IsNullOrEmpty(lastTranscript))
                {
                    throw new Exception("No transcription result received.");
                }

                return lastTranscript.Trim();
            }
            finally
            {
                session?.Dispose();
            }
        }

        /// <summary>
        /// Configure AWS credentials programmatically.
        /// </summary>
        public void SetCredentials(string accessKey, string secretKey)
        {
            _accessKey = accessKey;
            _secretKey = secretKey;
        }

        /// <summary>
        /// Configure the AWS region.
        /// </summary>
        public void SetRegion(string region)
        {
            _region = region;
        }

        /// <summary>
        /// Configure the language code.
        /// </summary>
        public void SetLanguage(string languageCode)
        {
            _languageCode = languageCode;
        }

        /// <summary>
        /// Strips WAV header from audio data if present.
        /// SpeechToTextAgent outputs WAV format (44-byte header + PCM) but AWS Transcribe expects raw PCM.
        /// </summary>
        private static byte[] StripWavHeader(byte[] audioBytes)
        {
            // Check for RIFF/WAV header signature
            if (audioBytes.Length > 44 &&
                audioBytes[0] == 'R' &&
                audioBytes[1] == 'I' &&
                audioBytes[2] == 'F' &&
                audioBytes[3] == 'F')
            {
                // Standard WAV header is 44 bytes - extract raw PCM data
                byte[] pcmData = new byte[audioBytes.Length - 44];
                Array.Copy(audioBytes, 44, pcmData, 0, pcmData.Length);
                return pcmData;
            }

            // Already raw PCM or unknown format - return as-is
            return audioBytes;
        }
    }
}
