using UnityEngine;

/// <summary>
/// 학교 정문 뒤에 세워 둔 경찰차: 헤드라이트·후미등 유리가 켜진 것처럼 빛나게 하고,
/// 플레이어가 차를 통과하지 못하게 한다 (BoxCollider는 씬에 붙어 있음).
/// 실제로 비추는 빛은 SchoolEntranceAtmosphere의 헤드라이트 스포트라이트 2개.
/// </summary>
public class PoliceCarProp : MonoBehaviour
{
    [ColorUsage(false, true)] public Color headlightGlow = new Color(1f, 0.95f, 0.82f) * 4f;
    [ColorUsage(false, true)] public Color taillightGlow = new Color(1f, 0.05f, 0.03f) * 1.2f;

    void Awake()
    {
        foreach (Renderer r in GetComponentsInChildren<Renderer>(true))
        {
            Material[] mats = r.materials; // 이 차 전용 복사본
            foreach (Material m in mats)
            {
                if (m == null) continue;
                if (m.name.StartsWith("Car_Headlight")) Glow(m, headlightGlow);
                else if (m.name.StartsWith("Car_Taillight")) Glow(m, taillightGlow);
                else if (m.name.StartsWith("Car_Glass") && m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", 0.9f);
            }
            r.materials = mats;
        }
    }

    static void Glow(Material m, Color color)
    {
        m.EnableKeyword("_EMISSION");
        m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
        if (m.HasProperty("_EmissionColor")) m.SetColor("_EmissionColor", color);
    }
}
