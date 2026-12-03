using System;
using System.Text;
using GeometryWars.GraphicsEngine;

namespace GeometryWars.Transformations
{
    /// <summary>3x3 homogeneous 2D transformation matrix, column-vector convention: p' = M * [x y 1]^T.</summary>
    public sealed class Matrix3x3
    {
        public readonly double[,] M = new double[3, 3];
        public Matrix3x3() { M[0, 0] = M[1, 1] = M[2, 2] = 1; }
        public Matrix3x3(double a, double b, double c, double d, double e, double f, double g, double h, double i)
        {
            M[0, 0] = a; M[0, 1] = b; M[0, 2] = c; M[1, 0] = d; M[1, 1] = e; M[1, 2] = f; M[2, 0] = g; M[2, 1] = h; M[2, 2] = i;
        }
        public static Matrix3x3 Identity { get { return new Matrix3x3(); } }

        /// <summary>this * other : applies 'other' first, then 'this'.</summary>
        public Matrix3x3 Multiply(Matrix3x3 o)
        {
            var r = new Matrix3x3(0, 0, 0, 0, 0, 0, 0, 0, 0);
            for (int i = 0; i < 3; i++) for (int j = 0; j < 3; j++)
                { double s = 0; for (int k = 0; k < 3; k++) s += M[i, k] * o.M[k, j]; r.M[i, j] = s; }
            return r;
        }
        public static Matrix3x3 operator *(Matrix3x3 a, Matrix3x3 b) { return a.Multiply(b); }

        public void Apply(double x, double y, out double ox, out double oy)
        {
            ox = M[0, 0] * x + M[0, 1] * y + M[0, 2];
            oy = M[1, 0] * x + M[1, 1] * y + M[1, 2];
            double w = M[2, 0] * x + M[2, 1] * y + M[2, 2];
            if (Math.Abs(w) > 1e-12 && Math.Abs(w - 1) > 1e-12) { ox /= w; oy /= w; }
        }
        public PointD Apply(PointD p) { double x, y; Apply(p.X, p.Y, out x, out y); return new PointD(x, y); }

        public double Determinant()
        {
            return M[0, 0] * (M[1, 1] * M[2, 2] - M[1, 2] * M[2, 1]) - M[0, 1] * (M[1, 0] * M[2, 2] - M[1, 2] * M[2, 0]) + M[0, 2] * (M[1, 0] * M[2, 1] - M[1, 1] * M[2, 0]);
        }
        public bool ApproxEquals(Matrix3x3 o, double eps = 1e-9)
        {
            for (int i = 0; i < 3; i++) for (int j = 0; j < 3; j++) if (Math.Abs(M[i, j] - o.M[i, j]) > eps) return false;
            return true;
        }
        public string ToText()
        {
            var sb = new StringBuilder();
            for (int i = 0; i < 3; i++)
            {
                sb.Append("| ");
                for (int j = 0; j < 3; j++) sb.Append(M[i, j].ToString("0.000").PadLeft(8));
                sb.Append(" |\n");
            }
            return sb.ToString();
        }

        // ----- elementary matrices -----
        public static Matrix3x3 Translation(double tx, double ty) { return new Matrix3x3(1, 0, tx, 0, 1, ty, 0, 0, 1); }
        public static Matrix3x3 Scaling(double sx, double sy) { return new Matrix3x3(sx, 0, 0, 0, sy, 0, 0, 0, 1); }
        public static Matrix3x3 Rotation(double rad) { double c = Math.Cos(rad), s = Math.Sin(rad); return new Matrix3x3(c, -s, 0, s, c, 0, 0, 0, 1); }
        /// <summary>Reflection across the horizontal axis (y -> -y).</summary>
        public static Matrix3x3 ReflectionHorizontal() { return new Matrix3x3(1, 0, 0, 0, -1, 0, 0, 0, 1); }
        /// <summary>Reflection across the vertical axis (x -> -x).</summary>
        public static Matrix3x3 ReflectionVertical() { return new Matrix3x3(-1, 0, 0, 0, 1, 0, 0, 0, 1); }
        /// <summary>x' = x + shx*y</summary>
        public static Matrix3x3 ShearHorizontal(double shx) { return new Matrix3x3(1, shx, 0, 0, 1, 0, 0, 0, 1); }
        /// <summary>y' = y + shy*x</summary>
        public static Matrix3x3 ShearVertical(double shy) { return new Matrix3x3(1, 0, 0, shy, 1, 0, 0, 0, 1); }

        /// <summary>T(pivot) * m * T(-pivot): applies m about an arbitrary pivot point.</summary>
        public static Matrix3x3 AboutPivot(Matrix3x3 m, double px, double py)
        {
            return Translation(px, py) * m * Translation(-px, -py);
        }
    }
}
