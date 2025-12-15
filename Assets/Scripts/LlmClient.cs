using UnityEngine;
using UnityEngine.UI;
using Meta.XR.BuildingBlocks.AIBlocks;

public class LlmClient : MonoBehaviour
{
    [Header("LLM Agent")]
    [SerializeField] private LlmAgent llmAgent;
    
    [Header("UI (Optional)")]
    [SerializeField] private RawImage capturedImagePreview;
    [SerializeField] private Text responseText;
    
    [Header("Settings")]
    [SerializeField] private string defaultPrompt = "Describe what you see in this image";

    private void OnEnable()
    {
        if (llmAgent != null)
        {
            llmAgent.onImageCaptured.AddListener(OnImageCaptured);
            llmAgent.onResponseReceived.AddListener(OnResponseReceived);
        }
    }

    private void OnDisable()
    {
        if (llmAgent != null)
        {
            llmAgent.onImageCaptured.RemoveListener(OnImageCaptured);
            llmAgent.onResponseReceived.RemoveListener(OnResponseReceived);
        }
    }

    /// <summary>
    /// Call this to capture passthrough camera and send to LLM with default prompt.
    /// </summary>
    public async void SendWithPassthroughCamera()
    {
        await SendWithPassthroughCamera(defaultPrompt);
    }

    /// <summary>
    /// Capture passthrough camera image and send to LLM with custom prompt.
    /// </summary>
    public async System.Threading.Tasks.Task SendWithPassthroughCamera(string prompt)
    {
        if (llmAgent == null)
        {
            Debug.LogError("LlmClient: LlmAgent not assigned");
            return;
        }

        if (!llmAgent.CanCapture)
        {
            Debug.LogWarning("LlmClient: Passthrough camera not available, sending text only");
        }

        // This will auto-capture passthrough if available
        await llmAgent.SendPromptWithPassthroughImageAsync(prompt);
    }

    /// <summary>
    /// Send text-only prompt (no image).
    /// </summary>
    public async void SendTextOnly(string prompt)
    {
        if (llmAgent == null)
        {
            Debug.LogError("LlmClient: LlmAgent not assigned");
            return;
        }

        await llmAgent.SendTextOnlyAsync(prompt);
    }

    /// <summary>
    /// Send with a specific texture (not passthrough camera).
    /// </summary>
    public async void SendWithImage(string prompt, Texture2D image)
    {
        if (llmAgent == null)
        {
            Debug.LogError("LlmClient: LlmAgent not assigned");
            return;
        }

        await llmAgent.SendPromptAsync(prompt, image);
    }

    private void OnImageCaptured(Texture2D capturedImage)
    {
        Debug.Log($"LlmClient: Image captured ({capturedImage.width}x{capturedImage.height})");
        
        if (capturedImagePreview != null)
        {
            capturedImagePreview.texture = capturedImage;
        }
    }

    private void OnResponseReceived(string response)
    {
        Debug.Log($"LlmClient: Response received: {response}");
        
        if (responseText != null)
        {
            responseText.text = response;
        }
    }
}
