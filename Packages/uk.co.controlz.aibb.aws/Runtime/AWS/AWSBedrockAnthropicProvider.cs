using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using UnityEngine;
using Newtonsoft.Json.Linq;
using Meta.XR.BuildingBlocks.AIBlocks;

namespace XrAiAws
{
    /// <summary>
    /// AWS Bedrock Anthropic provider implementing Meta AI Building Blocks IChatTask interface.
    /// Supports multimodal chat with text and image inputs using Claude models.
    /// </summary>
    [CreateAssetMenu(fileName = "AWSBedrockAnthropicProvider", menuName = "Meta/AI/Provider Assets/Cloud/Bedrock Anthropic")]
    public class AWSBedrockAnthropicProvider : AIProviderBase, IChatTask
    {
        [Header("AWS Configuration")]
        [SerializeField] private string _accessKey;
        [SerializeField] private string _secretKey;
        [SerializeField] private string _region = "eu-west-1";
        
        [Header("Model Configuration")]
        [SerializeField] private string _model = "anthropic.claude-3-haiku-20240307-v1:0";
        [SerializeField] private string _defaultPrompt = "Describe the image";
        
        [Header("Vision Support")]
        [SerializeField] private bool _supportsVision = true;

        /// <summary>
        /// Whether vision/image inputs are supported.
        /// </summary>
        public bool SupportsVision => _supportsVision;

        protected override InferenceType DefaultSupportedTypes => InferenceType.Cloud;

        /// <summary>
        /// Implements IChatTask.ChatAsync for the Meta AI Building Blocks interface.
        /// </summary>
        public async Task<ChatResponse> ChatAsync(ChatRequest req, IProgress<ChatDelta> stream = null, CancellationToken ct = default)
        {
            try
            {
                if (string.IsNullOrEmpty(_accessKey) || string.IsNullOrEmpty(_secretKey))
                {
                    Debug.LogError("AWS credentials not configured");
                    return new ChatResponse("Error: AWS credentials not configured");
                }

                string base64Image = null;
                if (req.images != null && req.images.Count > 0)
                {
                    var img = req.images[0];
                    if (img.bytes != null && img.bytes.Length > 0)
                    {
                        base64Image = Convert.ToBase64String(img.bytes);
                    }
                }

                string effectivePrompt = string.IsNullOrEmpty(req.text) ? _defaultPrompt : req.text;

                JsonResponse jsonResponse = await Bedrock.InvokeModel(
                    _accessKey, 
                    _secretKey, 
                    _region, 
                    base64Image, 
                    _model, 
                    effectivePrompt
                );

                if (jsonResponse == null)
                {
                    Debug.LogError("Bedrock returned null response");
                    return new ChatResponse("Error: Bedrock returned null response");
                }

                string resultText = ParseResponseText(jsonResponse);
                
                // Report streaming progress if callback provided
                if (stream != null && !string.IsNullOrEmpty(resultText))
                {
                    stream.Report(new ChatDelta(resultText));
                }

                return new ChatResponse(resultText ?? "");
            }
            catch (Exception ex)
            {
                Debug.LogError($"Bedrock ChatAsync error: {ex.Message}\n{ex.StackTrace}");
                return new ChatResponse($"Error: {ex.Message}");
            }
        }

        /// <summary>
        /// Convenience method: Sends a text-only prompt to the Bedrock Anthropic model.
        /// </summary>
        public async Task<string> SendPromptAsync(string prompt)
        {
            var response = await ChatAsync(new ChatRequest(prompt));
            return response.text;
        }

        /// <summary>
        /// Convenience method: Sends a multimodal prompt (text + image) to the Bedrock Anthropic model.
        /// </summary>
        public async Task<string> SendPromptAsync(string prompt, Texture2D image)
        {
            var images = image != null ? new List<ImageInput> { ChatImages.FromTexture(image) } : null;
            var response = await ChatAsync(new ChatRequest(prompt, images));
            return response.text;
        }

        private string ParseResponseText(JsonResponse jsonResponse)
        {
            string resultText = "";
            
            if (jsonResponse.items != null && jsonResponse.items.Count > 0)
            {
                foreach (var item in jsonResponse.items)
                {
                    string contentType = item.SelectToken("type")?.ToString();

                    if (contentType == "text")
                    {
                        string text = item.SelectToken("text")?.ToString();
                        if (!string.IsNullOrEmpty(text))
                        {
                            resultText += text + " ";
                        }
                    }
                }
            }

            resultText = resultText.Trim();
            
            if (string.IsNullOrEmpty(resultText))
            {
                Debug.LogWarning("No text content found in Bedrock response");
                return null;
            }

            return resultText;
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
        /// Configure the model to use.
        /// </summary>
        public void SetModel(string model)
        {
            _model = model;
        }
    }
}