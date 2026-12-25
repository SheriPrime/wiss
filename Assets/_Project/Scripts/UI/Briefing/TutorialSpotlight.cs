using UnityEngine;
using UnityEngine.UI;

namespace Briefings
{
    // A transparent ellipse in a dim veil. Only rebuild when the anchor changes.
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class TutorialSpotlight : MaskableGraphic
    {
        Vector2 center, radius;

        public void Aim(Vector2 point, Vector2 size)
        {
            if (center == point && radius == size) return;
            center = point;
            radius = size;
            SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            const int segments = 80;
            var shade = new Color32(8, 11, 45, 164);
            var gold = new Color32(255, 220, 116, 235);
            var outside = rectTransform.rect.size.magnitude;
            for (int i = 0; i <= segments; i++)
            {
                float angle = i * 2 * Mathf.PI / segments;
                var direction = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
                var edge = center + radius * direction;
                int first = mesh.currentVertCount;
                mesh.AddVert(edge, gold, Vector2.zero);
                mesh.AddVert(edge + direction, gold, Vector2.zero);
                mesh.AddVert(edge + direction, Color.clear, Vector2.zero);
                mesh.AddVert(edge + direction * 10, shade, Vector2.zero);
                mesh.AddVert(center + direction * outside, shade, Vector2.zero);
                if (i == 0) continue;
                for (int j = 0; j < 4; j++)
                {
                    if (j == 1) continue;
                    int a = first + j;
                    mesh.AddTriangle(a-5, a, a+1);
                    mesh.AddTriangle(a-5, a+1, a-4);
                }
            }
        }
    }
}
