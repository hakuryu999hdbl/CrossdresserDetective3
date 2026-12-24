using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

// 挂在章节面板上，关闭面板或切回白天时恢复地图原材质。
public sealed class ChapterMapLights : MonoBehaviour
{
    [SerializeField] private SkyboxSample sky;
    [SerializeField] private Transform map;
    [SerializeField] private SpriteRenderer ship;
    [SerializeField] private Transform island;
    [SerializeField] private Shader buildingShader;
    [SerializeField] private Shader shipShader;
    [SerializeField] private Shader lightShader;
    [SerializeField] private SpriteRenderer ground;
    [SerializeField] private Shader daylightShader;

    [Header("白天效果")]
    [SerializeField, InspectorName("警示灯和航灯")] private bool dayBeacons = true;
    [SerializeField, InspectorName("海面波光")] private bool dayWater = true;
    [SerializeField, InspectorName("海鸥")] private bool dayGulls = true;

    private readonly List<(Renderer renderer, Material day, Material night)> surfaces = new();
    private readonly List<Material> materials = new();
    private readonly List<(Vector3 basePoint, float heading, float phase)> searchlights = new();
    private Material lights, signals, daylight;
    private CommandBuffer draw, scenery;
    private Mesh beacons, lamps, beam, gulls;
    private bool night;

    private void OnEnable()
    {
        if (!lights) BuildLights();
        sky.mainCamera.AddCommandBuffer(CameraEvent.BeforeForwardAlpha, scenery);
        sky.mainCamera.AddCommandBuffer(CameraEvent.AfterForwardAlpha, draw);
    }

    private void LateUpdate()
    {
        SetNight(sky.DayType == 1);
        scenery.Clear();
        draw.Clear();

        // 海面和鸟群在透明船体与围栏后面，航灯在它们前面。
        if (night || dayBeacons)
            draw.DrawMesh(beacons, Matrix4x4.identity, night ? lights : signals);
        if (!night)
        {
            if (dayWater) scenery.DrawRenderer(ground, daylight, 0, 0);
            if (dayGulls) ChapterGulls.Draw(scenery, gulls, daylight, map, Time.unscaledTime);
            return;
        }

        draw.DrawMesh(lamps, Matrix4x4.identity, lights);
        foreach (var spot in searchlights)
        {
            float sweep = Mathf.Sin(Time.unscaledTime * (0.68f + spot.phase * 0.06f) + spot.phase);
            var rotation = island.rotation * Quaternion.Euler(0, spot.heading + 36f * sweep, 0);
            draw.DrawMesh(beam, Matrix4x4.TRS(spot.basePoint, rotation, Vector3.one), lights);
        }
    }

    private void SetNight(bool value)
    {
        if (night == value) return;
        night = value;
        foreach (var surface in surfaces)
            if (surface.renderer)
                surface.renderer.sharedMaterial = night ? surface.night : surface.day;
    }

    private void OnDisable()
    {
        SetNight(false);
        if (sky && sky.mainCamera)
        {
            sky.mainCamera.RemoveCommandBuffer(CameraEvent.BeforeForwardAlpha, scenery);
            sky.mainCamera.RemoveCommandBuffer(CameraEvent.AfterForwardAlpha, draw);
        }
    }

    private void OnDestroy()
    {
        draw?.Release();
        scenery?.Release();
        foreach (var material in materials) Destroy(material);
        Destroy(beacons);
        Destroy(gulls);
        Destroy(lamps);
        Destroy(beam);
    }

    private Material CreateMaterial(Shader shader)
    {
        var material = new Material(shader);
        materials.Add(material);
        return material;
    }

