using System;
using System.Collections.Generic;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using UnityEngine;
using Newtonsoft.Json.Linq;
using Meta.XR.BuildingBlocks.AIBlocks;

namespace XrAiAws
{
    /// <summary>
    /// AWS Rekognition object detection provider implementing Meta AI Building Blocks IObjectDetectionTask interface.
    /// </summary>
    [CreateAssetMenu(fileName = "AWSRekognitionProvider", menuName = "Meta/AI/Provider Assets/Cloud/AWS Rekognition")]
    public class AWSRekognitionProvider : AIProviderBase, IObjectDetectionTask
    {
        [Header("AWS Configuration")]
        [SerializeField] private string _accessKey;
        [SerializeField] private string _secretKey;
        [SerializeField] private string _region = "eu-west-1";

        [Header("Detection Settings")]
        [Tooltip("Minimum confidence threshold (0-100)")]
        [Range(0, 100)]
        [SerializeField] private float _minConfidence = 50f;

        [Tooltip("Maximum number of labels to return")]
        [SerializeField] private int _maxLabels = 50;

        protected override InferenceType DefaultSupportedTypes => InferenceType.Cloud;

        // Store image dimensions for coordinate conversion
        private int _lastImageWidth;
        private int _lastImageHeight;

        /// <summary>
        /// Detect objects in a JPG/PNG image. Returns JSON array of detections.
        /// Format: [{"score":0.95,"label":"Person","box":[xmin,ymin,xmax,ymax]}, ...] in pixel coordinates
        /// </summary>
        public async Task<string> DetectAsync(byte[] imageJpgOrPng, CancellationToken ct = default)
        {
            if (string.IsNullOrEmpty(_accessKey) || string.IsNullOrEmpty(_secretKey))
                throw new InvalidOperationException("Rekognition: AWS credentials not configured.");

            if (imageJpgOrPng == null || imageJpgOrPng.Length == 0)
                throw new ArgumentException("DetectAsync: empty image.");

            // Extract image dimensions from the bytes
            GetImageDimensions(imageJpgOrPng, out _lastImageWidth, out _lastImageHeight);

            string base64Image = Convert.ToBase64String(imageJpgOrPng);
            
            JsonResponse jsonResponse = await Rekognition.DetectLabels(
                _accessKey, 
                _secretKey, 
                _region, 
                base64Image,
                _minConfidence,
                _maxLabels
            );

            if (jsonResponse == null)
            {
                Debug.LogError("Rekognition returned null response");
                return "[]";
            }

            return TransformToStandardFormat(jsonResponse, _lastImageWidth, _lastImageHeight);
        }

        /// <summary>
        /// Binary detection not supported - throws NotImplementedException.
        /// </summary>
        public Task<byte[]> DetectBinaryAsync(byte[] imageJpgOrPng, CancellationToken ct = default)
        {
            throw new NotImplementedException("Rekognition does not support binary detection output.");
        }

        /// <summary>
        /// RenderTexture detection - encodes to JPG and calls DetectAsync.
        /// </summary>
        public async Task<byte[]> DetectAsync(RenderTexture src, CancellationToken ct = default)
        {
            if (src == null)
                throw new ArgumentNullException(nameof(src));

            // Read RenderTexture into Texture2D
            RenderTexture previous = RenderTexture.active;
            RenderTexture.active = src;
            
            Texture2D tex = new Texture2D(src.width, src.height, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, src.width, src.height), 0, 0);
            tex.Apply();
            
            RenderTexture.active = previous;

            byte[] jpgBytes = tex.EncodeToJPG(85);
            UnityEngine.Object.Destroy(tex);

            string json = await DetectAsync(jpgBytes, ct);
            return Encoding.UTF8.GetBytes(json);
        }

        /// <summary>
        /// Extract image dimensions by loading into a temporary Texture2D.
        /// </summary>
        private static void GetImageDimensions(byte[] imageBytes, out int width, out int height)
        {
            width = 0;
            height = 0;

            if (imageBytes == null || imageBytes.Length == 0)
                return;

            Texture2D temp = new Texture2D(2, 2);
            if (temp.LoadImage(imageBytes))
            {
                width = temp.width;
                height = temp.height;
            }
            UnityEngine.Object.Destroy(temp);
        }

        /// <summary>
        /// Transform Rekognition response to standard AI Building Blocks format.
        /// Output: [{"score":0.95,"label":"Person","box":[xmin,ymin,xmax,ymax]}, ...] in pixel coordinates
        /// </summary>
        private string TransformToStandardFormat(JsonResponse jsonResponse, int imageWidth, int imageHeight)
        {
            var sb = new StringBuilder(256).Append('[');
            bool first = true;

            if (jsonResponse.items != null)
            {
                foreach (JToken label in jsonResponse.items)
                {
                    string labelName = label.SelectToken("Name")?.ToString() ?? "";
                    
                    // Get all instances with bounding boxes
                    var instanceTokens = label.SelectTokens("$..Instances[*]");

                    foreach (JToken instanceToken in instanceTokens)
                    {
                        var boundingBoxToken = instanceToken.SelectToken("BoundingBox");
                        if (boundingBoxToken != null)
                        {
                            // Rekognition returns normalized coordinates (0-1)
                            float left = (float)(boundingBoxToken.SelectToken("Left") ?? 0);
                            float top = (float)(boundingBoxToken.SelectToken("Top") ?? 0);
                            float width = (float)(boundingBoxToken.SelectToken("Width") ?? 0);
                            float height = (float)(boundingBoxToken.SelectToken("Height") ?? 0);
                            float confidence = (float)(instanceToken.SelectToken("Confidence") ?? 0) / 100f;

                            // Convert normalized coords to pixel coordinates
                            float xmin = left * imageWidth;
                            float ymin = top * imageHeight;
                            float xmax = (left + width) * imageWidth;
                            float ymax = (top + height) * imageHeight;

                            if (!first) sb.Append(',');
                            first = false;

                            sb.Append('{')
                                .Append("\"score\":").Append(confidence.ToString("0.###"))
                                .Append(",\"label\":\"").Append(Escape(labelName)).Append('"')
                                .Append(",\"box\":[")
                                .Append(xmin.ToString("0.#")).Append(',')
                                .Append(ymin.ToString("0.#")).Append(',')
                                .Append(xmax.ToString("0.#")).Append(',')
                                .Append(ymax.ToString("0.#"))
                                .Append("]}");
                        }
                    }
                }
            }

            sb.Append(']');
            return sb.ToString();
        }

        private static string Escape(string s)
        {
            return (s ?? "").Replace("\\", @"\\").Replace("\"", "\\\"").Replace("\n", "\\n");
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
    }
}
