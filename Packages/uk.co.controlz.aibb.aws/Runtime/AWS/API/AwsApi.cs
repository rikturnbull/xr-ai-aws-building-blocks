using System;
using System.Collections.Generic;
using System.Net.Http;
using System.Threading.Tasks;
using UnityEngine;

namespace XrAiAws
{
    public class AwsApi
    {
        public static async Task<T> Invoke<T>(
            string accessKey,
            string secretKey,
            string service, 
            string region, 
            string uriString, 
            string payload, 
            Dictionary<string, string> additionalHeaders)
        {
            HttpResponseMessage httpResponse = await HttpHelpers.Post(
                accessKey, secretKey, service, region, uriString, payload, additionalHeaders
            );

            if (!httpResponse.IsSuccessStatusCode)
            {
                string errorContent = await httpResponse.Content.ReadAsStringAsync();
                throw new Exception($"Error: {(int)httpResponse.StatusCode} {httpResponse.ReasonPhrase} {errorContent}");
            }

            if (typeof(T) == typeof(string))
            {
                return (T)(object)await httpResponse.Content.ReadAsStringAsync();
            }
            else if (typeof(T) == typeof(byte[]))
            {
                return (T)(object)await httpResponse.Content.ReadAsByteArrayAsync();
            }
            
            throw new NotSupportedException($"Type {typeof(T)} is not supported");
        }
    }
}