    private void BuildLights()
    {
        draw = new CommandBuffer { name = "Chapter map lights" };
        scenery = new CommandBuffer { name = "Chapter map daylight" };
        lights = CreateMaterial(lightShader);
        signals = CreateMaterial(lightShader);
        signals.SetFloat("_Daylight", 1f);
        daylight = CreateMaterial(daylightShader);
        daylight.SetTexture("_MapTex", ground.sprite.texture);
        daylight.SetTexture("_ShipTex", ship.sprite.texture);
        daylight.SetVector("_Ship", ship.transform.position);
        daylight.SetVector("_ShipRight", ship.transform.right);
        daylight.SetVector("_ShipSize", Vector3.Scale(ship.sprite.bounds.size, ship.transform.lossyScale));
        gulls = ChapterGulls.Build();
        var markers = new LightMesh();
        var mesh = new LightMesh();
        var facades = new Dictionary<(Material, float), Material>();
        foreach (var building in map.GetComponentsInChildren<MeshRenderer>())
        {
            var source = building.sharedMaterial;
            if (!source || !source.HasProperty("_Illum") || building.transform.IsChildOf(island)) continue;

            // 按实际屋顶高度分组，共用同款楼的窗光贴图和夜景材质。
            float top = building.bounds.max.y;
            if (top < 4f) continue;
            float roof = Mathf.Round(top * 10f) * 0.1f;
            if (!facades.TryGetValue((source, roof), out var facade))
            {
                facade = CreateMaterial(buildingShader);
                facade.mainTexture = source.mainTexture;
                facade.SetTexture("_Illum", source.GetTexture("_Illum"));
                facade.SetFloat("_Roof", roof);
                facades.Add((source, roof), facade);
            }
            surfaces.Add((building, source, facade));

            var t = building.transform;
            float phase = Mathf.Repeat(t.position.x * 0.33f + t.position.z * 0.13f, 1f);
            // 跳过阶梯式屋顶，避免灯杆悬在较低的露台上方。
            if (top > 13f || (top > 9f && top < 10.45f && phase < 0.26f))
            {
                // 两款摩天楼的机房偏离中心，灯要落在机房顶上。
                float offset = top > 23f ? -1.76f : top > 21f ? 0.45f : 0f;
                var p = t.position + t.right * offset;
                p.y = top + (top > 20f ? 1.18f : 0.48f);
                markers.Post(p, top, 0.035f);
                markers.Lamp(p, Beacon, 1.05f, phase);
                var basePoint = new Vector3(p.x, top + 0.012f, p.z);
                mesh.Pool(basePoint, t.right * 0.7f, t.forward * 0.7f, Beacon * 0.55f, phase);
            }
        }

        AddShip(markers, mesh);
        AddIsland(markers, mesh);
        beacons = markers.Build("Chapter map beacons");
        lamps = mesh.Build("Chapter map lights");
        beam = BuildBeam();
    }

    private static readonly Color Beacon = new(1f, 0.035f, 0.045f);
    private static readonly Color Gold = new(1f, 0.54f, 0.17f);
    private static readonly Color Ice = new(0.57f, 0.82f, 1f);

    private void AddShip(LightMesh markers, LightMesh mesh)
    {
        surfaces.Add((ship, ship.sharedMaterial, CreateMaterial(shipShader)));
        // Map_Ship 原图从左上角量取的烟囱、桅杆和舷灯位置。
        Vector3 At(float x, float y)
        {
            var bounds = ship.sprite.bounds;
            return ship.transform.TransformPoint(bounds.min.x + bounds.size.x * (x / 2131f),
                bounds.max.y - bounds.size.y * (y / 540f), 0f);
        }
        markers.Lamp(At(740, 13), Beacon, 0.32f, 0f);
        markers.Lamp(At(1536, 5), Beacon, 0.29f, 0.42f);
        markers.Lamp(At(63, 356), Beacon, 0.18f);
        markers.Lamp(At(2098, 340), new Color(0.08f, 1f, 0.62f), 0.19f);
        for (int x = 260; x < 1870; x += 108)
            mesh.Lamp(At(x, 219), Gold, 0.085f);

        Vector3 bow = At(2050, 510), stern = At(15, 510);
        bow.y = stern.y = map.position.y + 0.012f;
        var length = -ship.transform.forward * 4.4f;
        mesh.Quad(stern, bow, bow + length, stern + length, Gold, Shape.Reflection);
    }

