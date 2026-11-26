using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text.RegularExpressions;
using System.Xml;

using UnityEditor;
using UnityEngine;

using Codice.LogWrapper;
using Unity.PlasticSCM.Editor.AssetUtils;

namespace Unity.PlasticSCM.Editor.UI
{
    internal static class RasterizeHintedSvg
    {
        class SvgShape
        {
            internal bool IsCircle;
            internal bool IsStroke;
            internal bool HasRoundCaps;
            internal float StrokeWidth;
            internal Vector2 Center;
            internal float Radius;
            internal List<PathCommand> Commands;
        }

        class PathCommand
        {
            internal char Op;
            internal Vector2 Control1;
            internal Vector2 Control2;
            internal Vector2 End;
        }

        struct Primitive
        {
            internal bool IsCircle;
            internal bool IsFilled;
            internal Vector2 A;
            internal Vector2 B;
            internal float Radius;
            internal float HalfWidth;
            internal bool HasButtStart;
            internal bool HasButtEnd;
            internal Vector2 SourceCenter;
            internal float SourceRadius;
        }

        struct Anchor
        {
            internal Vector2 Source;
            internal Vector2 Snapped;
        }

        static RasterizeHintedSvg()
        {
            AssemblyReloadEvents.beforeAssemblyReload += DestroyTextures;
        }

        internal static Texture2D ToTexture(string svgFileName, int sizePx, Color color)
        {
            if (sizePx <= 0 || mUnsupportedSvgFiles.Contains(svgFileName))
                return GetEmptyTexture();

            (string, int) key = (svgFileName, PackColor(color));

            Texture2D result;
            if (mTextures.TryGetValue(key, out result) && result != null &&
                result.width == sizePx)
                return result;

            float[] coverage = ToCoverage(LoadSvg(svgFileName), sizePx);

            if (coverage == null)
            {
                mLog.WarnFormat("SVG icon not found or not supported: {0}", svgFileName);
                mUnsupportedSvgFiles.Add(svgFileName);
                return GetEmptyTexture();
            }

            if (result != null)
                UnityEngine.Object.DestroyImmediate(result);

            result = BuildTexture(coverage, sizePx, color);
            mTextures[key] = result;
            return result;
        }

        internal static float[] ToCoverage(string svg, int sizePx)
        {
            if (svg == null)
                return null;

            List<SvgShape> shapes;
            float viewBoxSize;
            if (!TryParse(svg, out shapes, out viewBoxSize))
                return null;

            return Rasterize(shapes, sizePx / viewBoxSize, sizePx);
        }

        static string LoadSvg(string svgFileName)
        {
            string result;
            if (mSvgFiles.TryGetValue(svgFileName, out result))
                return result;

            string path = AssetsPath.GetFullPath.ForPath(Path.Combine(
                AssetsPath.GetImagesFolderRelativePath(), SVG_FOLDER_NAME, svgFileName));

            result = File.Exists(path) ? File.ReadAllText(path) : null;
            mSvgFiles[svgFileName] = result;
            return result;
        }

        static bool TryParse(string svg, out List<SvgShape> shapes, out float viewBoxSize)
        {
            shapes = new List<SvgShape>();
            viewBoxSize = 0;

            XmlDocument doc = new XmlDocument();
            try
            {
                doc.LoadXml(svg);
            }
            catch (XmlException)
            {
                return false;
            }

            XmlElement root = doc.DocumentElement;
            if (root.LocalName != "svg" || !TryParseViewBoxSize(root, out viewBoxSize))
                return false;

            foreach (XmlNode node in root.ChildNodes)
            {
                XmlElement element = node as XmlElement;
                if (element == null)
                    continue;

                SvgShape shape;
                if (!TryParseShape(element, out shape))
                    return false;

                shapes.Add(shape);
            }

            return true;
        }

