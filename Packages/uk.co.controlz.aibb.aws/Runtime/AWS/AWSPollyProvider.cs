using System;
using System.Collections;
using UnityEngine;
using Meta.XR.BuildingBlocks.AIBlocks;

namespace XrAiAws
{
    /// <summary>
    /// AWS Polly text-to-speech provider implementing Meta AI Building Blocks ITextToSpeechTask interface.
    /// </summary>
    [CreateAssetMenu(fileName = "AWSPollyProvider", menuName = "Meta/AI/Provider Assets/Cloud/AWS Polly")]
    public class AWSPollyProvider : AIProviderBase, ITextToSpeechTask
    {
        [Header("AWS Configuration")]
        [SerializeField] private string _accessKey;
        [SerializeField] private string _secretKey;
        [SerializeField] private string _region = "eu-west-1";

        [Header("Voice Configuration")]
        [Tooltip("Voice ID to use. US English: Joanna, Matthew, Ivy, Kendra, Joey, Justin; UK English: Amy, Emma, Brian, Arthur")]
        [SerializeField] private string _voiceId = "Joanna";
        
        [Tooltip("Speech engine. Options: standard, neural, generative, long-form")]
        [SerializeField] private string _engine = "neural";
        
        private const int SAMPLE_RATE = 16000;

        protected override InferenceType DefaultSupportedTypes => InferenceType.Cloud;

        /// <summary>
        /// Implements ITextToSpeechTask.SynthesizeStreamCoroutine for the Meta AI Building Blocks interface.
        /// </summary>
        public IEnumerator SynthesizeStreamCoroutine(string text, string voice = null, Action<AudioClip> onReady = null)
        {
            if (string.IsNullOrWhiteSpace(text))
            {
                Debug.LogWarning("Polly TTS: empty text.");
                yield break;
            }

            if (string.IsNullOrEmpty(_accessKey) || string.IsNullOrEmpty(_secretKey))
            {
                Debug.LogError("Polly TTS: AWS credentials not configured.");
                yield break;
            }

            string effectiveVoice = string.IsNullOrEmpty(voice) ? _voiceId : voice;

            byte[] audioData = null;

            // Start the async call
            var task = Polly.SynthesizeSpeech(
                _accessKey,
                _secretKey,
                _region,
                text,
                effectiveVoice,
                _engine,
                "pcm",
                SAMPLE_RATE.ToString()
            );

            // Wait for task completion
            while (!task.IsCompleted)
            {
                yield return null;
            }

            if (task.IsFaulted)
            {
                Debug.LogError($"Polly TTS error: {task.Exception?.InnerException?.Message ?? task.Exception?.Message}");
                yield break;
            }

            audioData = task.Result;

            if (audioData == null || audioData.Length == 0)
            {
                Debug.LogError("Polly TTS: No audio data returned.");
                yield break;
            }

            // Convert PCM to AudioClip
            string clipName = $"Polly_{effectiveVoice}_{DateTime.Now.Ticks}";
            AudioClip audioClip = ConvertFromPCM(audioData, SAMPLE_RATE, 1, clipName);

            if (audioClip == null)
            {
                Debug.LogError("Polly TTS: Failed to convert audio data to AudioClip.");
                yield break;
            }

            onReady?.Invoke(audioClip);
        }

        /// <summary>
        /// Converts raw PCM audio data to an AudioClip.
        /// </summary>
        public static AudioClip ConvertFromPCM(byte[] pcmData, int sampleRate, int channels, string clipName = "PollyAudio")
        {
            // Convert bytes to float array (16-bit PCM)
            float[] samples = new float[pcmData.Length / 2];
            for (int i = 0; i < samples.Length; i++)
            {
                short sample = (short)((pcmData[i * 2 + 1] << 8) | pcmData[i * 2]);
                samples[i] = sample / 32768f; // Convert to -1.0 to 1.0 range
            }

            // Create AudioClip
            AudioClip audioClip = AudioClip.Create(clipName, samples.Length / channels, channels, sampleRate, false);
            audioClip.SetData(samples, 0);

            return audioClip;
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
        /// Configure the voice ID.
        /// </summary>
        public void SetVoice(string voiceId)
        {
            _voiceId = voiceId;
        }

        /// <summary>
        /// Configure the speech engine.
        /// </summary>
        public void SetEngine(string engine)
        {
            _engine = engine;
        }
    }
}
