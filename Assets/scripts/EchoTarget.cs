using UnityEngine;

namespace BatEcho
{
    public enum EchoSurfaceType
    {
        Rock,
        Pillar,
        Hazard,
        Moth,
        ExitBeacon
    }

    /// <summary>
    /// Marks any solid collider so sonar pulses know how to color and respond to hits.
    /// </summary>
    public class EchoTarget : MonoBehaviour
    {
        public EchoSurfaceType surfaceType = EchoSurfaceType.Rock;
        [Range(0.5f, 2.5f)]
        public float dotBrightness = 1.0f;
        [Range(0.6f, 2.2f)]
        public float dotSizeScale = 1.0f;
    }
}
