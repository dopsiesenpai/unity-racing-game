using UnityEngine;

public enum RoadSound { Asphalt, Gravel, Wet, Curb }

// Place on the collider or its parent. Each wheel resolves its own contact.
public sealed class CarAudioSurface : MonoBehaviour
{
    public RoadSound surface;
}
