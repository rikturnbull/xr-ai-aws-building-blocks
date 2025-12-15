using System.Security.Cryptography;
using System.Text;
using System;
using System.Collections.Generic;
using UnityEngine;
using System.Linq;
using Newtonsoft.Json.Linq;

namespace XrAiAws
{
    public class AWSSigner
    {
        public static string GetAuthorizationHeader(string accessKey, string secretKey, string service, string region,
                string httpMethod, Uri uri, DateTime now)
        {
            return GetAuthorizationHeader(accessKey, secretKey, service, region, httpMethod, uri, now, new Dictionary<string, string>(), CalculateHash(""));
        }

        public static string GetAuthorizedQueryString(string accessKey, string secretKey, string service, string region,
                string httpMethod, Uri uri, DateTime now, IDictionary<string, string> parameters, string payload)
        {
            string ALGORITHM = "AWS4-HMAC-SHA256";

            string amzDate = ToAmzDate(now);
            string datestamp = now.ToString("yyyyMMdd");

            if (!parameters.ContainsKey("host")) parameters.Add("host", uri.Host);
            parameters["x-amz-date"] = amzDate;
            
            var credentialScope = $"{datestamp}/{region}/{service}/aws4_request";
            var credential = $"{accessKey}/{credentialScope}";
            
            var queryParams = new SortedDictionary<string, string>(StringComparer.Ordinal)
            {
                { "X-Amz-Algorithm", ALGORITHM },
                { "X-Amz-Credential", credential },
                { "X-Amz-Date", amzDate },
                { "X-Amz-Expires", "300" }, // Valid for 5 minutes
                { "X-Amz-SignedHeaders", "host" }
            };
            foreach (string parameter in parameters.Keys)
            {
                queryParams[parameter] = parameters[parameter];
            }
    
            Dictionary<string, string> headers = new Dictionary<string, string>();
            headers["host"] = uri.Host + (uri.Port != 80 && uri.Port != 443 ? $":{uri.Port}" : "");

            var canonicalQueryString = string.Join("&", queryParams.Select(kvp => $"{Uri.EscapeDataString(kvp.Key)}={Uri.EscapeDataString(kvp.Value)}"));
            var canonicalHeaders = CanonicalizeHeaders(headers);
            var signedHeaders = CanonicalizeHeaderNames(headers);
            var payloadHash = CalculateHash(payload);
            var canonicalRequest = $"{httpMethod}\n{uri.AbsolutePath}\n{canonicalQueryString}\n{canonicalHeaders}\n{signedHeaders}\n{payloadHash}";
            
            var hashedCanonicalRequest = CalculateHash(canonicalRequest);
            var stringToSign = $"AWS4-HMAC-SHA256\n{amzDate}\n{credentialScope}\n{hashedCanonicalRequest}";
            
            var signingKey = GetSignatureKey(secretKey, datestamp, region, service);
            var signature = CalculateHmacHex(signingKey, stringToSign);
            
            queryParams["X-Amz-Signature"] = signature;
            
            var finalQueryString = string.Join("&", queryParams.Select(kvp => $"{Uri.EscapeDataString(kvp.Key)}={Uri.EscapeDataString(kvp.Value)}"));
            return $"{uri.Scheme}://{uri.Host}:{uri.Port}{uri.AbsolutePath}?{finalQueryString}";
        }

        public static string GetAuthorizationHeader(
            string accessKey, string secretKey,
            string service, string region, string httpMethod,
            Uri uri, DateTime now, IDictionary<string, string> headers, string payloadHash)
        {
            string ALGORITHM = "AWS4-HMAC-SHA256";

            string amzDate = ToAmzDate(now);
            string datestamp = now.ToString("yyyyMMdd");

            if (!headers.ContainsKey("host")) headers.Add("host", uri.Host);
            if (!headers.ContainsKey("x-amz-date")) headers.Add("x-amz-date", amzDate);
            
            // string canonicalQuerystring = GetCanonicalQueryString(uri);
            string canonicalQuerystring = "";
            string canonicalHeaders = CanonicalizeHeaders(headers);
            string signedHeaders = CanonicalizeHeaderNames(headers);
            string canonicalRequest = $"{httpMethod}\n{uri.AbsolutePath.Replace(":", "%3A")}\n{canonicalQuerystring}\n{canonicalHeaders}\n{signedHeaders}\n{payloadHash}";
            // string canonicalRequest = $"{httpMethod}\n{Uri.EscapeDataString(uri.AbsolutePath)}\n{canonicalQuerystring}\n{canonicalHeaders}\n{signedHeaders}\n{payloadHash}";

            string credentialScope = $"{datestamp}/{region}/{service}/aws4_request";
            string hashedCanonicalRequest = CalculateHash(canonicalRequest);
            string stringToSign = $"{ALGORITHM}\n{amzDate}\n{credentialScope}\n{hashedCanonicalRequest}";

            byte[] signingKey = GetSignatureKey(secretKey, datestamp, region, service);
            string signature = CalculateHmacHex(signingKey, stringToSign);

            return $"{ALGORITHM} Credential={accessKey}/{credentialScope}, SignedHeaders={signedHeaders}, Signature={signature}";
        }