        static bool TryParseViewBoxSize(XmlElement root, out float size)
        {
            size = 0;

            string[] values = root.GetAttribute("viewBox").Split(
                new char[] { ' ', ',' }, StringSplitOptions.RemoveEmptyEntries);

            float[] numbers = new float[values.Length];
            for (int i = 0; i < values.Length; i++)
            {
                if (!TryParseNumber(values[i], out numbers[i]))
                    return false;
            }

            if (numbers.Length != 4 || numbers[0] != 0 || numbers[1] != 0 ||
                numbers[2] <= 0 || numbers[2] != numbers[3])
                return false;

            size = numbers[2];
            return true;
        }

        static bool TryParseShape(XmlElement element, out SvgShape shape)
        {
            shape = new SvgShape();
            shape.IsStroke = IsPainted(element, "stroke");
            shape.HasRoundCaps = element.GetAttribute("stroke-linecap") == "round";
            shape.StrokeWidth = 1;

            if (element.HasAttribute("stroke-width") &&
                !TryParseNumber(element.GetAttribute("stroke-width"), out shape.StrokeWidth))
                return false;

            if (shape.StrokeWidth <= 0)
                return false;

            if (element.LocalName == "circle")
            {
                shape.IsCircle = true;

                return (shape.IsStroke || IsPainted(element, "fill")) &&
                    TryParseNumber(element.GetAttribute("cx"), out shape.Center.x) &&
                    TryParseNumber(element.GetAttribute("cy"), out shape.Center.y) &&
                    TryParseNumber(element.GetAttribute("r"), out shape.Radius) &&
                    shape.Radius > 0;
            }

            if (element.LocalName != "path" || !shape.IsStroke || IsPainted(element, "fill"))
                return false;

            return TryParsePath(element.GetAttribute("d"), out shape.Commands);
        }

        static bool TryParsePath(string data, out List<PathCommand> commands)
        {
            commands = new List<PathCommand>();

            if (!mSupportedPathData.IsMatch(data))
                return false;

            MatchCollection tokens = mPathTokens.Matches(data);
            Vector2 current = Vector2.zero;
            char op = '\0';
            int i = 0;

            while (i < tokens.Count)
            {
                if (char.IsLetter(tokens[i].Value[0]))
                    op = tokens[i++].Value[0];

                if (op == '\0' || (commands.Count == 0 && op != 'M'))
                    return false;

                float[] args = new float[GetArgumentCount(op)];
                for (int a = 0; a < args.Length; a++)
                {
                    if (i >= tokens.Count || !TryParseNumber(tokens[i++].Value, out args[a]))
                        return false;
                }

                PathCommand command = BuildCommand(op, args, current);
                commands.Add(command);
                current = command.End;

                if (op == 'M')
                    op = 'L';
            }

            return commands.Count > 1;
        }

        static PathCommand BuildCommand(char op, float[] args, Vector2 current)
        {
            switch (op)
            {
                case 'M':
                    return new PathCommand { Op = 'M', End = new Vector2(args[0], args[1]) };
                case 'H':
                    return new PathCommand { Op = 'L', End = new Vector2(args[0], current.y) };
                case 'V':
                    return new PathCommand { Op = 'L', End = new Vector2(current.x, args[0]) };
                case 'C':
                    return new PathCommand
                    {
                        Op = 'C',
                        Control1 = new Vector2(args[0], args[1]),
                        Control2 = new Vector2(args[2], args[3]),
                        End = new Vector2(args[4], args[5])
                    };
                default:
                    return new PathCommand { Op = 'L', End = new Vector2(args[0], args[1]) };
            }
        }

