using UnityEngine;

namespace Yanki.Core
{
    public enum EchoSurfaceType
    {
        Environment,
        Nest,
        Treasure,
        Owl,
        ExitGate,
        SprayMist
    }

    /// <summary>
    /// Marks any collider in a dark level so echolocation rays know how to color its dots.
    /// </summary>
    public class EchoTarget : MonoBehaviour
    {
        public EchoSurfaceType surfaceType = EchoSurfaceType.Environment;
        [Range(0.5f, 2.5f)]
        public float dotBrightness = 1.0f;
        [Range(0.6f, 2.2f)]
        public float dotSizeScale = 1.0f;
        public bool useCustomColor = false;
        public Color customColor = Color.white;
    }
}
