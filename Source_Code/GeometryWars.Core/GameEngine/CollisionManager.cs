using System;
using System.Collections.Generic;
using GeometryWars.MotionEngine;

namespace GeometryWars.GameEngine
{
    /// <summary>Geometric collision tests (no pixel inspection). Touching boundaries count as a collision.</summary>
    public static class CollisionManager
    {
        public static bool CircleCircle(Vector2 a, float ra, Vector2 b, float rb)
        {
            float r = ra + rb; return (a - b).LengthSq <= r * r;
        }

        public static bool CircleRect(Vector2 c, float r, float rx, float ry, float rw, float rh)
        {
            float nx = MathUtil.Clamp(c.X, rx, rx + rw), ny = MathUtil.Clamp(c.Y, ry, ry + rh);
            float dx = c.X - nx, dy = c.Y - ny;
            return dx * dx + dy * dy <= r * r;
        }

        public static float DistToSegmentSq(Vector2 p, Vector2 a, Vector2 b)
        {
            Vector2 ab = b - a; float l2 = ab.LengthSq;
            float t = l2 < 1e-9f ? 0 : MathUtil.Clamp(Vector2.Dot(p - a, ab) / l2, 0, 1);
            return (p - (a + ab * t)).LengthSq;
        }

        public static bool PointInPolygon(Vector2 p, Vector2[] poly)
        {
            bool inside = false;
            for (int i = 0, j = poly.Length - 1; i < poly.Length; j = i++)
            {
                if (((poly[i].Y > p.Y) != (poly[j].Y > p.Y)) &&
                    (p.X < (poly[j].X - poly[i].X) * (p.Y - poly[i].Y) / (poly[j].Y - poly[i].Y) + poly[i].X)) inside = !inside;
            }
            return inside;
        }

        public static bool CirclePolygon(Vector2 c, float r, Vector2[] poly)
        {
            if (PointInPolygon(c, poly)) return true;
            for (int i = 0; i < poly.Length; i++)
                if (DistToSegmentSq(c, poly[i], poly[(i + 1) % poly.Length]) <= r * r) return true;
            return false;
        }

        /// <summary>Separating Axis Theorem for two convex polygons (rotated polygons supported).</summary>
        public static bool PolygonPolygon(Vector2[] a, Vector2[] b)
        {
            return !HasSeparatingAxis(a, b) && !HasSeparatingAxis(b, a);
        }
        static bool HasSeparatingAxis(Vector2[] a, Vector2[] b)
        {
            for (int i = 0; i < a.Length; i++)
            {
                Vector2 e = a[(i + 1) % a.Length] - a[i];
                Vector2 axis = new Vector2(-e.Y, e.X);
                if (axis.LengthSq < 1e-12f) continue;
                float minA = float.MaxValue, maxA = float.MinValue, minB = float.MaxValue, maxB = float.MinValue;
                foreach (var p in a) { float d = Vector2.Dot(p, axis); if (d < minA) minA = d; if (d > maxA) maxA = d; }
                foreach (var p in b) { float d = Vector2.Dot(p, axis); if (d < minB) minB = d; if (d > maxB) maxB = d; }
                if (maxA < minB || maxB < minA) return true;
            }
            return false;
        }

        public static void Bounds(Vector2[] poly, out float minX, out float minY, out float maxX, out float maxY)
        {
            minX = minY = float.MaxValue; maxX = maxY = float.MinValue;
            foreach (var p in poly) { minX = Math.Min(minX, p.X); minY = Math.Min(minY, p.Y); maxX = Math.Max(maxX, p.X); maxY = Math.Max(maxY, p.Y); }
        }
        public static bool AabbOverlap(Vector2 a, float ar, Vector2 b, float br)
        {
            return Math.Abs(a.X - b.X) <= ar + br && Math.Abs(a.Y - b.Y) <= ar + br;
        }
    }

    /// <summary>Uniform-grid broad phase: insert circles, query candidates near a circle.</summary>
    public sealed class SpatialGrid<T>
    {
        readonly float cell; readonly int cols, rows;
        readonly List<KeyValuePair<T, Vector2>>[] cells;
        readonly float originX, originY;
        public SpatialGrid(float originX, float originY, float width, float height, float cellSize)
        {
            this.originX = originX; this.originY = originY; cell = cellSize;
            cols = (int)Math.Ceiling(width / cellSize) + 2; rows = (int)Math.Ceiling(height / cellSize) + 2;
            cells = new List<KeyValuePair<T, Vector2>>[cols * rows];
            for (int i = 0; i < cells.Length; i++) cells[i] = new List<KeyValuePair<T, Vector2>>(4);
        }
        public void Clear() { for (int i = 0; i < cells.Length; i++) cells[i].Clear(); }
        int Idx(float v, float o, int max) { int i = (int)Math.Floor((v - o) / cell) + 1; return i < 0 ? 0 : (i >= max ? max - 1 : i); }
        public void Insert(T item, Vector2 pos, float radius)
        {
            int x0 = Idx(pos.X - radius, originX, cols), x1 = Idx(pos.X + radius, originX, cols);
            int y0 = Idx(pos.Y - radius, originY, rows), y1 = Idx(pos.Y + radius, originY, rows);
            for (int y = y0; y <= y1; y++) for (int x = x0; x <= x1; x++) cells[y * cols + x].Add(new KeyValuePair<T, Vector2>(item, pos));
        }
        public void Query(Vector2 pos, float radius, List<T> result)
        {
            result.Clear();
            int x0 = Idx(pos.X - radius, originX, cols), x1 = Idx(pos.X + radius, originX, cols);
            int y0 = Idx(pos.Y - radius, originY, rows), y1 = Idx(pos.Y + radius, originY, rows);
            for (int y = y0; y <= y1; y++) for (int x = x0; x <= x1; x++)
                foreach (var kv in cells[y * cols + x]) if (!result.Contains(kv.Key)) result.Add(kv.Key);
        }
    }
}