        static float[] Rasterize(List<SvgShape> shapes, float scale, int size)
        {
            List<Primitive> primitives = new List<Primitive>();
            List<Primitive> rings = new List<Primitive>();

            foreach (SvgShape shape in shapes)
            {
                if (!shape.IsCircle)
                    continue;

                float width = GetStrokeWidth(shape, scale);

                Primitive circle = new Primitive
                {
                    IsCircle = true,
                    IsFilled = !shape.IsStroke,
                    A = SnapCircleCenter(shape, shapes, scale, GetSnapCenter(width)),
                    Radius = shape.IsStroke ?
                        Mathf.Max(1f, RoundHalfUp(shape.Radius * scale)) :
                        Mathf.Max(MIN_DOT_RADIUS, shape.Radius * scale),
                    HalfWidth = width / 2f,
                    SourceCenter = shape.Center,
                    SourceRadius = shape.Radius
                };

                primitives.Add(circle);

                if (shape.IsStroke)
                    rings.Add(circle);
            }

            List<Anchor> anchors = new List<Anchor>();

            foreach (SvgShape shape in shapes)
            {
                if (shape.IsCircle || !HasOnlyDiagonalSegments(shape.Commands))
                    continue;

                float width = GetStrokeWidth(shape, scale);
                float center = GetSnapCenter(width);

                List<List<Vector2>> subpaths = FlattenHinted(
                    shape.Commands, scale, center, rings, anchors);

                anchors.Add(SnapDiagonalShape(subpaths, center, scale));
                AddSegments(primitives, subpaths, shape, width);
            }

            foreach (SvgShape shape in shapes)
            {
                if (shape.IsCircle || HasOnlyDiagonalSegments(shape.Commands))
                    continue;

                float width = GetStrokeWidth(shape, scale);

                List<List<Vector2>> subpaths = FlattenHinted(
                    shape.Commands, scale, GetSnapCenter(width), rings, anchors);

                AddSegments(primitives, subpaths, shape, width);
            }

            float[] result = new float[size * size];
            foreach (Primitive primitive in primitives)
                DrawPrimitive(result, size, primitive);

            return result;
        }

        static void AddSegments(
            List<Primitive> primitives,
            List<List<Vector2>> subpaths,
            SvgShape shape,
            float width)
        {
            foreach (List<Vector2> points in subpaths)
            {
                for (int i = 1; i < points.Count; i++)
                {
                    primitives.Add(new Primitive
                    {
                        A = points[i - 1],
                        B = points[i],
                        HalfWidth = width / 2f,
                        HasButtStart = !shape.HasRoundCaps && i == 1,
                        HasButtEnd = !shape.HasRoundCaps && i == points.Count - 1
                    });
                }
            }
        }

        static List<List<Vector2>> FlattenHinted(
            List<PathCommand> commands,
            float scale,
            float center,
            List<Primitive> rings,
            List<Anchor> anchors)
        {
            List<List<PathCommand>> subpaths = new List<List<PathCommand>>();
            foreach (PathCommand command in commands)
            {
                if (command.Op == 'M')
                    subpaths.Add(new List<PathCommand>());

                subpaths[subpaths.Count - 1].Add(command);
            }

            List<List<Vector2>> result = new List<List<Vector2>>();
            foreach (List<PathCommand> subpath in subpaths)
                result.Add(FlattenHintedSubpath(subpath, scale, center, rings, anchors));

            return result;
        }

