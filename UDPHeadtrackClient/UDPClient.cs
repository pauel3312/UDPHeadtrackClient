using System;
using System.Net;
using System.Net.Sockets;
using UnityEngine;

namespace UHTC;

/// <summary>
/// UDP client that receives head tracking data from Opentrack's UDP output.
/// Follows the same polling model as TrackIR's Client: data is only read on demand
/// via <see cref="UpdatePose"/>, not in the background.
/// </summary>
public class UDPClient : IDisposable
{
    // Opentrack UDP protocol: 6 doubles (48 bytes) in little-endian order:
    // X, Y, Z, Yaw, Pitch, Roll
    private const int PacketSize = 48;
    private const int DoubleSize = 8;
    
    private readonly UdpClient _udpClient;
    private IPEndPoint _remoteEndpoint;
    
    /// <summary>
    ///     Latest valid pose received
    /// </summary>
    public Pose LatestPose { get; private set; }
    
    /// <summary>
    /// Creates a new UDP client bound to the specified address and port.
    /// </summary>
    /// <param name="address">The local address to bind to (e.g., "0.0.0.0" for all interfaces).</param>
    /// <param name="port">The port to listen on (e.g., 4242).</param>
    public UDPClient(string address, int port)
    {
        _udpClient = new UdpClient(new IPEndPoint(IPAddress.Parse(address), port));
        _remoteEndpoint = new IPEndPoint(IPAddress.Any, 0);
        LatestPose = Pose.Identity;
    }
    
    /// <summary>
    /// Polls for new UDP data and updates the latest pose if available.
    /// This is the equivalent of TrackIR's Client.UpdatePose().
    /// It reads only the most recent packet available, discarding any older buffered packets.
    /// </summary>
    /// <returns>True if new pose data was received; otherwise false.</returns>
    public bool UpdatePose()
    {
        if (_udpClient.Available < PacketSize)
            return false;
        
        // Drain all available data and keep only the latest packet.
        // This mimics the TrackIR behaviour where only the latest frame matters.
        byte[]? data = null;
        while (_udpClient.Available >= PacketSize)
        {
            data = _udpClient.Receive(ref _remoteEndpoint);
        }
        
        if (data == null || data.Length < PacketSize)
            return false;
        
        // Parse the 6 doubles: X, Y, Z, Yaw, Pitch, Roll
        var x = BitConverter.ToDouble(data, 0);
        var y = BitConverter.ToDouble(data, DoubleSize);
        var z = BitConverter.ToDouble(data, DoubleSize * 2);
        var yaw = BitConverter.ToDouble(data, DoubleSize * 3);
        var pitch = BitConverter.ToDouble(data, DoubleSize * 4);
        var roll = BitConverter.ToDouble(data, DoubleSize * 5);
        
        // Convert to Pose (positions in centimeters, rotations as Euler angles in degrees)
        LatestPose = new Pose(
            new Vector3((float)(x / 100), (float)(y / 100), (float)(z / 100)),
            Quaternion.Euler(-(float)pitch, (float)yaw, (float)roll)
        );
        
        return true;
    }
    
    /// <inheritdoc />
    public void Dispose()
    {
        _udpClient.Close();
    }
    
    /// <summary>
    /// Represents a head tracking pose with position and orientation.
    /// </summary>
    public struct Pose
    {
        /// <summary>
        ///     Default pose: centered view
        /// </summary>
        public static Pose Identity => new(Vector3.zero, Quaternion.identity);
        
        /// <summary>
        ///     Position vector
        /// </summary>
        public Vector3 PositionMeters;
        
        /// <summary>
        ///     Rotation quaternion
        /// </summary>
        public Quaternion Orientation;
        
        /// <summary>
        ///     Main constructor for class.
        /// </summary>
        /// <param name="position"></param>
        /// <param name="orientation"></param>
        public Pose(Vector3 position, Quaternion orientation)
        {
            PositionMeters = position;
            Orientation = orientation;
        }
    }
}