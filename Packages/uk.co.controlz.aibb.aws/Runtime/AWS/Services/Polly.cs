using Newtonsoft.Json.Linq;
using System;
using System.Collections.Generic;
using System.Net.Http;
using System.Threading.Tasks;
using UnityEngine;

namespace XrAiAws
{
    public class Polly
    {
        private const string HTTP_METHOD = "POST";
        private const string SERVICE = "polly";
        private const string URL_TEMPLATE = "https://{0}.{1}.amazonaws.com/v1/speech";

        public static async Task<byte[]> SynthesizeSpeech(
            string accessKey, 
            string secretKey,
            string region,
            string text, 
            string voiceId, 
            string engine,
            string outputFormat,
            string sampleRate)
        {
            byte[] audioData = await AwsApi.Invoke<byte[]>(
                accessKey,
                secretKey,
                SERVICE,
                region,
                string.Format(URL_TEMPLATE, SERVICE, region),
                @"{
                    ""Engine"": """ + engine + @""",
                    ""LanguageCode"": ""en-US"",
                    ""OutputFormat"": """ + outputFormat + @""",
                    ""SampleRate"": """ + sampleRate + @""",
                    ""Text"": """ + text.Replace("\"", "\\\"").Replace("\n", "\\n").Replace("\r", "") + @""",
                    ""TextType"": ""text"",
                    ""VoiceId"": """ + voiceId + @"""
                }",
                new Dictionary<string, string> {
                    { "content-type", "application/json" }
                }
            );

            return audioData;
        }
    }
}