        static List<Vector2> FlattenHintedSubpath(
            List<PathCommand> subpath,
            float scale,
            float center,
            List<Primitive> rings,
            List<Anchor> anchors)
        {
            int count = subpath.Count;
            Vector2[] points = new Vector2[count];
            bool[] bSnapX = new bool[count];
            bool[] bSnapY = new bool[count];

            for (int i = 0; i < count; i++)
                points[i] = subpath[i].End * scale;

            for (int i = 1; i < count; i++)
            {
                Vector2 start = subpath[i - 1].End;
                Vector2 end = subpath[i].End;

                if (subpath[i].Op == 'C')
                {
                    bSnapY[i - 1] |= subpath[i].Control1.y == start.y;
                    bSnapX[i - 1] |= subpath[i].Control1.x == start.x;
                    bSnapY[i] |= subpath[i].Control2.y == end.y;
                    bSnapX[i] |= subpath[i].Control2.x == end.x;
                    continue;
                }

                if (start.y == end.y)
                    bSnapY[i] = bSnapY[i - 1] = true;
                if (start.x == end.x)
                    bSnapX[i] = bSnapX[i - 1] = true;
            }

            Vector2[] hinted = new Vector2[count];
            for (int i = 0; i < count; i++)
            {
                hinted[i] = new Vector2(
                    bSnapX[i] ? Snap(points[i].x, center) : points[i].x,
                    bSnapY[i] ? Snap(points[i].y, center) : points[i].y);
            }

            if (count > 1)
            {
                SnapLineEnd(subpath, hinted, 0, 1, rings, anchors);
                SnapLineEnd(subpath, hinted, count - 1, count - 2, rings, anchors);
            }

            List<Vector2> result = new List<Vector2> { hinted[0] };
            for (int i = 1; i < count; i++)
            {
                if (subpath[i].Op != 'C')
                {
                    result.Add(hinted[i]);
                    continue;
                }

                Vector2 control1 = hinted[i - 1] + (subpath[i].Control1 * scale - points[i - 1]);
                Vector2 control2 = hinted[i] + (subpath[i].Control2 * scale - points[i]);

                for (int s = 1; s <= CURVE_SEGMENTS; s++)
                {
                    result.Add(Bezier(
                        hinted[i - 1], control1, control2, hinted[i], (float)s / CURVE_SEGMENTS));
                }
            }

            return result;
        }

        static void SnapLineEnd(
            List<PathCommand> subpath,
            Vector2[] hinted,
            int end,
            int neighbor,
            List<Primitive> rings,
            List<Anchor> anchors)
        {
            if (subpath[Math.Max(end, neighbor)].Op != 'L')
                return;

            Vector2 point = subpath[end].End;
            Vector2 other = subpath[neighbor].End;

            if (point.y == other.y)
                hinted[end].x = SnapLineEndCoordinate(
                    point, other, hinted[end].x, rings, anchors, 0);

            if (point.x == other.x)
                hinted[end].y = SnapLineEndCoordinate(
                    point, other, hinted[end].y, rings, anchors, 1);
        }

        static float SnapLineEndCoordinate(
            Vector2 point,
            Vector2 other,
            float value,
            List<Primitive> rings,
            List<Anchor> anchors,
            int axis)
        {
            foreach (Anchor anchor in anchors)
            {
                if (Vector2.Distance(point, anchor.Source) <= 1f)
                    return anchor.Snapped[axis];
            }

            foreach (Primitive ring in rings)
            {
                if (Vector2.Distance(point, ring.SourceCenter) > ring.SourceRadius + 1f)
                    continue;

                return ring.SourceCenter[axis] < point[axis] ?
                    ring.A[axis] + ring.Radius :
                    ring.A[axis] - ring.Radius;
            }

            return point[axis] > other[axis] ? Mathf.Floor(value) : Mathf.Ceil(value);
        }

        static Anchor SnapDiagonalShape(
            List<List<Vector2>> subpaths, float center, float scale)
        {
            Vector2 anchor = subpaths.Count == 1 && subpaths[0].Count == 3 ?
                subpaths[0][1] :
                GetBoundsCenter(subpaths);

            Vector2 offset = new Vector2(
                Snap(anchor.x, center) - anchor.x,
                Snap(anchor.y, center) - anchor.y);

            foreach (List<Vector2> points in subpaths)
            {
                for (int i = 0; i < points.Count; i++)
                    points[i] += offset;
            }

            return new Anchor { Source = anchor / scale, Snapped = anchor + offset };
        }

