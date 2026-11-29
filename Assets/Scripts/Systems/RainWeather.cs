using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using PrologueCutscene;

/// <summary>
/// 프롤로그처럼 학교에도 폭우가 내린다.
/// - 빗줄기: 플레이어 머리 위(학교 지붕보다 높은 곳)에서 떨어지고, 지붕·바닥 등에 닿으면 사라진다
///   → 건물 안에서는 비가 안 맞고, 창문 밖으로는 비가 보인다.
/// - 빗소리 / 천둥: 프롤로그와 같은 소리(PrologueAudio). 건물 안에 들어가면 창밖에서 들리듯 먹먹해진다.
/// - 교실 씬(과학실·음악실)에서는 빗줄기 없이 먹먹한 빗소리만.
/// 학교 씬이 처음 열릴 때 자동으로 만들어지고 씬이 바뀌어도 유지된다 (씬에 넣을 필요 없음).
/// </summary>
public class RainWeather : MonoBehaviour
{
    static RainWeather instance;

    [Header("빗줄기")]
    public float area = 44f;          // 플레이어 주변 몇 m 범위에 비가 오는지
    public float spawnHeight = 19f;   // 비가 시작되는 높이 (학교 지붕 약 15.5m 보다 높게)
    public float fallSpeed = 22f;
    public int dropsPerSecond = 3000;

    [Header("천둥 (초 간격)")]
    public Vector2 thunderInterval = new Vector2(25f, 55f);

    [Header("실내 어둡게 (손전등을 켜야 잘 보이게)")]
    public float indoorMoonlight = 0.03f;    // 학교 안에 있을 때 달빛 세기 (밖에서는 원래 값)
    public float roomLightScale = 0f;         // 교실 씬(과학실·음악실) 천장 근처 조명 세기 배율 (0 = 끔: 천장에 동그랗게 빛나는 자국이 생겨서)
    public Color roomAmbient = new Color(0.02f, 0.02f, 0.026f);   // 교실 씬 주변광 (손전등 없이도 윤곽만 겨우 보이게)
    Light moon;
    float moonOutdoor;

