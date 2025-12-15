using UnityEngine;
using UnityEngine.Events;

/// <summary>
/// Handles MicroGesture events from hand tracking.
/// 
/// Setup:
/// 1. Create child GameObjects "LeftHandGestures" and "RightHandGestures"
/// 2. Add OVRMicrogestureEventSource to each
/// 3. Assign the OVRHand references on each source
/// 4. Drag the sources to this component's fields
/// </summary>
public class MicroGestureHandler : MonoBehaviour
{
    private const string TAG = "XrAiAndroidYolo:MicroGesture";

    [Header("Gesture Sources (create in scene with OVRMicrogestureEventSource)")]
    [SerializeField] private OVRMicrogestureEventSource _leftGestureSource;
    [SerializeField] private OVRMicrogestureEventSource _rightGestureSource;

    [Header("Events")]
    [Tooltip("Fired when a thumb tap is detected on either hand")]
    public UnityEvent<OVRHand.Hand> OnThumbTap;
    
    [Tooltip("Fired when a thumb swipe left is detected")]
    public UnityEvent<OVRHand.Hand> OnSwipeLeft;
    
    [Tooltip("Fired when a thumb swipe right is detected")]
    public UnityEvent<OVRHand.Hand> OnSwipeRight;
    
    [Tooltip("Fired when a thumb swipe forward is detected")]
    public UnityEvent<OVRHand.Hand> OnSwipeForward;
    
    [Tooltip("Fired when a thumb swipe backward is detected")]
    public UnityEvent<OVRHand.Hand> OnSwipeBackward;

    private void Awake()
    {
        // Initialize events if null
        OnThumbTap ??= new UnityEvent<OVRHand.Hand>();
        OnSwipeLeft ??= new UnityEvent<OVRHand.Hand>();
        OnSwipeRight ??= new UnityEvent<OVRHand.Hand>();
        OnSwipeForward ??= new UnityEvent<OVRHand.Hand>();
        OnSwipeBackward ??= new UnityEvent<OVRHand.Hand>();
    }

    private void Start()
    {
        // Subscribe to gesture events
        if (_leftGestureSource != null && _leftGestureSource.GestureRecognizedEvent != null)
        {
            _leftGestureSource.GestureRecognizedEvent.AddListener(gesture => HandleGesture(gesture, OVRHand.Hand.HandLeft));
            Debug.Log($"{TAG} Subscribed to left hand gestures");
        }
        else
        {
            Debug.LogWarning($"{TAG} Left gesture source not configured");
        }

        if (_rightGestureSource != null && _rightGestureSource.GestureRecognizedEvent != null)
        {
            _rightGestureSource.GestureRecognizedEvent.AddListener(gesture => HandleGesture(gesture, OVRHand.Hand.HandRight));
            Debug.Log($"{TAG} Subscribed to right hand gestures");
        }
        else
        {
            Debug.LogWarning($"{TAG} Right gesture source not configured");
        }
    }

    private void HandleGesture(OVRHand.MicrogestureType gesture, OVRHand.Hand handType)
    {
        Debug.Log($"{TAG} Detected {gesture} on {handType} hand");

        switch (gesture)
        {
            case OVRHand.MicrogestureType.ThumbTap:
                OnThumbTapDetected(handType);
                break;
            case OVRHand.MicrogestureType.SwipeLeft:
                OnSwipeLeftDetected(handType);
                break;
            case OVRHand.MicrogestureType.SwipeRight:
                OnSwipeRightDetected(handType);
                break;
            case OVRHand.MicrogestureType.SwipeForward:
                OnSwipeForwardDetected(handType);
                break;
            case OVRHand.MicrogestureType.SwipeBackward:
                OnSwipeBackwardDetected(handType);
                break;
        }
    }

    #region Gesture Action Stubs

    /// <summary>
    /// Called when a thumb tap is detected.
    /// </summary>
    protected virtual void OnThumbTapDetected(OVRHand.Hand hand)
    {
        Debug.Log($"{TAG} Thumb tap action triggered on {hand} hand");
        OnThumbTap?.Invoke(hand);
    }

    /// <summary>
    /// Called when a swipe left is detected.
    /// </summary>
    protected virtual void OnSwipeLeftDetected(OVRHand.Hand hand)
    {
        Debug.Log($"{TAG} Swipe left action triggered on {hand} hand");
        OnSwipeLeft?.Invoke(hand);
    }

    /// <summary>
    /// Called when a swipe right is detected.
    /// </summary>
    protected virtual void OnSwipeRightDetected(OVRHand.Hand hand)
    {
        Debug.Log($"{TAG} Swipe right action triggered on {hand} hand");
        OnSwipeRight?.Invoke(hand);
    }

    /// <summary>
    /// Called when a swipe forward is detected.
    /// </summary>
    protected virtual void OnSwipeForwardDetected(OVRHand.Hand hand)
    {
        Debug.Log($"{TAG} Swipe forward action triggered on {hand} hand");
        OnSwipeForward?.Invoke(hand);
    }

    /// <summary>
    /// Called when a swipe backward is detected.
    /// </summary>
    protected virtual void OnSwipeBackwardDetected(OVRHand.Hand hand)
    {
        Debug.Log($"{TAG} Swipe backward action triggered on {hand} hand");
        OnSwipeBackward?.Invoke(hand);
    }

    #endregion

    private void OnDestroy()
    {
        if (_leftGestureSource != null && _leftGestureSource.GestureRecognizedEvent != null)
        {
            _leftGestureSource.GestureRecognizedEvent.RemoveAllListeners();
        }
        if (_rightGestureSource != null && _rightGestureSource.GestureRecognizedEvent != null)
        {
            _rightGestureSource.GestureRecognizedEvent.RemoveAllListeners();
        }
    }
}