        static Vector2 SnapCircleCenter(
            SvgShape circle, List<SvgShape> shapes, float scale, float center)
        {
            Vector2 result = new Vector2(
                Snap(circle.Center.x * scale, center),
                Snap(circle.Center.y * scale, center));

            foreach (SvgShape shape in shapes)
            {
                if (shape.IsCircle)
                    continue;

                for (int i = 1; i < shape.Commands.Count; i++)
                {
                    if (shape.Commands[i].Op != 'L')
                        continue;

                    Vector2 a = shape.Commands[i - 1].End;
                    Vector2 b = shape.Commands[i].End;
                    float reach = circle.Radius + 1f;

                    if (Vector2.Distance(a, circle.Center) > reach &&
                        Vector2.Distance(b, circle.Center) > reach)
                        continue;

                    if (a.y == b.y && Mathf.Abs(a.y - circle.Center.y) <= 0.5f)
                        result.y = Snap(a.y * scale, center);

                    if (a.x == b.x && Mathf.Abs(a.x - circle.Center.x) <= 0.5f)
                        result.x = Snap(a.x * scale, center);
                }
            }

            return result;
        }

        static bool HasOnlyDiagonalSegments(List<PathCommand> commands)
        {
            for (int i = 1; i < commands.Count; i++)
            {
                if (commands[i].Op == 'C')
                    return false;

                if (commands[i].Op == 'M')
                    continue;

                Vector2 start = commands[i - 1].End;
                Vector2 end = commands[i].End;
                if (start.x == end.x || start.y == end.y)
                    return false;
            }

            return true;
        }

        static void DrawPrimitive(float[] coverage, int size, Primitive primitive)
        {
            float reach = primitive.IsCircle ?
                primitive.Radius + primitive.HalfWidth + 1 :
                primitive.HalfWidth + 1;

            Vector2 min = primitive.IsCircle ?
                primitive.A : Vector2.Min(primitive.A, primitive.B);
            Vector2 max = primitive.IsCircle ?
                primitive.A : Vector2.Max(primitive.A, primitive.B);

            int x0 = Mathf.Max(0, Mathf.FloorToInt(min.x - reach));
            int y0 = Mathf.Max(0, Mathf.FloorToInt(min.y - reach));
            int x1 = Mathf.Min(size - 1, Mathf.CeilToInt(max.x + reach));
            int y1 = Mathf.Min(size - 1, Mathf.CeilToInt(max.y + reach));

            for (int y = y0; y <= y1; y++)
            {
                for (int x = x0; x <= x1; x++)
                {
                    float value = GetCoverage(primitive, new Vector2(x + 0.5f, y + 0.5f));

                    if (value > coverage[y * size + x])
                        coverage[y * size + x] = value;
                }
            }
        }

        static float GetCoverage(Primitive primitive, Vector2 pixelCenter)
        {
            if (primitive.IsCircle)
            {
                float distance = Vector2.Distance(pixelCenter, primitive.A);

                return Mathf.Clamp01(0.5f + (primitive.IsFilled ?
                    primitive.Radius - distance :
                    primitive.HalfWidth - Mathf.Abs(distance - primitive.Radius)));
            }

            Vector2 segment = primitive.B - primitive.A;
            float length = segment.magnitude;
            Vector2 direction = length > 0 ? segment / length : Vector2.zero;
            float along = Vector2.Dot(pixelCenter - primitive.A, direction);

            float closestAlong = Mathf.Clamp(
                along,
                primitive.HasButtStart ? along : 0,
                primitive.HasButtEnd ? along : length);

            float distanceToStroke = Vector2.Distance(
                pixelCenter, primitive.A + direction * closestAlong);

            float coverage = Mathf.Clamp01(0.5f + primitive.HalfWidth - distanceToStroke);

            if (primitive.HasButtStart)
                coverage = Mathf.Min(coverage, Mathf.Clamp01(0.5f + along));

            if (primitive.HasButtEnd)
                coverage = Mathf.Min(coverage, Mathf.Clamp01(0.5f + length - along));

            return coverage;
        }

        static Texture2D BuildTexture(float[] coverage, int size, Color color)
        {
            Color[] pixels = new Color[size * size];
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    Color pixel = color;
                    pixel.a = color.a * coverage[y * size + x];
                    pixels[(size - 1 - y) * size + x] = pixel;
                }
            }