    PrologueAudio audioFx;
    ParticleSystem rain;
    Transform player;
    bool schoolScene, indoors, blockerDirty = true;
    BoxCollider indoorBlocker;   // 학교 건물 전체를 감싸는 상자: 이 안에 들어온 빗방울은 바로 없앤다
    float nextThunder;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics() => instance = null;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Init()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        bool isSchool = GameObject.Find("Fence_Gate_L") != null; // 프롤로그 씬에서는 이름이 바뀌어 있어서 해당 안 됨
        if (instance == null)
        {
            if (!isSchool) return; // 학교에 처음 도착했을 때부터 비가 내린다
            var go = new GameObject("[RainWeather]");
            DontDestroyOnLoad(go);
            instance = go.AddComponent<RainWeather>();
        }
        instance.schoolScene = isSchool;
        instance.player = null;
        instance.blockerDirty = true;
        if (scene.name == SceneTravel.PrologueSceneName) { Destroy(instance.gameObject); instance = null; return; }
        instance.WarmStart();
    }

    // 씬이 열리는 순간 이미 비가 내리고 있는 것처럼: 빗줄기를 미리 채워 두고 빗소리도 바로 최대로
    void WarmStart()
    {
        GameObject p = GameObject.FindWithTag("Player");
        if (p != null) player = p.transform;
        blockerDirty = false;
        FitBlockerToSchool();

        indoors = !schoolScene || (player != null && IsUnderRoof(player.position));
        audioFx.SetRain(indoors ? PrologueAudio.RainMode.Indoor : PrologueAudio.RainMode.Outside);
        audioFx.SnapRain();

        rain.Clear(true);
        if (schoolScene && player != null)
        {
            rain.transform.position = new Vector3(player.position.x, spawnHeight, player.position.z);
            var emission = rain.emission;
            emission.enabled = true;
            rain.Simulate(rain.main.startLifetime.constant, true, true); // 빗방울이 바닥까지 떨어져 있는 상태로
        }
        rain.Play();
        SetupDarkness();
    }

    // 씬마다 조명을 찾아 둔다. 교실 씬은 처음 열릴 때 천장 조명을 어둡게, 학교는 실내에 있을 때만 달빛을 줄인다
    void SetupDarkness()
    {
        moon = null;
        foreach (Light l in FindObjectsByType<Light>(FindObjectsSortMode.None))
        {
            if (l.type == LightType.Directional && schoolScene && (moon == null || l.name == "Moonlight")) moon = l;
            if (!schoolScene && l.name == "Room Light" && !l.name.EndsWith("_Dimmed"))
            {
                l.intensity *= roomLightScale;
                if (roomLightScale <= 0f) l.enabled = false;
                l.name += "_Dimmed";
            }
        }
        if (moon != null) moonOutdoor = moon.intensity;
        if (!schoolScene)
        {
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
            RenderSettings.ambientLight = roomAmbient;
        }
        ApplyMoon(true);
    }

    void ApplyMoon(bool instant)
    {
        if (moon == null) return;
        float target = indoors ? Mathf.Min(indoorMoonlight, moonOutdoor) : moonOutdoor;
        moon.intensity = instant ? target : Mathf.MoveTowards(moon.intensity, target, Time.deltaTime * 0.5f);
    }

    void Awake()
    {
        audioFx = gameObject.AddComponent<PrologueAudio>();
        rain = CreateRain();
        nextThunder = Time.time + Random.Range(6f, 12f);
    }

    void Update()
    {
        if (blockerDirty) { blockerDirty = false; FitBlockerToSchool(); }
        if (player == null)
        {
            GameObject p = GameObject.FindWithTag("Player");
            if (p != null) player = p.transform;
        }

        // 학교 밖/안 판단 → 빗소리
        indoors = !schoolScene || (player != null && IsUnderRoof(player.position));
        audioFx.SetRain(indoors ? PrologueAudio.RainMode.Indoor : PrologueAudio.RainMode.Outside);
        ApplyMoon(false); // 건물에 들어가면 1초 정도에 걸쳐 어두워진다

        // 빗줄기는 학교 씬에서만, 플레이어를 따라다닌다 (높이는 고정)
        var emission = rain.emission;
        emission.enabled = schoolScene && player != null;
        if (player != null) rain.transform.position = new Vector3(player.position.x, spawnHeight, player.position.z);

        // 가끔 먼 천둥
        if (Time.time >= nextThunder)
        {
            nextThunder = Time.time + Random.Range(thunderInterval.x, thunderInterval.y);
            audioFx.Thunder(0f, indoors ? 0.45f : 0.75f);
        }
    }

    // 머리 위가 막혀 있고 사방이 벽으로 둘러싸여 있으면 건물 안 (나무 아래 같은 곳은 밖으로 본다)
    static bool IsUnderRoof(Vector3 pos)
    {
        Vector3 head = pos + Vector3.up * 0.8f;
        if (!Physics.Raycast(head, Vector3.up, 20f, ~0, QueryTriggerInteraction.Ignore)) return false;
        int walls = 0;
        foreach (Vector3 d in new[] { Vector3.forward, Vector3.back, Vector3.left, Vector3.right })
            if (Physics.Raycast(head, d, 40f, ~0, QueryTriggerInteraction.Ignore)) walls++;
        return walls >= 3;
    }

    // 빗방울이 빨라서 얇은 지붕을 뚫고 들어올 수 있으므로, 학교 건물 크기의 상자 안에서는 빗방울을 지운다
    void FitBlockerToSchool()
    {
        var trigger = rain.trigger;
        GameObject building = GameObject.Find("School_Concrete");
        Renderer[] rs = building != null ? building.GetComponentsInChildren<Renderer>() : new Renderer[0];
        if (!schoolScene || rs.Length == 0) { trigger.enabled = false; return; }
        Bounds b = rs[0].bounds;
        for (int i = 1; i < rs.Length; i++) b.Encapsulate(rs[i].bounds);
        indoorBlocker.center = b.center + Vector3.up * 0.5f;
        indoorBlocker.size = b.size + new Vector3(0.4f, 1f, 0.4f);
        trigger.enabled = true;
    }

    ParticleSystem CreateRain()
    {
        var go = new GameObject("Rain");
        go.transform.SetParent(transform, false);
        go.transform.rotation = Quaternion.identity;
        var ps = go.AddComponent<ParticleSystem>();
        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

        var main = ps.main;
        main.loop = true;
        main.duration = 1f;
        main.startLifetime = (spawnHeight + 2f) / fallSpeed;
        main.startSpeed = 0f;
        main.startSize = 0.018f;
        main.startColor = new Color(0.75f, 0.8f, 0.9f, 0.32f);
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.maxParticles = Mathf.CeilToInt(dropsPerSecond * main.startLifetime.constant * 1.2f);
        main.gravityModifier = 0f;

        var emission = ps.emission;
        emission.rateOverTime = dropsPerSecond;

        var shape = ps.shape;
        shape.shapeType = ParticleSystemShapeType.Box;
        shape.scale = new Vector3(area, 0.5f, area);

        var vel = ps.velocityOverLifetime;
        vel.enabled = true;
        vel.space = ParticleSystemSimulationSpace.World;
        vel.x = new ParticleSystem.MinMaxCurve(-1.2f, -0.6f);   // 바람에 살짝 기울어진 비
        vel.y = new ParticleSystem.MinMaxCurve(-fallSpeed * 1.1f, -fallSpeed * 0.9f);
        vel.z = new ParticleSystem.MinMaxCurve(0.2f, 0.6f);

        // 지붕·바닥·벽에 닿으면 사라진다 → 건물 안에는 비가 안 들어온다
        var col = ps.collision;
        col.enabled = true;
        col.type = ParticleSystemCollisionType.World;
        col.mode = ParticleSystemCollisionMode.Collision3D;
        col.quality = ParticleSystemCollisionQuality.Medium;
        col.lifetimeLoss = 1f;
        col.bounce = 0f;
        col.radiusScale = 0.5f;

        // 학교 건물 안에 들어온 빗방울 지우기용 상자 (레이캐스트에 안 걸리게 Ignore Raycast 레이어)
        var blockerGo = new GameObject("RainIndoorBlocker") { layer = 2 };
        blockerGo.transform.SetParent(transform, false);
        indoorBlocker = blockerGo.AddComponent<BoxCollider>();
        indoorBlocker.isTrigger = true;
        indoorBlocker.size = Vector3.zero;
        var trigger = ps.trigger;
        trigger.enabled = false;
        trigger.SetCollider(0, indoorBlocker);
        trigger.inside = ParticleSystemOverlapAction.Kill;
        trigger.enter = ParticleSystemOverlapAction.Kill;
        trigger.outside = ParticleSystemOverlapAction.Ignore;
        trigger.exit = ParticleSystemOverlapAction.Ignore;

        var r = go.GetComponent<ParticleSystemRenderer>();
        r.renderMode = ParticleSystemRenderMode.Stretch;
        r.velocityScale = 0.035f;   // 속도에 비례한 빗줄기 길이
        r.lengthScale = 1f;
        r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        r.receiveShadows = false;
        r.sharedMaterial = CreateRainMaterial();

        ps.Play();
        return ps;
    }

    static Material CreateRainMaterial()
    {
        Shader sh = Shader.Find("Universal Render Pipeline/Particles/Unlit");
        var m = new Material(sh != null ? sh : Shader.Find("Sprites/Default")) { name = "Rain_Runtime" };
        if (sh != null)
        {
            m.SetFloat("_Surface", 1f);
            m.SetFloat("_Blend", 0f);
            m.SetOverrideTag("RenderType", "Transparent");
            m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            m.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
            m.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            m.SetInt("_ZWrite", 0);
            m.SetColor("_BaseColor", Color.white);
        }
        m.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
        return m;
    }
}
