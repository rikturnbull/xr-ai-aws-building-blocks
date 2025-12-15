using Newtonsoft.Json.Linq;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using System.Threading.Tasks;
using System.Net.Http;
using UnityEngine;

namespace XrAiAws
{
    public class Bedrock
    {
        private const string HTTP_METHOD = "POST";
        private const string SERVICE = "bedrock";
        private const string SERVICE_NAME = "bedrock-runtime";
        private const string URL_TEMPLATE = "https://{0}.{1}.amazonaws.com/model/{2}/invoke";

        public static async Task<JsonResponse> InvokeModel(string accessKey, string secretKey, string region, string imageBytes, string model, string prompt)
        {
            // Build content array - include image only if provided
            string contentJson;
            if (!string.IsNullOrEmpty(imageBytes))
            {
                contentJson = @"[
                    {
                        ""type"": ""image"",
                        ""source"": {
                            ""type"": ""base64"",
                            ""media_type"": ""image/jpeg"",
                            ""data"": """ + imageBytes + @"""
                        }
                    },
                    {
                        ""type"": ""text"",
                        ""text"": """ + EscapeJson(prompt) + @"""
                    }
                ]";
            }
            else
            {
                contentJson = @"[
                    {
                        ""type"": ""text"",
                        ""text"": """ + EscapeJson(prompt) + @"""
                    }
                ]";
            }

            string response = await AwsApi.Invoke<string>(
                accessKey,
                secretKey,
                SERVICE,
                region,
                string.Format(URL_TEMPLATE, SERVICE_NAME, region, model),
                @"{
                    ""anthropic_version"": ""bedrock-2023-05-31"",
                    ""max_tokens"": 1000,
                    ""messages"": [
                        {
                            ""role"": ""user"",
                            ""content"": " + contentJson + @"
                        }
                    ]
                }",
                new Dictionary<string, string> {}
            );
            return new JsonResponse(response, "$..content[*]");
        }

        /// <summary>
        /// Escapes special characters for JSON string values.
        /// </summary>
        private static string EscapeJson(string text)
        {
            if (string.IsNullOrEmpty(text)) return text;
            return text
                .Replace("\\", "\\\\")
                .Replace("\"", "\\\"")
                .Replace("\n", "\\n")
                .Replace("\r", "\\r")
                .Replace("\t", "\\t");
        }
    }
}