            Texture2D result = new Texture2D(size, size, TextureFormat.RGBA32, false);
            result.SetPixels(pixels);
            result.filterMode = FilterMode.Bilinear;
            result.wrapMode = TextureWrapMode.Clamp;
            result.hideFlags = HideFlags.HideAndDontSave;
            result.Apply(false, true);
            return result;
        }

        static Texture2D GetEmptyTexture()
        {
            if (mEmptyTexture == null)
            {
                mEmptyTexture = new Texture2D(1, 1, TextureFormat.RGBA32, false);
                mEmptyTexture.SetPixel(0, 0, Color.clear);
                mEmptyTexture.hideFlags = HideFlags.HideAndDontSave;
                mEmptyTexture.Apply(false, false);
            }

            return mEmptyTexture;
        }

        static void DestroyTextures()
        {
            AssemblyReloadEvents.beforeAssemblyReload -= DestroyTextures;

            if (mEmptyTexture != null)
                UnityEngine.Object.DestroyImmediate(mEmptyTexture);

            mEmptyTexture = null;

            foreach (Texture2D texture in mTextures.Values)
            {
                if (texture != null)
                    UnityEngine.Object.DestroyImmediate(texture);
            }

            mTextures.Clear();
        }

        static Vector2 GetBoundsCenter(List<List<Vector2>> subpaths)
        {
            Vector2 min = new Vector2(float.MaxValue, float.MaxValue);
            Vector2 max = new Vector2(float.MinValue, float.MinValue);

            foreach (List<Vector2> points in subpaths)
            {
                foreach (Vector2 point in points)
                {
                    min = Vector2.Min(min, point);
                    max = Vector2.Max(max, point);
                }
            }

            return (min + max) / 2f;
        }

        static bool IsPainted(XmlElement element, string attribute)
        {
            return element.HasAttribute(attribute) && element.GetAttribute(attribute) != "none";
        }

        static int GetArgumentCount(char op)
        {
            switch (op)
            {
                case 'H':
                case 'V':
                    return 1;
                case 'C':
                    return 6;
                default:
                    return 2;
            }
        }

        static bool TryParseNumber(string value, out float result)
        {
            return float.TryParse(
                    value, NumberStyles.Float, CultureInfo.InvariantCulture, out result) &&
                !float.IsNaN(result) && !float.IsInfinity(result);
        }

        static float GetStrokeWidth(SvgShape shape, float scale)
        {
            return Mathf.Max(1f, RoundHalfUp(shape.StrokeWidth * scale - 0.25f));
        }

        static float GetSnapCenter(float strokeWidth)
        {
            return strokeWidth % 2f == 0f ? 0f : 0.5f;
        }

        static int PackColor(Color color)
        {
            Color32 color32 = color;
            return (color32.r << 24) | (color32.g << 16) | (color32.b << 8) | color32.a;
        }

        static float Snap(float value, float center)
        {
            return RoundHalfUp(value - center) + center;
        }

        static float RoundHalfUp(float value)
        {
            return Mathf.Floor(value + 0.5f);
        }

        static Vector2 Bezier(Vector2 a, Vector2 b, Vector2 c, Vector2 d, float t)
        {
            float u = 1 - t;
            return u * u * u * a + 3 * u * u * t * b + 3 * u * t * t * c + t * t * t * d;
        }

        const string SVG_FOLDER_NAME = "svg~";
        const int CURVE_SEGMENTS = 8;
        const float MIN_DOT_RADIUS = 0.8f;

        static readonly Regex mSupportedPathData = new Regex(@"^[MLHVC0-9.,\s-]*$");
        static readonly Regex mPathTokens = new Regex(@"[MLHVC]|-?(\d+\.?\d*|\.\d+)");

        static readonly Dictionary<string, string> mSvgFiles = new Dictionary<string, string>();
        static readonly HashSet<string> mUnsupportedSvgFiles = new HashSet<string>();
        static readonly Dictionary<(string, int), Texture2D> mTextures =
            new Dictionary<(string, int), Texture2D>();
        static Texture2D mEmptyTexture;

        static readonly ILog mLog = PlasticApp.GetLogger("RasterizeHintedSvg");
    }
}
