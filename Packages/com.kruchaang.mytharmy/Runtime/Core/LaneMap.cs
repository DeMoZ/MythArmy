using UnityEngine;

namespace MythArmy
{
    public class LaneMap
    {
        readonly Vector2[] points;
        readonly float[] ends;

        public float Length { get; }

        public LaneMap(Vector2[] points)
        {
            this.points = points;
            ends = new float[points.Length];
            float sum = 0f;
            for (int i = 1; i < points.Length; i++)
            {
                sum += Vector2.Distance(points[i - 1], points[i]);
                ends[i] = sum;
            }

            Length = sum;
        }

        public LaneMap(MapSettings map) : this(map.Points)
        {
        }

        public Vector2 PointAt(float t)
        {
            int s = Segment(t, out float d);
            float start = ends[s];
            float len = ends[s + 1] - start;
            float k = len > 0f ? (d - start) / len : 0f;
            return Vector2.Lerp(points[s], points[s + 1], k);
        }

        public Vector2 DirectionAt(float t)
        {
            int s = Segment(t, out _);
            return (points[s + 1] - points[s]).normalized;
        }

        int Segment(float t, out float distance)
        {
            distance = Mathf.Clamp01(t) * Length;
            int s = 0;
            while (s < points.Length - 2 && distance >= ends[s + 1])
            {
                s++;
            }

            return s;
        }
    }
}
