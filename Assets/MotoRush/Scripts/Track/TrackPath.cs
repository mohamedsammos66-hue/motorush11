// =============================================================================
// TrackPath.cs
// The centre line of the race track.
// A closed Catmull-Rom spline goes through a few control points, then it is
// re-sampled every ~2 m so every sample has: position, tangent (forward),
// right vector and distance from the start line.
// Everything else (road mesh, AI riders, lap counting) uses this class.
// =============================================================================
using System.Collections.Generic;
using UnityEngine;

namespace MotoRush.Track
{
    public class TrackPath
    {
        public readonly List<Vector3> Points = new List<Vector3>();
        public readonly List<Vector3> Tangents = new List<Vector3>();
        public readonly List<Vector3> Rights = new List<Vector3>();

        public float Length { get; private set; }
        public float Spacing { get; private set; }
        public float HalfWidth { get; private set; }
        public int Count => Points.Count;

        public TrackPath(Vector3[] controlPoints, float halfWidth, float sampleSpacing = 2f)
        {
            HalfWidth = halfWidth;

            // 1) Dense polyline through the control points (closed loop).
            var dense = new List<Vector3>();
            int n = controlPoints.Length;
            const int stepsPerSegment = 24;
            for (int i = 0; i < n; i++)
            {
                Vector3 p0 = controlPoints[(i - 1 + n) % n];
                Vector3 p1 = controlPoints[i];
                Vector3 p2 = controlPoints[(i + 1) % n];
                Vector3 p3 = controlPoints[(i + 2) % n];
                for (int s = 0; s < stepsPerSegment; s++)
                    dense.Add(CatmullRom(p0, p1, p2, p3, s / (float)stepsPerSegment));
            }

            // 2) Cumulative length of the dense polyline (including the closing segment).
            var cumulative = new float[dense.Count + 1];
            for (int i = 0; i < dense.Count; i++)
                cumulative[i + 1] = cumulative[i] + Vector3.Distance(dense[i], dense[(i + 1) % dense.Count]);
            Length = cumulative[dense.Count];

            // 3) Re-sample at equal spacing so "distance along the track" is easy to use.
            int count = Mathf.Max(8, Mathf.RoundToInt(Length / sampleSpacing));
            Spacing = Length / count;
            int seg = 0;
            for (int k = 0; k < count; k++)
            {
                float target = k * Spacing;
                while (seg < dense.Count - 1 && cumulative[seg + 1] < target) seg++;
                float segLen = cumulative[seg + 1] - cumulative[seg];
                float t = segLen > 0.0001f ? (target - cumulative[seg]) / segLen : 0f;
                Points.Add(Vector3.Lerp(dense[seg], dense[(seg + 1) % dense.Count], t));
            }

            // 4) Tangent (forward) and right vectors for every sample.
            for (int k = 0; k < count; k++)
            {
                Vector3 forward = (Points[(k + 1) % count] - Points[(k - 1 + count) % count]);
                forward.y = 0f;
                forward.Normalize();
                Tangents.Add(forward);
                // Unity is left-handed: Cross(up, forward) points to the right.
                Rights.Add(Vector3.Cross(Vector3.up, forward).normalized);
            }
        }

        /// <summary>Standard uniform Catmull-Rom interpolation between p1 and p2.</summary>
        public static Vector3 CatmullRom(Vector3 p0, Vector3 p1, Vector3 p2, Vector3 p3, float t)
        {
            float t2 = t * t, t3 = t2 * t;
            return 0.5f * ((2f * p1) + (-p0 + p2) * t + (2f * p0 - 5f * p1 + 4f * p2 - p3) * t2 +
                           (-p0 + 3f * p1 - 3f * p2 + p3) * t3);
        }

        /// <summary>Position, forward and right vectors at any distance (wraps around the loop).</summary>
        public void GetFrame(float distance, out Vector3 position, out Vector3 forward, out Vector3 right)
        {
            float d = Mathf.Repeat(distance, Length);
            float f = d / Spacing;
            int i = Mathf.FloorToInt(f) % Count;
            int j = (i + 1) % Count;
            float t = f - Mathf.Floor(f);
            position = Vector3.Lerp(Points[i], Points[j], t);
            forward = Vector3.Lerp(Tangents[i], Tangents[j], t).normalized;
            right = Vector3.Cross(Vector3.up, forward).normalized;
        }

        public Vector3 GetPosition(float distance, float lateralOffset = 0f)
        {
            GetFrame(distance, out var p, out _, out var r);
            return p + r * lateralOffset;
        }

        /// <summary>
        /// Finds where a world position is on the track.
        /// Returns distance along the track (0..Length) and the sideways offset.
        /// 'hint' is the last known sample index; it makes the search fast.
        /// </summary>
        public float Project(Vector3 worldPos, ref int hint, out float lateral)
        {
            int best = FindClosestIndex(worldPos, hint);
            hint = best;
            Vector3 delta = worldPos - Points[best];
            delta.y = 0f;
            float along = Vector3.Dot(delta, Tangents[best]);
            lateral = Vector3.Dot(delta, Rights[best]);
            return Mathf.Repeat(best * Spacing + along, Length);
        }

        private int FindClosestIndex(Vector3 pos, int hint)
        {
            int best = -1;
            float bestSqr = float.MaxValue;
            if (hint >= 0 && hint < Count)
            {
                // Search only near the previous position (fast path).
                const int window = 40;
                for (int o = -window; o <= window; o++)
                {
                    int k = (hint + o + Count) % Count;
                    float sq = FlatSqr(pos, Points[k]);
                    if (sq < bestSqr) { bestSqr = sq; best = k; }
                }
                if (bestSqr < 30f * 30f) return best;
            }
            // Full search (first frame or after a respawn).
            bestSqr = float.MaxValue;
            for (int k = 0; k < Count; k++)
            {
                float sq = FlatSqr(pos, Points[k]);
                if (sq < bestSqr) { bestSqr = sq; best = k; }
            }
            return best;
        }

        private static float FlatSqr(Vector3 a, Vector3 b)
        {
            float dx = a.x - b.x, dz = a.z - b.z;
            return dx * dx + dz * dz;
        }

        /// <summary>How much the track turns (degrees) between 'distance' and 'distance + lookAhead'. Signed: + = right turn.</summary>
        public float TurnAngle(float distance, float lookAhead)
        {
            GetFrame(distance, out _, out var f1, out _);
            GetFrame(distance + lookAhead, out _, out var f2, out _);
            return Vector3.SignedAngle(f1, f2, Vector3.up);
        }

        /// <summary>Distance (flat) from a point to the nearest track sample, checking every 'step' samples.</summary>
        public float DistanceToCenterLine(Vector3 pos, int step = 3)
        {
            float best = float.MaxValue;
            for (int k = 0; k < Count; k += step)
                best = Mathf.Min(best, FlatSqr(pos, Points[k]));
            return Mathf.Sqrt(best);
        }

        public Bounds GetBounds()
        {
            var b = new Bounds(Points[0], Vector3.zero);
            foreach (var p in Points) b.Encapsulate(p);
            return b;
        }
    }
}
