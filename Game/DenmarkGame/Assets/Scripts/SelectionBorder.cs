using UnityEngine;
using UnityEngine.UI;

// A separate scene-authored graphic: its colour never comes from the picture.
public class SelectionBorder : MaskableGraphic
{
    public float thickness = 6;
    public float gap = 3;
    private bool player1;
    private bool player2;

    public void SetPlayers(bool first, bool second)
    {
        if (player1 == first && player2 == second) return;
        player1 = first;
        player2 = second;
        SetVerticesDirty();
    }

    protected override void OnPopulateMesh(VertexHelper mesh)
    {
        mesh.Clear();
        if (!player1 && !player2) return;
        Rect r = rectTransform.rect;
        float left = r.xMin - gap - thickness;
        float right = r.xMax + gap;
        float bottom = r.yMin - gap - thickness;
        float top = r.yMax + gap;
        Color first = player1 ? Color.red : Color.blue;
        Color second = player2 ? Color.blue : Color.red;
        Quad(mesh, new Rect(left, bottom, thickness, top - bottom + thickness), first);
        Quad(mesh, new Rect(left + thickness, top, right - left, thickness), first);
        Quad(mesh, new Rect(right, bottom, thickness, top - bottom), second);
        Quad(mesh, new Rect(left + thickness, bottom, right - left - thickness, thickness), second);
    }

    private static void Quad(VertexHelper mesh, Rect r, Color tint)
    {
        int start = mesh.currentVertCount;
        mesh.AddVert(new Vector3(r.xMin, r.yMin), tint, Vector2.zero);
        mesh.AddVert(new Vector3(r.xMin, r.yMax), tint, Vector2.zero);
        mesh.AddVert(new Vector3(r.xMax, r.yMax), tint, Vector2.zero);
        mesh.AddVert(new Vector3(r.xMax, r.yMin), tint, Vector2.zero);
        mesh.AddTriangle(start, start + 1, start + 2);
        mesh.AddTriangle(start, start + 2, start + 3);
    }
}
