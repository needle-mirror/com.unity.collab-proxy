using UnityEngine;
using UnityEngine.UIElements;

namespace Unity.PlasticSCM.Editor.UI.UIElements
{
    internal static class DrawPixelAlignedTexture
    {
        internal static RectInt GetPixelRect(Rect worldBound, float pixelsPerPoint)
        {
            int width = Mathf.Max(1, Mathf.RoundToInt(worldBound.width * pixelsPerPoint));
            int height = Mathf.Max(1, Mathf.RoundToInt(worldBound.height * pixelsPerPoint));

            return new RectInt(
                Mathf.RoundToInt(worldBound.center.x * pixelsPerPoint - width / 2f),
                Mathf.RoundToInt(worldBound.center.y * pixelsPerPoint - height / 2f),
                width,
                height);
        }

        internal static Rect GetLocalRect(
            VisualElement element, RectInt pixelRect, float pixelsPerPoint)
        {
            Vector2 topLeft = element.WorldToLocal(
                new Vector2(pixelRect.xMin, pixelRect.yMin) / pixelsPerPoint);
            Vector2 bottomRight = element.WorldToLocal(
                new Vector2(pixelRect.xMax, pixelRect.yMax) / pixelsPerPoint);

            return Rect.MinMaxRect(topLeft.x, topLeft.y, bottomRight.x, bottomRight.y);
        }

        internal static void Draw(
            MeshGenerationContext context,
            VisualElement element,
            Texture texture,
            RectInt pixelRect,
            float pixelsPerPoint)
        {
            Rect localRect = GetLocalRect(element, pixelRect, pixelsPerPoint);

            MeshWriteData mesh = context.Allocate(4, 6, texture);
            mesh.SetNextVertex(BuildVertex(localRect.xMin, localRect.yMin, 0, 1));
            mesh.SetNextVertex(BuildVertex(localRect.xMax, localRect.yMin, 1, 1));
            mesh.SetNextVertex(BuildVertex(localRect.xMax, localRect.yMax, 1, 0));
            mesh.SetNextVertex(BuildVertex(localRect.xMin, localRect.yMax, 0, 0));
            mesh.SetNextIndex(0);
            mesh.SetNextIndex(1);
            mesh.SetNextIndex(2);
            mesh.SetNextIndex(0);
            mesh.SetNextIndex(2);
            mesh.SetNextIndex(3);
        }

        static Vertex BuildVertex(float x, float y, float u, float v)
        {
            return new Vertex
            {
                position = new Vector3(x, y, Vertex.nearZ),
                tint = Color.white,
                uv = new Vector2(u, v)
            };
        }
    }
}
