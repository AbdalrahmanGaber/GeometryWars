using System.Collections.Generic;
using GeometryWars.GraphicsEngine;

namespace GeometryWars.Transformations
{
    /// <summary>Fluent composer: operations are applied in the order called (each new op multiplies on the left).</summary>
    public sealed class Transformation2D
    {
        public Matrix3x3 Current { get; private set; }
        public double PivotX, PivotY;
        public readonly List<string> Steps = new List<string>();
        public Transformation2D() { Current = Matrix3x3.Identity; }
        public Transformation2D(double pivotX, double pivotY) : this() { PivotX = pivotX; PivotY = pivotY; }

        Transformation2D Add(Matrix3x3 m, string name, bool pivoted)
        {
            Current = (pivoted ? Matrix3x3.AboutPivot(m, PivotX, PivotY) : m) * Current;
            Steps.Add(name);
            return this;
        }
        public Transformation2D Translate(double tx, double ty) { return Add(Matrix3x3.Translation(tx, ty), "Translate(" + tx + "," + ty + ")", false); }
        public Transformation2D Scale(double sx, double sy) { return Add(Matrix3x3.Scaling(sx, sy), "Scale(" + sx + "," + sy + ") about pivot", true); }
        public Transformation2D Rotate(double rad) { return Add(Matrix3x3.Rotation(rad), "Rotate(" + (rad * 180 / System.Math.PI).ToString("0.##") + " deg) about pivot", true); }
        public Transformation2D RotateDegrees(double deg) { return Rotate(deg * System.Math.PI / 180.0); }
        public Transformation2D ReflectHorizontal() { return Add(Matrix3x3.ReflectionHorizontal(), "Reflect horizontal axis about pivot", true); }
        public Transformation2D ReflectVertical() { return Add(Matrix3x3.ReflectionVertical(), "Reflect vertical axis about pivot", true); }
        public Transformation2D ShearX(double shx) { return Add(Matrix3x3.ShearHorizontal(shx), "ShearX(" + shx + ") about pivot", true); }
        public Transformation2D ShearY(double shy) { return Add(Matrix3x3.ShearVertical(shy), "ShearY(" + shy + ") about pivot", true); }
        public void Reset() { Current = Matrix3x3.Identity; Steps.Clear(); }
    }

    public static class GeometryTransformer
    {
        /// <summary>Returns a NEW array; the input vertices are never modified.</summary>
        public static PointD[] Transform(IList<PointD> original, Matrix3x3 m)
        {
            var r = new PointD[original.Count];
            for (int i = 0; i < r.Length; i++) r[i] = m.Apply(original[i]);
            return r;
        }
        public static PointD[] RegularPolygon(int sides, double radius, double rotation = 0)
        {
            var r = new PointD[sides];
            for (int i = 0; i < sides; i++)
            {
                double a = rotation + i * 2 * System.Math.PI / sides;
                r[i] = new PointD(System.Math.Cos(a) * radius, System.Math.Sin(a) * radius);
            }
            return r;
        }
        public static PointD[] Triangle(double length, double halfWidth)
        {
            return new[] { new PointD(length, 0), new PointD(-length * 0.7, -halfWidth), new PointD(-length * 0.3, 0), new PointD(-length * 0.7, halfWidth) };
        }
    }
}
