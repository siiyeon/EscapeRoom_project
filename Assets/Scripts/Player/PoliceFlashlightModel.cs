using System.Collections.Generic;
using UnityEngine;

internal static class PoliceFlashlightModel
{
    public const string ResourceName = "Flashlight";
    private const int Sides = 48;
    private static (string Name, Mesh Mesh, Material Material)[] parts;

    public static GameObject Create()
    {
        if (parts == null)
        {
            Shader shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null) return null;
            parts = BuildParts(shader);
        }

        var model = new GameObject("Police Flashlight");
        foreach (var part in parts)
        {
            var child = new GameObject(part.Name);
            child.transform.SetParent(model.transform, false);
            child.AddComponent<MeshFilter>().sharedMesh = part.Mesh;
            child.AddComponent<MeshRenderer>().sharedMaterial = part.Material;
        }
        return model;
    }

    static (string, Mesh, Material)[] BuildParts(Shader shader)
    {
        Material metal = Finish(shader, "Black anodized aluminum", new Color(0.17f, 0.18f, 0.19f), 0.64f, 0.43f, 0.08f);
        Material edge = Finish(shader, "Machined edges", new Color(0.43f, 0.44f, 0.45f), 0.78f, 0.54f, 0.06f);
        Material rubber = Finish(shader, "Grip rubber", new Color(0.085f, 0.089f, 0.092f), 0f, 0.22f, 0.11f);
        Material orange = Finish(shader, "Switch gasket", new Color(0.82f, 0.29f, 0.055f), 0.05f, 0.34f, 0.10f);
        Material reflector = Finish(shader, "Silver reflector", new Color(0.79f, 0.82f, 0.86f), 0.78f, 0.79f, 0.12f);
        Material led = Finish(shader, "LED", new Color(1f, 0.83f, 0.43f), 0f, 0.45f, 0.7f);
        Material glass = new Material(shader) { name = "Lens glass" };
        glass.SetColor("_BaseColor", new Color(0.77f, 0.88f, 0.94f, 0.14f));
        glass.SetFloat("_Smoothness", 0.96f);
        glass.SetFloat("_Surface", 1f);
        glass.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
        glass.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
        glass.SetFloat("_SrcBlendAlpha", (float)UnityEngine.Rendering.BlendMode.One);
        glass.SetFloat("_DstBlendAlpha", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
        glass.SetFloat("_ZWrite", 0f);
        glass.SetOverrideTag("RenderType", "Transparent");
        glass.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        glass.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;

        var grip = new List<(float Z, float Radius)> { (-0.130f, 0.034f) };
        for (int i = 0; i < 10; i++)
        {
            float z = -0.128f + i * 0.0115f;
            grip.Add((z, 0.034f));
            grip.Add((z + 0.002f, 0.037f));
            grip.Add((z + 0.008f, 0.037f));
            grip.Add((z + 0.010f, 0.034f));
        }
        grip.Add((-0.013f, 0.034f));

        return new[]
        {
            ("FL_Body", Revolve(new[] { (-0.143f, 0.033f), (-0.020f, 0.033f), (-0.016f, 0.036f),
                (0.051f, 0.036f), (0.060f, 0.040f), (0.077f, 0.040f) }), metal),
            ("FL_Grip", Revolve(grip), rubber),
            ("FL_TailCap", Revolve(new[] { (-0.157f, 0.0001f), (-0.157f, 0.033f), (-0.153f, 0.039f),
                (-0.138f, 0.039f), (-0.135f, 0.036f), (-0.130f, 0.036f) }, flats: true), metal),
            ("FL_Head", Revolve(new[] { (0.051f, 0.039f), (0.055f, 0.044f), (0.064f, 0.044f),
                (0.065f, 0.041f), (0.070f, 0.041f), (0.071f, 0.046f), (0.080f, 0.046f),
                (0.086f, 0.051f), (0.104f, 0.062f), (0.114f, 0.066f), (0.150f, 0.066f),
                (0.157f, 0.063f), (0.157f, 0.054f), (0.151f, 0.053f) }, flats: true), metal),
            ("FL_Lens", Revolve(new[] { (0.151f, 0.053f), (0.154f, 0.053f), (0.154f, 0.051f),
                (0.151f, 0.050f) }), edge),
            ("FL_Glass", Revolve(new[] { (0.152f, 0.051f), (0.153f, 0.036f), (0.154f, 0.0001f) }), glass),
            ("FL_Reflector", Revolve(new[] { (0.124f, 0.007f), (0.126f, 0.019f), (0.131f, 0.031f),
                (0.139f, 0.041f), (0.150f, 0.050f), (0.151f, 0.051f) }, reverse: true), reflector),
            ("FL_LED", Revolve(new[] { (0.124f, 0.008f), (0.128f, 0.007f), (0.129f, 0.0001f) }), led),
            ("FL_SwitchGasket", Revolve(new[] { (0.029f, 0.019f), (0.035f, 0.022f),
                (0.041f, 0.020f), (0.041f, 0.017f) }, button: true), orange),
            ("FL_Switch", Revolve(new[] { (0.037f, 0.016f), (0.044f, 0.018f),
                (0.047f, 0.015f), (0.047f, 0.0001f) }, button: true), rubber),
            ("FL_Trim", Revolve(new[] { (0.113f, 0.0655f), (0.114f, 0.0662f), (0.115f, 0.0662f) }), edge)
        };
    }

    static Material Finish(Shader shader, string name, Color color, float metallic, float smoothness, float emission)
    {
        var material = new Material(shader) { name = name };
        material.SetColor("_BaseColor", color);
        material.SetFloat("_Metallic", metallic);
        material.SetFloat("_Smoothness", smoothness);
        material.EnableKeyword("_EMISSION");
        material.SetColor("_EmissionColor", color * emission);
        return material;
    }

    static Mesh Revolve(IReadOnlyList<(float Z, float Radius)> profile, bool button = false,
        bool reverse = false, bool flats = false)
    {
        var vertices = new Vector3[profile.Count * Sides];
        var triangles = new List<int>((profile.Count - 1) * Sides * 6);
        for (int ring = 0; ring < profile.Count; ring++)
        for (int side = 0; side < Sides; side++)
        {
            (float z, float radius) = profile[ring];
            float angle = side * 2f * Mathf.PI / Sides;
            float x = Mathf.Cos(angle);
            float y = Mathf.Sin(angle);
            if (flats)
            {
                float facet = Mathf.Repeat(angle + Mathf.PI / 12f, Mathf.PI / 6f) - Mathf.PI / 12f;
                radius = Mathf.Min(radius, radius * 0.982f / Mathf.Cos(facet));
            }

            int a = ring * Sides + side;
            vertices[a] = button
                ? new Vector3(RoundSquare(x) * radius * 0.75f, z, 0.018f - RoundSquare(y) * radius)
                : new Vector3(x * radius, y * radius, z);
            if (ring == profile.Count - 1) continue;

            int b = ring * Sides + (side + 1) % Sides;
            int c = a + Sides;
            int d = b + Sides;
            triangles.Add(a);
            triangles.Add(reverse ? c : b);
            triangles.Add(reverse ? b : c);
            triangles.Add(b);
            triangles.Add(reverse ? c : d);
            triangles.Add(reverse ? d : c);
        }

        var mesh = new Mesh { vertices = vertices, triangles = triangles.ToArray() };
        mesh.RecalculateNormals();
        return mesh;
    }

    static float RoundSquare(float value) => Mathf.Sign(value) * Mathf.Sqrt(Mathf.Abs(value));
}
