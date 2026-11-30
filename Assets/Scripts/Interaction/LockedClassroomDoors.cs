using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

/// <summary>
/// 일반 교실(1-1 ~ 3-6반) 문: E키를 누르면 "덜컥덜컥" 흔들리기만 하고 열리지 않는다.
/// 그 뒤 혼잣말 "교무실에 열쇠가 있을 것 같은데… 찾아보자" + 임무 "1학년 교무실을 찾아보자".
/// 특별교실(과학실·음악실·미술실)과 교무실(C09) 문은 여기서 다루지 않는다.
/// 학교 씬이 로드되면 자동으로 붙는다 (씬에 넣을 필요 없음).
/// </summary>
public class LockedClassroomDoors : MonoBehaviour
{
    // 학교 모델의 교실 문 이름 (뒤에 _L, _R 두 짝). 팻말 위치로 확인한 일반 교실들.
    static readonly string[] ClassroomDoors =
    {
        "Door_1F_C01", "Door_1F_C02", "Door_1F_C03", "Door_1F_C04", "Door_1F_C06", "Door_1F_C07", // 1-1 ~ 1-6
        "Door_2F_C01", "Door_2F_C02", "Door_2F_C03", "Door_2F_C04", "Door_2F_C07", "Door_2F_C08", // 2-1 ~ 2-6
        "Door_3F_C01", "Door_3F_C02", "Door_3F_C03", "Door_3F_C06", "Door_3F_C07", "Door_3F_C08", // 3-1 ~ 3-6
    };

    public float interactionDistance = 2.2f;
    public string lockedLine = "교무실에 열쇠가 있을 것 같은데… 찾아보자";
    public string lockedMission = "1학년 교무실을 찾아보자";

    class Door
    {
        public Transform left, right;
        public Vector3 leftHome, rightHome, center, axis;
        public bool rattling;
    }

    readonly List<Door> doors = new List<Door>();
    Transform player;
    AudioClip rattleClip;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Init()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if (FindAnyObjectByType<LockedClassroomDoors>() != null || GameObject.Find("Door_1F_C01_L") == null) return;
        var go = new GameObject("LockedClassroomDoors");
        SceneManager.MoveGameObjectToScene(go, scene);
        go.AddComponent<LockedClassroomDoors>();
    }

    void Start()
    {
        foreach (string n in ClassroomDoors)
        {
            GameObject l = GameObject.Find(n + "_L"), r = GameObject.Find(n + "_R");
            if (l == null || r == null) continue;
            Bounds lb = WorldBounds(l.transform), rb = WorldBounds(r.transform);
            Vector3 axis = rb.center - lb.center; axis.y = 0f;
            doors.Add(new Door
            {
                left = l.transform, right = r.transform,
                leftHome = l.transform.position, rightHome = r.transform.position,
                center = (lb.center + rb.center) / 2f,
                axis = axis.sqrMagnitude > 1e-6f ? axis.normalized : Vector3.right,
            });
        }
        rattleClip = MakeRattleClip();
    }

    void Update()
    {
        if (SceneTravel.IsTraveling || InventoryUI.IsOpen || EntranceShutter.ScarePlaying || Keyboard.current == null) return;
        if (player == null)
        {
            GameObject p = GameObject.FindWithTag("Player");
            if (p == null) return;
            player = p.transform;
        }

        Door nearest = null;
        float best = interactionDistance;
        foreach (Door d in doors)
        {
            Vector3 v = player.position - d.center; v.y = 0f;
            if (Mathf.Abs(player.position.y - d.center.y) > 2f) continue; // 다른 층
            if (v.magnitude < best) { best = v.magnitude; nearest = d; }
        }
        if (nearest == null) return;

        GameHUD.Prompt("[E] 문 열기");
        if (KeyPickup.ConsumedInteractionThisFrame || !Keyboard.current.eKey.wasPressedThisFrame || nearest.rattling) return;
        StartCoroutine(Rattle(nearest));
    }

    // 덜컥덜컥: 문짝이 좌우로 몇 번 덜컹거리고 소리가 난다 → 잠겨 있음
    IEnumerator Rattle(Door d)
    {
        d.rattling = true;
        if (rattleClip != null) AudioSource.PlayClipAtPoint(rattleClip, d.center, 1f);
        float[] offsets = { 0.018f, -0.012f, 0.016f, -0.01f, 0.012f, 0f };
        foreach (float o in offsets)
        {
            d.left.position = d.leftHome + d.axis * o;
            d.right.position = d.rightHome - d.axis * o * 0.8f;
            yield return new WaitForSeconds(0.07f);
        }
        d.left.position = d.leftHome;
        d.right.position = d.rightHome;

        GameHUD.Say(lockedLine, 3f);
        if (!string.IsNullOrEmpty(lockedMission)) Mission.Set(lockedMission);
        yield return new WaitForSeconds(0.3f);
        d.rattling = false;
    }

    // 소리 파일 없이 "덜컥덜컥" 소리를 만든다: 나무문이 문틀에 부딪히는 짧은 둔탁한 소리 4번
    static AudioClip MakeRattleClip()
    {
        const int sr = 22050;
        float[] hits = { 0f, 0.13f, 0.27f, 0.38f };
        int len = (int)(sr * 0.6f);
        var data = new float[len];
        var rng = new System.Random(3);
        foreach (float h in hits)
        {
            int start = (int)(h * sr);
            float pitch = 1f + (float)rng.NextDouble() * 0.25f;
            float lp = 0f;
            for (int i = 0; i < (int)(sr * 0.11f) && start + i < len; i++)
            {
                float t = i / (float)sr;
                float noise = (float)(rng.NextDouble() * 2.0 - 1.0);
                lp += (noise - lp) * 0.18f;                                   // 거친 잡음을 둔탁하게
                float knock = Mathf.Sin(2f * Mathf.PI * 95f * pitch * t);       // 나무 울림
                float env = Mathf.Exp(-t * 45f);
                data[start + i] += (lp * 1.6f + knock * 0.6f) * env;
            }
        }
        float peak = 0.0001f;
        foreach (float v in data) peak = Mathf.Max(peak, Mathf.Abs(v));
        for (int i = 0; i < len; i++) data[i] = data[i] / peak * 0.9f;
        var clip = AudioClip.Create("DoorRattle", len, 1, sr, false);
        clip.SetData(data, 0);
        return clip;
    }

    static Bounds WorldBounds(Transform t)
    {
        Renderer[] rs = t.GetComponentsInChildren<Renderer>();
        if (rs.Length == 0) return new Bounds(t.position, Vector3.zero);
        Bounds b = rs[0].bounds;
        for (int i = 1; i < rs.Length; i++) b.Encapsulate(rs[i].bounds);
        return b;
    }
}
