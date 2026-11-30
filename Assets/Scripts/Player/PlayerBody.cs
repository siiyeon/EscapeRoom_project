using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// 플레이어 몸: 경찰 캐릭터 모델(Resources/Police_Character)을 플레이어에 붙인다.
/// - 1인칭이라 머리는 카메라 바로 앞이 잘려 보이지 않고(가까운 물체는 안 그려짐), 아래를 내려다보면 몸이 보인다.
/// - 그림자도 생긴다 (손전등·달빛에 플레이어 그림자가 비침).
/// 씬이 로드될 때 'Player' 태그 플레이어에 자동으로 붙는다 (프리팹을 고칠 필요 없음).
/// </summary>
public class PlayerBody : MonoBehaviour
{
    public string modelResource = "Police_Character";
    public float bodyHeight = 1.7f;       // 캐릭터 키를 이 높이에 맞춘다 (플레이어 충돌 캡슐 높이와 같게)
    public float backOffset = 0.12f;      // 몸을 카메라보다 살짝 뒤로 (아래를 볼 때 가슴이 화면을 가리지 않게)
    public float yawOffset = 0f;          // 모델이 뒤를 보고 있으면 180으로

    GameObject body;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Init()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        foreach (PlayerController pc in FindObjectsByType<PlayerController>(FindObjectsSortMode.None))
            if (pc.CompareTag("Player") && pc.GetComponent<PlayerBody>() == null)
                pc.gameObject.AddComponent<PlayerBody>();
    }

    void Start()
    {
        // Player 프리팹 안에 이미 몸(PlayerBody_Police)이 들어 있으면 그걸 쓴다 (편집 화면에서도 보이도록 프리팹에 넣어 둠)
        Transform existing = transform.Find("PlayerBody_Police");
        if (existing != null)
        {
            body = existing.gameObject;
            var cap = GetComponent<MeshRenderer>();
            if (cap != null) cap.enabled = false;
            foreach (Light l in body.GetComponentsInChildren<Light>(true)) Destroy(l);
            foreach (Camera c in body.GetComponentsInChildren<Camera>(true)) Destroy(c.gameObject);
            foreach (Renderer r in body.GetComponentsInChildren<Renderer>(true))
                if (r is SkinnedMeshRenderer smr) smr.updateWhenOffscreen = true;
            return;
        }

        var prefab = Resources.Load<GameObject>(modelResource);
        if (prefab == null) { Debug.LogWarning("[PlayerBody] 캐릭터 모델 '" + modelResource + "'을 Resources에서 찾지 못했습니다."); return; }

        // 예전 플레이어 모양(캡슐)은 숨긴다
        var capsule = GetComponent<MeshRenderer>();
        if (capsule != null) capsule.enabled = false;

        body = Instantiate(prefab, transform);
        body.name = "PlayerBody_Police";
        body.transform.localRotation = Quaternion.Euler(0f, yawOffset, 0f);
        foreach (Collider c in body.GetComponentsInChildren<Collider>(true)) Destroy(c);
        foreach (Light l in body.GetComponentsInChildren<Light>(true)) Destroy(l);
        foreach (Camera c in body.GetComponentsInChildren<Camera>(true)) Destroy(c.gameObject);
        foreach (Animator a in body.GetComponentsInChildren<Animator>(true)) a.applyRootMotion = false;

        // 키 맞추기 + 발을 캡슐 바닥에 맞추기
        Bounds b = WorldBounds(body);
        float scale = b.size.y > 0.01f ? bodyHeight / b.size.y : 1f;
        body.transform.localScale = Vector3.one * scale;
        b = WorldBounds(body);
        var cc = GetComponent<CharacterController>();
        float feetLocalY = cc != null ? cc.center.y - cc.height / 2f : -bodyHeight / 2f;
        Vector3 feet = transform.TransformPoint(new Vector3(0f, feetLocalY, 0f));
        body.transform.position += new Vector3(0f, feet.y - b.min.y, 0f) - transform.forward * backOffset;

        foreach (Renderer r in body.GetComponentsInChildren<Renderer>(true))
        {
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
            if (r is SkinnedMeshRenderer smr) smr.updateWhenOffscreen = true;
        }
    }

    static Bounds WorldBounds(GameObject go)
    {
        Renderer[] rs = go.GetComponentsInChildren<Renderer>();
        if (rs.Length == 0) return new Bounds(go.transform.position, Vector3.zero);
        Bounds b = rs[0].bounds;
        for (int i = 1; i < rs.Length; i++) b.Encapsulate(rs[i].bounds);
        return b;
    }
}