    private void AddIsland(LightMesh markers, LightMesh mesh)
    {
        // 园区局部坐标。灯柱立在三座岗楼上，远处的一盏扫向左侧空地。
        void Tower(float x, float z, float heading, float phase)
        {
            var foot = island.TransformPoint(x, 0f, z);
            var head = foot + Vector3.up * LampHeight;
            markers.Post(head, foot.y + 2.91f, 0.06f);
            markers.Post(head + Vector3.up * 0.13f, head.y - 0.16f, 0.25f);
            mesh.Lamp(head, Ice, 1.65f);
            searchlights.Add((foot, heading, phase));
        }
        Tower(2.24f, 0.4f, -104f, 0.5f);
        Tower(10.57f, 0.42f, 91f, 2.1f);
        Tower(7.44f, 12.3f, -54f, 4.6f);

        foreach (var fence in island.GetComponentsInChildren<SpriteRenderer>())
        {
            float half = fence.localBounds.extents.x;
            for (int i = 0; i < 5; i++)
            {
                var p = fence.transform.TransformPoint(half * (i * 0.5f - 1f), fence.localBounds.max.y, 0);
                if (i == 0 || i == 4) markers.Lamp(p, Beacon, 0.84f);
                else mesh.Lamp(p, Gold * 0.85f, 0.84f);
            }
        }
    }

    private const float LampHeight = 5.25f;
    private static Mesh BuildBeam()
    {
        var mesh = new LightMesh();
        var start = Vector3.up * LampHeight;
        var end = Vector3.forward * 10.5f + Vector3.up * 0.02f;
        // 光锥以地面椭圆为底，光束与光斑在同一平面相接。
        var w = Vector3.right * 1.45f;
        var d = Vector3.forward * 3.15f;
        Vector3 Rim(float angle) => w * Mathf.Cos(angle) + d * Mathf.Sin(angle);
        Vector3 Normal(float angle) =>
            Vector3.Cross(Rim(angle + Mathf.PI * 0.5f), end + Rim(angle) - start).normalized;
        const int sides = 32;
        for (int i = 0; i < sides; i++)
        {
            float a = i * 2f * Mathf.PI / sides;
            float b = (i + 1) * 2f * Mathf.PI / sides;
            mesh.Quad(start + Rim(a) * 0.05f, start + Rim(b) * 0.05f,
                end + Rim(b), end + Rim(a), Ice, Shape.Beam, Normal(a), Normal(b));
        }
        mesh.Pool(end, w, d, Ice);
        return mesh.Build("Watchtower searchlight");
    }

    // 对应 ChapterLights.shader 的顶点数据，所有静态灯点合在一个网格中。
    private enum Shape { Lamp, Metal, Reflection, Beam, Pool }

    private sealed class LightMesh
    {
        private readonly List<Vector3> vertices = new();
        private readonly List<Vector3> normals = new();
        private readonly List<Color> colors = new();
        private readonly List<Vector4> uv = new();
        private readonly List<int> indices = new();

        public void Lamp(Vector3 p, Color color, float radius, float phase = -1f)
        {
            color.a = radius;
            Quad(p, p, p, p, color, Shape.Lamp, phase: phase);
        }

        public void Pool(Vector3 p, Vector3 w, Vector3 d, Color color, float phase = -1f)
        {
            Quad(p - w - d, p + w - d, p + w + d, p - w + d, color, Shape.Pool, phase: phase);
        }

        public void Post(Vector3 head, float bottom, float radius)
        {
            var foot = new Vector3(head.x, bottom, head.z);
            var metal = new Color(0.09f, 0.12f, 0.16f);
            var x = Vector3.right * radius;
            var z = Vector3.forward * radius;
            Quad(foot - x, foot + x, head + x, head - x, metal, Shape.Metal);
            Quad(foot - z, foot + z, head + z, head - z, metal, Shape.Metal);
        }

        public void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Color color, Shape shape,
            Vector3 left = default, Vector3 right = default, float phase = -1f)
        {
            int n = vertices.Count;
            vertices.AddRange(new[] { a, b, c, d });
            for (int i = 0; i < 4; i++)
            {
                colors.Add(color);
                bool isLeft = i == 0 || i == 3;
                normals.Add(isLeft ? left : right);
                uv.Add(new Vector4(isLeft ? 0 : 1, i < 2 ? 0 : 1, (float)shape, phase));
            }
            indices.AddRange(new[] { n, n + 1, n + 2, n, n + 2, n + 3 });
        }

        public Mesh Build(string name)
        {
            var mesh = new Mesh { name = name };
            mesh.SetVertices(vertices);
            mesh.SetNormals(normals);
            mesh.SetColors(colors);
            mesh.SetUVs(0, uv);
            mesh.SetTriangles(indices, 0);
            mesh.UploadMeshData(true);
            return mesh;
        }
    }
}
