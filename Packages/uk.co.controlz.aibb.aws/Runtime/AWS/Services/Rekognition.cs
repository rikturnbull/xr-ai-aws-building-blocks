using System.Collections.Generic;
using System.Threading.Tasks;

namespace XrAiAws
{
    public class Rekognition
    {
        private const string HEADER_NAME_CONTENT_TYPE = "content-type";
        private const string HEADER_NAME_X_AMZ_TARGET = "x-amz-target";
        private const string HEADER_VALUE_CONTENT_TYPE = "application/x-amz-json-1.1";
        private const string HEADER_VALUE_DETECT_LABELS = "RekognitionService.DetectLabels";
        private const string HEADER_VALUE_DETECT_FACES = "RekognitionService.DetectFaces";
        private const string SERVICE = "rekognition";
        private const string URL_TEMPLATE = "https://{0}.{1}.amazonaws.com/";

        public static async Task<JsonResponse> DetectLabels(string accessKey, string secretKey, string region, string imageBytes, float minConfidence = 75f, int maxLabels = 10)
        {
            string response = await AwsApi.Invoke<string>(
                accessKey,
                secretKey,
                SERVICE,
                region,
                string.Format(URL_TEMPLATE, SERVICE, region),
                @"{
                    ""Image"": {
                        ""Bytes"": """ + imageBytes + @"""
                    },
                    ""MaxLabels"": " + maxLabels + @",
                    ""MinConfidence"": " + minConfidence.ToString(System.Globalization.CultureInfo.InvariantCulture) + @"
                }",
                new Dictionary<string, string> {
                    { HEADER_NAME_CONTENT_TYPE, HEADER_VALUE_CONTENT_TYPE },
                    { HEADER_NAME_X_AMZ_TARGET, HEADER_VALUE_DETECT_LABELS }
                }
            );
            return new JsonResponse(response, "$..Labels[*]");
        }

        public static async Task<JsonResponse> DetectFaces(string accessKey, string secretKey, string region, string imageBytes)
        {
            string response = await AwsApi.Invoke<string>(
                accessKey,
                secretKey,
                SERVICE,
                region,
                string.Format(URL_TEMPLATE, SERVICE, region),
                @"{
                ""Image"": {
                    ""Bytes"": """ + imageBytes + @"""
                    }
                }",
                new Dictionary<string, string> {
                    { HEADER_NAME_CONTENT_TYPE, HEADER_VALUE_CONTENT_TYPE },
                    { HEADER_NAME_X_AMZ_TARGET, HEADER_VALUE_DETECT_FACES }
                }
            );
            return new JsonResponse(response, "$..FaceDetails[*]");
        }
    }
}
