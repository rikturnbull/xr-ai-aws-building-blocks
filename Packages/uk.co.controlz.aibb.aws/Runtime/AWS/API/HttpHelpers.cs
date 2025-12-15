using System;
using System.Collections.Generic;
using System.Net.Http;
using System.Threading.Tasks;
using UnityEngine;

namespace XrAiAws
{
    public static class HttpHelpers
    {
        public static async Task<string> Get(string accessKey, string secretKey, string service, string region, string url)
        {
            Uri uri = new Uri(url);
            DateTime now = DateTime.UtcNow;
            string amzDate = AWSSigner.ToAmzDate(now);
            string authorizationHeader = AWSSigner.GetAuthorizationHeader(accessKey, secretKey, service, region, "GET", uri, now);

            using HttpClient client = new HttpClient();
            client.DefaultRequestHeaders.Add("Host", uri.Host);
            client.DefaultRequestHeaders.Add("x-amz-date", amzDate);

            client.DefaultRequestHeaders.TryAddWithoutValidation("Authorization", authorizationHeader);

            HttpResponseMessage response = await client.GetAsync(uri);

            string responseBody = response.IsSuccessStatusCode
                ? await response.Content.ReadAsStringAsync()
                : $"Error: {(int)response.StatusCode} {response.ReasonPhrase} {await response.Content.ReadAsStringAsync()}";

            return responseBody;
        }

        public static async Task<HttpResponseMessage> Post(string accessKey, string secretKey, string service, string region, string url, string payload, Dictionary<string, string> additionalHeaders = null)
        {
            Uri uri = new Uri(url);
            DateTime now = DateTime.UtcNow;
            string amzDate = AWSSigner.ToAmzDate(now);
            string payloadHash = AWSSigner.CalculateHash(payload);
            Dictionary<string, string> headers = new Dictionary<string, string>
            {
                { "x-amz-content-sha256", payloadHash},
                { "content-length", payload.Length.ToString()},
                { "content-type", "application/json"}
            };
            if (additionalHeaders != null)
            {
                foreach (KeyValuePair<string, string> header in additionalHeaders)
                {
                    headers[header.Key] = header.Value;
                }
            }
            string authorizationHeader = AWSSigner.GetAuthorizationHeader(accessKey, secretKey, service, region, "POST", uri, now, headers, payloadHash);

            using HttpClient client = new HttpClient();
            client.DefaultRequestHeaders.Add("Host", uri.Host);
            client.DefaultRequestHeaders.Add("x-amz-date", amzDate);
            client.DefaultRequestHeaders.TryAddWithoutValidation("Authorization", authorizationHeader);

            StringContent requestContent = new StringContent(payload);
            requestContent.Headers.Remove("content-type");
            requestContent.Headers.Add("content-type", headers["content-type"]);
            requestContent.Headers.Add("content-length", payload.Length.ToString());
            requestContent.Headers.Add("x-amz-content-sha256", payloadHash);
            if (additionalHeaders != null)
            {
                foreach (KeyValuePair<string, string> header in additionalHeaders)
                {
                    if (header.Key.ToLower() == "content-type") continue; // already added
                    requestContent.Headers.Add(header.Key, header.Value);
                }
            }

            HttpResponseMessage response = await client.PostAsync(uri, requestContent);
            return response;
        }
    }
}