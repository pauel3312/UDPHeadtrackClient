using System;
using UnityEngine;

namespace UHTC;

/// <summary>
/// Head tracker that receives data from Opentrack's UDP output protocol.
/// Mirrors the TrackIRComponent behavior: polls only when <see cref="GetHeadTrackerOffset"/> is called,
/// with stale data timeout and smooth recentering support.
/// </summary>
public class UDPHeadTracker : MonoBehaviour, IHeadTracker
{
    /// <summary>
    ///     UDP address to bind
    /// </summary>
    public string udpAddress = "0.0.0.0";
    
    /// <summary>
    ///     UDP port to bind
    /// </summary>
    public int udpPort = 4242;
    
    /// <summary>
    ///     Timeout to lost tracking in seconds
    /// </summary>
    public float trackingLostTimeoutSeconds = 3f;
    
    /// <summary>
    /// 
    /// </summary>
    public float trackingLostRecenterDurationSeconds = 1f;

    private UDPClient? _udpClient;
    private UDPClient.Pose _lastGoodPose;
    private bool _hasReceivedGoodPose;
    private float _staleDataDuration;

    private Vector3 _centerPosition = Vector3.zero;
    private Quaternion _centerOrientation = Quaternion.identity;

    private static UDPHeadTracker? _instance;

    /// <summary>
    /// Singleton accessor — creates the tracker on first access.
    /// </summary>
    public static UDPHeadTracker Instance
    {
        get
        {
            if (_instance != null) return _instance;
            var go = new GameObject("UDP Head Tracker");
            _instance = go.AddComponent<UDPHeadTracker>();
            _instance.udpAddress = "0.0.0.0";
            _instance.udpPort = 4242;
            _instance.trackingLostTimeoutSeconds = 1f;
            _instance.trackingLostRecenterDurationSeconds = 0.5f;
            DontDestroyOnLoad(go);
            return _instance;
        }
    }

    private void Awake()
    {
        InitializeUdp();
    }

    private void OnApplicationQuit()
    {
        ShutDownUdp();
    }

    private void InitializeUdp()
    {
        try
        {
            Debug.Log($"Initializing UDP head tracker on {udpAddress}:{udpPort}");
            _udpClient = new UDPClient(udpAddress, udpPort);
        }
        catch (System.Net.Sockets.SocketException ex)
        {
            Debug.LogWarning($"UDP socket could not be bound to {udpAddress}:{udpPort}. Is another process using this port?");
            Debug.LogException(ex);
        }
        catch (Exception ex)
        {
            Debug.LogWarning("UDP head tracker initialization failed.");
            Debug.LogException(ex);
        }
    }

    private void ShutDownUdp()
    {
        _udpClient?.Dispose();
        _udpClient = null;
    }
    
    /// <inheritdoc />
    public Tuple<Vector3, Quaternion> GetHeadTrackerOffset(Vector3 basePosition, Quaternion baseOrientation)
    {
        // Default: return base values if no client
        if (_udpClient == null)
            return new Tuple<Vector3, Quaternion>(basePosition, baseOrientation);

        // Poll for new data (only reads when called, not in background)
        bool hasNewData;
        try
        {
            hasNewData = _udpClient.UpdatePose();
        }
        catch (Exception ex)
        {
            Debug.LogError("UDPClient.UpdatePose threw an exception.");
            Debug.LogException(ex);
            ShutDownUdp();
            return new Tuple<Vector3, Quaternion>(basePosition, baseOrientation);
        }

        var latestPose = _udpClient.LatestPose;

        // Convert pose to offset relative to center
        var position = latestPose.PositionMeters;
        var orientation = latestPose.Orientation;

        var centerInv = Quaternion.Inverse(_centerOrientation);
        var offsetPosition = centerInv * (position - _centerPosition);
        var offsetOrientation = centerInv * orientation;

        var result = new Tuple<Vector3, Quaternion>(offsetPosition, offsetOrientation);

        if (hasNewData)
        {
            _staleDataDuration = 0f;
            _lastGoodPose = latestPose;
            _hasReceivedGoodPose = true;
        }
        else
        {
            _staleDataDuration += Time.deltaTime;
            
            if (!(_staleDataDuration > trackingLostTimeoutSeconds)) return result;
            // Smoothly interpolate back to base position when tracking is lost
            var t = Mathf.SmoothStep(
                0f, 1f,
                Mathf.Clamp01((_staleDataDuration - trackingLostTimeoutSeconds) / trackingLostRecenterDurationSeconds)
            );
            result = new Tuple<Vector3, Quaternion>(
                Vector3.Lerp(offsetPosition, basePosition, t),
                Quaternion.Slerp(offsetOrientation, baseOrientation, t)
            );
        }

        return result;
    }
    
    /// <inheritdoc />
    public void Recenter()
    {
        if (!_hasReceivedGoodPose)
            return;

        _centerPosition = -_lastGoodPose.PositionMeters;
        _centerOrientation = Quaternion.Inverse(_lastGoodPose.Orientation);
    }
}