        static string GetCanonicalQueryString(Uri uri)
        {
            if (string.IsNullOrEmpty(uri.Query))
                return "";
            
            string query = uri.Query.TrimStart('?');
            SortedDictionary<string, string> parameters = new SortedDictionary<string, string>();

            foreach (string param in query.Split('&'))
            {
                string[] parts = param.Split('=');
                if (parts.Length == 2)
                {
                    parameters[parts[0]] = parts[1];
                }
            }
            
            StringBuilder sb = new StringBuilder();
            foreach (KeyValuePair<string, string> param in parameters)
            {
                if (sb.Length > 0)
                    sb.Append("&");
                sb.Append($"{Uri.EscapeDataString(param.Key)}={Uri.EscapeDataString(param.Value)}");
            }
            
            return sb.ToString();
        }

        public static string ToAmzDate(DateTime date)
        {
            return date.ToString("yyyyMMddTHHmmssZ");
        }

        static string CanonicalizeHeaderNames(IDictionary<string, string> headers)
        {
            List<string> headersToSign = new List<string>(headers.Keys);
            headersToSign.Sort(StringComparer.OrdinalIgnoreCase);

            StringBuilder sb = new StringBuilder();
            foreach (string header in headersToSign)
            {
                if (sb.Length > 0)
                    sb.Append(";");
                sb.Append(header.ToLower());
            }
            return sb.ToString();
        }

        static string CanonicalizeHeaders(IDictionary<string, string> headers)
        {
            StringBuilder canonicalHeaders = new StringBuilder();
            SortedDictionary<string, string> sortedHeaders = new SortedDictionary<string, string>(headers, StringComparer.OrdinalIgnoreCase);
            foreach (KeyValuePair<string, string> header in sortedHeaders)
            {
                canonicalHeaders.Append($"{header.Key.ToLowerInvariant()}:{header.Value.Trim()}\n");
            }
            return canonicalHeaders.ToString();
        }

        public static byte[] GetSignatureKey(string key, string dateStamp, string regionName, string serviceName)
        {
            byte[] kSecret = Encoding.UTF8.GetBytes($"AWS4{key}");
            byte[] kDate = HmacSha256(kSecret, dateStamp);
            byte[] kRegion = HmacSha256(kDate, regionName);
            byte[] kService = HmacSha256(kRegion, serviceName);
            return HmacSha256(kService, "aws4_request");
        }

        public static string CalculateHmacHex(byte[] key, string data)
        {
            byte[] hash = HmacSha256(key, data);
            return BitConverter.ToString(hash).Replace("-", "").ToLowerInvariant();
        }

        static byte[] HmacSha256(byte[] key, string data)
        {
            using HMACSHA256 hmac = new HMACSHA256(key);
            return hmac.ComputeHash(Encoding.UTF8.GetBytes(data));
        }

        public static string CalculateHash(string data)
        {
            using SHA256 sha256 = SHA256.Create();
            byte[] hash = sha256.ComputeHash(Encoding.UTF8.GetBytes(data));
            return BitConverter.ToString(hash).Replace("-", "").ToLowerInvariant();
        }

        public static string ToHexString(byte[] data, bool lowercase)
        {
            StringBuilder sb = new StringBuilder();
            for (int i = 0; i < data.Length; i++)
            {
                sb.Append(data[i].ToString(lowercase ? "x2" : "X2"));
            }
            return sb.ToString();
        }
    }
}