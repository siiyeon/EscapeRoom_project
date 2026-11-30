using System;
using System.Linq;
using UnityEngine;

[DisallowMultipleComponent]
public sealed class ScienceRoomExterior : MonoBehaviour
{
    [SerializeField] GameObject school;
    [SerializeField] Material windowGlass;

    void Awake()
    {
        GameObject room = GameObject.Find("ScienceRoom_Model");
        if (room == null || school == null || windowGlass == null) return;

        Renderer[] panes = room.GetComponentsInChildren<Renderer>()
            .Where(renderer => renderer.name.StartsWith("WinGlass", StringComparison.Ordinal))
            .ToArray();
        Renderer floor = room.GetComponentsInChildren<Renderer>()
            .FirstOrDefault(renderer => renderer.name == "Floor");
        if (panes.Length == 0 || floor == null) return;

        Bounds windows = panes[0].bounds;
        foreach (Renderer pane in panes)
        {
            windows.Encapsulate(pane.bounds);
            pane.sharedMaterials = Array.ConvertAll(pane.sharedMaterials, _ => windowGlass);
        }

        Vector3 outward = Vector3.ProjectOnPlane(windows.center - floor.bounds.center, Vector3.up);
        outward = Mathf.Abs(outward.x) > Mathf.Abs(outward.z)
            ? new Vector3(Mathf.Sign(outward.x), 0f, 0f)
            : new Vector3(0f, 0f, Mathf.Sign(outward.z));

        Transform[] parts = school.GetComponentsInChildren<Transform>();
        Renderer field = Array.Find(parts, part => part.name == "Playground_Field")?.GetComponentInChildren<Renderer>();
        Renderer building = Array.Find(parts, part => part.name == "School_Concrete")?.GetComponentInChildren<Renderer>();
        if (field == null || building == null) return;

        Bounds fieldBounds = field.bounds;
        Bounds buildingBounds = building.bounds;
        Vector3 schoolToField = Vector3.ProjectOnPlane(fieldBounds.center - buildingBounds.center, Vector3.up);
        Quaternion rotation = Quaternion.FromToRotation(schoolToField, outward);
        Vector3 fieldCenter = windows.center + outward * 18f;
        fieldCenter.y = floor.bounds.max.y - 1.2f;

        // Copy only exterior meshes so the room keeps its own collision and scene transitions.
        foreach (Transform part in parts.Where(IsExterior))
        {
            var meshFilter = part.GetComponent<MeshFilter>();
            var renderer = part.GetComponent<MeshRenderer>();
            if (meshFilter == null || renderer == null) continue;

            var scenery = new GameObject(part.name);
            scenery.transform.SetParent(transform);
            scenery.transform.SetPositionAndRotation(
                fieldCenter + rotation * (part.position - fieldBounds.center),
                rotation * part.rotation);
            scenery.transform.localScale = part.lossyScale;
            scenery.AddComponent<MeshFilter>().sharedMesh = meshFilter.sharedMesh;
            scenery.AddComponent<MeshRenderer>().sharedMaterials = renderer.sharedMaterials;
        }

        var moon = new GameObject("Courtyard Moonlight");
        moon.transform.SetParent(transform);
        moon.transform.rotation = Quaternion.LookRotation(-outward + Vector3.down * 2f);
        var light = moon.AddComponent<Light>();
        light.type = LightType.Directional;
        light.color = new Color(0.55f, 0.65f, 0.9f);
        light.intensity = 0.35f;
        light.shadows = LightShadows.Soft;
    }

    static bool IsExterior(Transform part)
    {
        for (Transform ancestor = part; ancestor != null; ancestor = ancestor.parent)
        {
            string name = ancestor.name;
            if (name == "Ground" ||
                name.StartsWith("Playground_", StringComparison.Ordinal) ||
                name.StartsWith("Fence_", StringComparison.Ordinal) ||
                name.StartsWith("Tree_", StringComparison.Ordinal) ||
                name.StartsWith("DeadTree_", StringComparison.Ordinal))
                return true;
        }

        return false;
    }
}
