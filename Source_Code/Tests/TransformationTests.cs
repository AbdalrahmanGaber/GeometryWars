using System;
using System.Linq;
using GeometryWars.GraphicsEngine;
using GeometryWars.Transformations;
using Xunit;

namespace GeometryWars.Tests
{
    public class TransformationTests
    {
        const double E = 1e-9;
        static void Near(PointD p, double x, double y) { Assert.True(Math.Abs(p.X - x) < 1e-7 && Math.Abs(p.Y - y) < 1e-7, "got (" + p.X + "," + p.Y + ") expected (" + x + "," + y + ")"); }

        [Fact] public void Translation() { Near(Matrix3x3.Translation(3, -2).Apply(new PointD(1, 1)), 4, -1); }
        [Fact] public void Scaling() { Near(Matrix3x3.Scaling(2, 3).Apply(new PointD(4, 5)), 8, 15); }
        [Fact] public void Rotation90() { Near(Matrix3x3.Rotation(Math.PI / 2).Apply(new PointD(1, 0)), 0, 1); Near(Matrix3x3.Rotation(Math.PI).Apply(new PointD(2, 3)), -2, -3); }
        [Fact] public void Reflections() { Near(Matrix3x3.ReflectionHorizontal().Apply(new PointD(3, 4)), 3, -4); Near(Matrix3x3.ReflectionVertical().Apply(new PointD(3, 4)), -3, 4); }
        [Fact] public void Shearing() { Near(Matrix3x3.ShearHorizontal(2).Apply(new PointD(1, 3)), 7, 3); Near(Matrix3x3.ShearVertical(0.5).Apply(new PointD(4, 1)), 4, 3); }

        [Fact]
        public void ArbitraryPivot_PivotIsFixedPoint_AndOthersRotateAroundIt()
        {
            var m = Matrix3x3.AboutPivot(Matrix3x3.Rotation(Math.PI / 2), 10, 10);
            Near(m.Apply(new PointD(10, 10)), 10, 10); Near(m.Apply(new PointD(15, 10)), 10, 15);
            var s = Matrix3x3.AboutPivot(Matrix3x3.Scaling(2, 2), 4, 4); Near(s.Apply(new PointD(4, 4)), 4, 4); Near(s.Apply(new PointD(5, 5)), 6, 6);
            var rf = Matrix3x3.AboutPivot(Matrix3x3.ReflectionVertical(), 5, 0); Near(rf.Apply(new PointD(7, 3)), 3, 3);
            var sh = Matrix3x3.AboutPivot(Matrix3x3.ShearHorizontal(1), 0, 2); Near(sh.Apply(new PointD(0, 2)), 0, 2); Near(sh.Apply(new PointD(0, 4)), 2, 4);
        }

        [Fact]
        public void MatrixMultiplication_IdentityAssociativeNonCommutative()
        {
            var a = Matrix3x3.Translation(2, 3); var b = Matrix3x3.Rotation(0.7); var c = Matrix3x3.Scaling(2, 0.5);
            Assert.True((a * Matrix3x3.Identity).ApproxEquals(a)); Assert.True((Matrix3x3.Identity * a).ApproxEquals(a));
            Assert.True(((a * b) * c).ApproxEquals(a * (b * c)));
            Assert.False((a * b).ApproxEquals(b * a));
            var ab = a * b; var p = new PointD(1.5, -2); var step = a.Apply(b.Apply(p)); var comb = ab.Apply(p); Near(comb, step.X, step.Y);   // product == applying right matrix first
            Assert.Equal(1, Matrix3x3.Identity.Determinant(), 9); Assert.Equal(6, Matrix3x3.Scaling(2, 3).Determinant(), 9); Assert.Equal(1, Matrix3x3.Rotation(1.3).Determinant(), 9);
            Assert.True((Matrix3x3.Translation(5, 7) * Matrix3x3.Translation(-5, -7)).ApproxEquals(Matrix3x3.Identity));
        }

        [Fact]
        public void Combined_Transformation2D_MatchesManualOrder_AndReset()
        {
            var t = new Transformation2D(5, 5); t.Scale(2, 2).RotateDegrees(90).Translate(10, 0);
            var manual = Matrix3x3.Translation(10, 0) * Matrix3x3.AboutPivot(Matrix3x3.Rotation(Math.PI / 2), 5, 5) * Matrix3x3.AboutPivot(Matrix3x3.Scaling(2, 2), 5, 5);
            Assert.True(t.Current.ApproxEquals(manual, 1e-9)); Assert.Equal(3, t.Steps.Count);
            t.Reset(); Assert.True(t.Current.ApproxEquals(Matrix3x3.Identity)); Assert.Empty(t.Steps);
        }

        [Fact]
        public void GeometryTransformer_PreservesOriginalCoordinates()
        {
            var orig = GeometryTransformer.RegularPolygon(5, 10); var copy = orig.ToArray();
            var res = GeometryTransformer.Transform(orig, Matrix3x3.Translation(100, 100) * Matrix3x3.Rotation(1));
            Assert.Equal(copy.Select(p => (p.X, p.Y)), orig.Select(p => (p.X, p.Y)));
            Assert.NotSame(orig, res); Assert.Equal(orig.Length, res.Length);
            // distances to centroid preserved by rotation + translation
            double cx = res.Average(p => p.X), cy = res.Average(p => p.Y);
            foreach (var p in res) Assert.Equal(10, Math.Sqrt((p.X - cx) * (p.X - cx) + (p.Y - cy) * (p.Y - cy)), 6);
        }

        [Fact]
        public void RegularPolygon_VertexCount_And_Radius()
        {
            foreach (int n in new[] { 3, 4, 6, 8 }) { var p = GeometryTransformer.RegularPolygon(n, 7); Assert.Equal(n, p.Length); Assert.All(p, v => Assert.Equal(7, Math.Sqrt(v.X * v.X + v.Y * v.Y), 9)); }
        }
    }
}
