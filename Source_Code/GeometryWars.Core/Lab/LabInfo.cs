using System.Collections.Generic;

namespace GeometryWars.Lab
{
    public class AlgoInfo
    {
        public string Name, Principle, HowItWorks, Decision, Complexity, Advantages, Disadvantages, GameUse;
    }

    public static class LabInfo
    {
        public static readonly Dictionary<LabAlgo, AlgoInfo> All = new Dictionary<LabAlgo, AlgoInfo>
        {
            { LabAlgo.DDA, new AlgoInfo {
                Name = "DDA LINE (DIGITAL DIFFERENTIAL ANALYZER)",
                Principle = "A line y=mx+b is sampled at unit steps along its longer axis. Each step adds a constant increment: xInc=dx/steps, yInc=dy/steps with steps=max(|dx|,|dy|).",
                HowItWorks = "Start at (x1,y1). Repeat steps+1 times: plot round(x),round(y), then x+=xInc and y+=yInc using floating point.",
                Decision = "No decision test. Only the two floating point increments, and a rounding of the accumulated values.",
                Complexity = "O(max(|dx|,|dy|)) pixels, one float add per axis per pixel plus rounding.",
                Advantages = "Very simple, works for every slope and direction without special cases.",
                Disadvantages = "Float arithmetic and rounding every step. Rounding error can accumulate on long lines and a pixel may differ from the ideal one.",
                GameUse = "Boss telegraph laser, dotted aim indicator, special attack rays, power-up icons." } },
            { LabAlgo.BresenhamLine, new AlgoInfo {
                Name = "BRESENHAM LINE",
                Principle = "Uses only integer arithmetic. An error term records how far the true line is from the current pixel row; it decides between the E and the NE pixel.",
                HowItWorks = "For |slope|<=1: p0=2dy-dx. At each x step: if p>=0 then y moves one step and p-=2dx. Then p+=2dy. Steep lines swap the roles of x and y.",
                Decision = "p_k = 2dy*k - 2dx*(y_k - y0) - dx (integer). p>=0 chooses the diagonal pixel, otherwise the horizontal one.",
                Complexity = "O(max(|dx|,|dy|)) with integer additions and shifts only.",
                Advantages = "Fast, exact on integer endpoints, no float drift. Default line algorithm of this game.",
                Disadvantages = "Needs separate handling of steep slopes. Plots one pixel per step so it has no anti-aliasing.",
                GameUse = "Arena boundary, enemy outlines, bullets, neon glow halos, grid." } },
            { LabAlgo.MidpointLine, new AlgoInfo {
                Name = "MIDPOINT LINE",
                Principle = "Evaluate the implicit line function F(x,y)=dy*x - dx*y + c at the midpoint between the two candidate pixels. The sign of F says on which side of the line the midpoint lies.",
                HowItWorks = "Normalise to the first octant. d0=2dy-dx. If d<=0 choose E: d+=2dy. Otherwise choose NE: d+=2(dy-dx) and y moves. Steep and negative slopes are handled by axis swap and a y step sign.",
                Decision = "d = 2*F(x+1, y+1/2). d<=0: midpoint is on or above the line so E; d>0: choose NE.",
                Complexity = "O(max(|dx|,|dy|)), integer only.",
                Advantages = "Same speed as Bresenham, same idea reused for circles and ellipses.",
                Disadvantages = "When the line passes exactly through a midpoint (d=0) it picks E, so it can differ from Bresenham on those ties.",
                GameUse = "Thruster flame and selectable alternative line algorithm in Settings." } },
            { LabAlgo.MidpointCircle, new AlgoInfo {
                Name = "MIDPOINT CIRCLE",
                Principle = "Circle function F(x,y)=x^2+y^2-r^2. Only one octant is computed, the other seven come from eight-way symmetry.",
                HowItWorks = "Start at (0,r), p0=1-r. While x<=y: plot the 8 symmetric points, x++. If p<0: p+=2x+1, else y-- and p+=2(x-y)+1.",
                Decision = "p = F(x+1, y-1/2). p<0: midpoint inside the circle so keep y. Else step y down.",
                Complexity = "O(r) steps for 8r pixels, integer only.",
                Advantages = "Integer only, symmetry reduces work by 8x. Used for all circular objects.",
                Disadvantages = "Only 1 pixel wide, no anti-aliasing. Slight flat spots at the diagonals.",
                GameUse = "Chaser enemies, shields, explosion rings, special attack wave, radar rings." } },
            { LabAlgo.BresenhamCircle, new AlgoInfo {
                Name = "BRESENHAM CIRCLE",
                Principle = "Same octant symmetry, but the decision variable measures the difference of squared distances of the two candidate pixels from the true radius.",
                HowItWorks = "d0=3-2r. Plot 8 points. If d<0: d+=4x+6, else d+=4(x-y)+10 and y--. Then x++.",
                Decision = "d = (x+1)^2+y^2-r^2 + (x+1)^2+(y-1)^2-r^2. d<0: the upper pixel is closer.",
                Complexity = "O(r), integer only.",
                Advantages = "Integer only and slightly cheaper increments. Selectable in Settings.",
                Disadvantages = "Produces the same pixels as midpoint for many radii, which makes the algorithms hard to tell apart visually.",
                GameUse = "Shield outer ring, alternate circle algorithm for all circles when selected." } },
            { LabAlgo.MidpointEllipse, new AlgoInfo {
                Name = "MIDPOINT ELLIPSE",
                Principle = "Ellipse function F(x,y)=ry^2 x^2 + rx^2 y^2 - rx^2 ry^2 with 4-way symmetry. Two regions: slope magnitude <1 (step x) and >=1 (step y).",
                HowItWorks = "Region 1 from (0,ry) while ry^2*x < rx^2*y: x++ and test p1. Region 2 from the last point until y=0: y-- and test p2. Degenerate radii (0) fall back to a point or a straight line.",
                Decision = "p1 = ry^2 - rx^2 ry + rx^2/4 then updated incrementally. p2 = ry^2(x+1/2)^2 + rx^2(y-1)^2 - rx^2 ry^2.",
                Complexity = "O(rx+ry), mostly integer arithmetic.",
                Advantages = "Handles any rx, ry with 4x symmetry reduction.",
                Disadvantages = "The region switch needs care. The decision values start with a fractional term.",
                GameUse = "Explosion shockwaves, special attack distortion ring." } },
            { LabAlgo.ScanlineFill, new AlgoInfo {
                Name = "SCANLINE POLYGON FILL",
                Principle = "For each horizontal scanline find where it crosses polygon edges, sort the crossings, and fill between pairs (even-odd rule).",
                HowItWorks = "Build an edge table (edges bucketed by minimum y, horizontal edges skipped). Walk y from min to max keeping an active edge list, update x by the inverse slope, sort x values, fill pairs. Edges cover [ymin,ymax) so a shared vertex is counted once.",
                Decision = "Edge x at the next scanline: x += dx/dy. Fill spans from ceil(x0) to floor(x1).",
                Complexity = "O(H*E log E) for H scanlines and E active edges.",
                Advantages = "Does not need a seed point and does not leak. Works on concave polygons. Default enemy fill.",
                Disadvantages = "Needs polygon vertices (not usable on an arbitrary raster region).",
                GameUse = "All enemy bodies, player ship, power-up fills." } },
            { LabAlgo.BoundaryFill, new AlgoInfo {
                Name = "BOUNDARY FILL",
                Principle = "From a seed point spread to neighbours until a pixel with the boundary color is reached.",
                HowItWorks = "Iterative stack. Pop a pixel, stop if it is the boundary or already the fill color, else set it and push 4 (or 8) neighbours. Bounds are checked before every push.",
                Decision = "color(p) != boundary AND color(p) != fill -> fill and expand.",
                Complexity = "O(N) in the number of filled pixels. Memory O(N) worst case for the stack.",
                Advantages = "Works on any closed outline, including hand drawn shapes.",
                Disadvantages = "Needs a seed. Leaks out through any gap in the boundary. 8-connected fill leaks through diagonal gaps.",
                GameUse = "Selectable enemy fill mode (Settings). Runs on a small per-enemy buffer." } },
            { LabAlgo.FloodFill, new AlgoInfo {
                Name = "FLOOD FILL",
                Principle = "Replace every pixel connected to the seed that has the seed's original (target) color with the new color.",
                HowItWorks = "Read the target color at the seed. Queue based: pop, test the neighbours, recolor those equal to the target and enqueue them. No recursion, so no stack overflow.",
                Decision = "color(p) == target -> recolor and expand.",
                Complexity = "O(N) for N recolored pixels.",
                Advantages = "Does not care about a boundary color, only about connected same-colored area.",
                Disadvantages = "Fills the whole outside if the seed is outside the shape. Needs a seed.",
                GameUse = "Selectable enemy fill mode (Settings) and special effect regions." } },
            { LabAlgo.CohenSutherland, new AlgoInfo {
                Name = "COHEN-SUTHERLAND LINE CLIPPING",
                Principle = "Each endpoint gets a 4-bit outcode: which side(s) of the clip rectangle it is on (left, right, bottom, top).",
                HowItWorks = "If both codes are 0: trivially accept. If the codes share a bit: trivially reject. Otherwise move an outside endpoint to the rectangle edge with the line equation and repeat.",
                Decision = "code0 | code1 == 0 -> accept. code0 & code1 != 0 -> reject. else intersect with the edge named by the first set bit.",
                Complexity = "At most 4 iterations per line, O(1).",
                Advantages = "Cheap trivial accept/reject for most lines. Real geometry clipping before pixel plotting.",
                Disadvantages = "Can need several intersections for lines that miss a corner. Rectangular windows only.",
                GameUse = "Every line drawn in the arena is clipped to the viewport before it is rasterised." } },
            { LabAlgo.Transformations, new AlgoInfo {
                Name = "2D TRANSFORMATIONS (3x3 HOMOGENEOUS)",
                Principle = "Points are written as [x y 1]. Translation, scaling, rotation, reflection and shear are all 3x3 matrices, so any chain of them is one matrix product.",
                HowItWorks = "Rotation, scaling, shear and reflection about a pivot are built as T(pivot) * M * T(-pivot). The shape's original vertices are kept and the transformed copy is computed from them.",
                Decision = "No decisions. p' = M * p. The combined matrix is the product of the single matrices (order matters).",
                Complexity = "O(V) matrix-vector products for V vertices, 9 multiplications each.",
                Advantages = "One uniform representation, composable, invertible, exact.",
                Disadvantages = "Matrix multiplication is not commutative. Floating point error accumulates in long chains.",
                GameUse = "Hull and enemy orientation, spawn scaling, mirrored boss pattern, shear distortion in the final boss phase." } },
        };
    }
}
