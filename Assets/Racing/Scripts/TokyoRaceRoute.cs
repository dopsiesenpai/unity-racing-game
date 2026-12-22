using UnityEngine;

public sealed class TokyoRaceRoute : ScriptableObject
{
    [SerializeField] private Vector3[] center;
    [SerializeField] private Vector3[] line;
    [SerializeField] private float[] limitKph;
    [SerializeField] private float length;

    public Vector3[] Center => center;
    public Vector3[] Line => line;
    public float[] LimitKph => limitKph;
    public float Length => length;

    public int Nearest(Vector3 position)
    {
        position.y = 0;
        float best = float.PositiveInfinity;
        int nearest = 0;
        for (int index = 0; index < center.Length; index++)
        {
            float square = (center[index] - position).sqrMagnitude;
            if (square < best)
            {
                best = square;
                nearest = index;
            }
        }
        return nearest;
    }
}
