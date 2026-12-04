// ============================================================================
// GRINNERS — конструктор миров: материалы из сгенерированных текстур,
// геометрия (боксы/сферы/цилиндры) с поверхностями (лазание/хват/батут),
// лампы, вода, и ОБЪЕДИНЕНИЕ СТАТИКИ в общие меши для производительности
// (мало draw-call'ов → 60 FPS на мобильных).
// ============================================================================
using System;
using System.Collections.Generic;
using UnityEngine;

namespace Grinner.World
{
    /// <summary>Маркер: объект участвует в объединении статики.</summary>
    public class StaticBake : MonoBehaviour { }

    public static class MapKit
    {
        static readonly Dictionary<string, Material> matCache = new Dictionary<string, Material>();

        public static Material Mat(string texName, Color color, float tiling = 1f,
            Color? emission = null, float metal = 0f, float smooth = 0.55f)
        {
            string key = texName + "|" + color.GetHashCode() + "|" + tiling + "|" +
                         (emission.HasValue ? emission.Value.GetHashCode() : 0) + metal + smooth;
            if (matCache.TryGetValue(key, out var m)) return m;
            var tex = string.IsNullOrEmpty(texName) ? null : Util.Tex(texName);
            m = Util.GetMat("map_" + key, color, tex, new Vector2(tiling, tiling), emission, metal, smooth);
            matCache[key] = m;
            return m;
        }

        // ---------------- геометрия ----------------
        public static GameObject Prim(Transform parent, PrimitiveType t, string name, Vector3 pos, Vector3 scale,
            Material mat, bool collider = true, bool bake = true, Quaternion? rot = null)
        {
            var go = GameObject.CreatePrimitive(t);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.position = pos;
            go.transform.localScale = scale;
            if (rot.HasValue) go.transform.rotation = rot.Value;
            var r = go.GetComponent<MeshRenderer>();
            if (r != null && mat != null) r.sharedMaterial = mat;
            if (!collider)
            {
                var c = go.GetComponent<Collider>();
                if (c != null) UnityEngine.Object.Destroy(c);
            }
            if (bake && collider) go.AddComponent<StaticBake>();
            return go;
        }

        public static GameObject Box(Transform parent, string name, Vector3 pos, Vector3 size, Material mat,
            bool collider = true, bool climb = false, float grip = 1f, bool grab = false, bool bake = true, Quaternion? rot = null)
        {
            var go = Prim(parent, PrimitiveType.Cube, name, pos, size, mat, collider, bake, rot);
            AddSurfaces(go, climb, grip, grab);
            return go;
        }

        public static GameObject Sphere(Transform parent, string name, Vector3 pos, Vector3 scale, Material mat,
            bool collider = true, bool climb = false, float grip = 1f, bool grab = false, bool bake = true)
        {
            var go = Prim(parent, PrimitiveType.Sphere, name, pos, scale, mat, collider, bake);
            AddSurfaces(go, climb, grip, grab);
            return go;
        }

        public static GameObject Cyl(Transform parent, string name, Vector3 pos, Vector3 scale, Material mat,
            bool collider = true, bool climb = false, float grip = 1f, bool grab = false, bool bake = true, Quaternion? rot = null)
        {
            var go = Prim(parent, PrimitiveType.Cylinder, name, pos, scale, mat, collider, bake, rot);
            AddSurfaces(go, climb, grip, grab);
            return go;
        }

        public static void AddSurfaces(GameObject go, bool climb, float grip, bool grab)
        {
            if (climb)
            {
                var s = go.AddComponent<ClimbableSurface>();
                s.Grip = grip;
                s.MatName = go.name;
            }
            if (grab) go.AddComponent<GrabPoint>();
        }

        // ---------------- свет ----------------
        public static int liveLights;

        public static void Lamp(Vector3 pos, Color color, float intensity, float range, bool shadows = false)
        {
            // лимит реальных источников на карту — остальное «псевдосвет»
            if (liveLights >= 8) { EmissivePanel(pos, new Vector3(0.6f, 0.08f, 0.6f), color, Quaternion.identity); return; }
            liveLights++;
            var go = new GameObject("Lamp");
            var l = go.AddComponent<Light>();
            l.type = LightType.Point;
            l.color = color;
            l.intensity = intensity;
            l.range = range;
            l.shadows = shadows ? LightShadows.Hard : LightShadows.None;
            go.transform.position = pos;
            if (MapRoot != null) go.transform.SetParent(MapRoot, false);
        }

        public static void ResetLights() { liveLights = 0; }

        public static GameObject EmissivePanel(Vector3 pos, Vector3 size, Color color, Quaternion rot)
        {
            var mat = Mat("", color, 1f, color * 1.6f, 0f, 0.9f);
            return Box(MapRoot, "Panel", pos, size, mat, collider: false, bake: true, rot: rot);
        }

        // ---------------- вода ----------------
        public static GameObject Water(Transform parent, Vector3 pos, Vector3 size, float surfaceAlpha = 0.55f)
        {
            var mat = Mat("tex_water", new Color(0.35f, 0.75f, 0.95f, surfaceAlpha), size.x / 6f);
            mat.SetFloat("_Surface", 1f);
            mat.renderQueue = 3000;
            var go = Box(parent, "Water", pos, size, mat, collider: false, bake: false);
            var col = go.AddComponent<BoxCollider>();
            col.isTrigger = true;
            var wv = go.AddComponent<WaterVolume>();
            return go;
        }

        // ---------------- объединение статики ----------------
        public static Transform MapRoot;

        public static void BakeMerged(Transform root)
        {
            var filters = root.GetComponentsInChildren<MeshFilter>(true);
            var groups = new Dictionary<Material, List<MeshFilter>>();
            foreach (var mf in filters)
            {
                if (mf == null) continue;
                if (mf.GetComponent<StaticBake>() == null) continue;
                var mr = mf.GetComponent<MeshRenderer>();
                if (mr == null || mr.sharedMaterial == null) continue;

                // объекты с «игровыми» компонентами НЕ объединяем (их нельзя
                // уничтожать: движущиеся платформы, батуты, кнопки и т.п.)
                bool special = false;
                foreach (Component c in mf.gameObject.GetComponents<Component>())
                {
                    if (c == null) continue;
                    if (c is Transform || c is MeshFilter || c is MeshRenderer ||
                        c is MeshCollider || c is StaticBake) continue;
                    special = true;
                    break;
                }
                if (special) continue;

                var mat = mr.sharedMaterial;
                if (!groups.TryGetValue(mat, out var list)) { list = new List<MeshFilter>(); groups[mat] = list; }
                list.Add(mf);
            }

            int gi = 0;
            foreach (var kv in groups)
            {
                var list = kv.Value;
                if (list.Count < 2) continue; // одиночные объекты не трогаем

                var verts = new List<Vector3>();
                var norms = new List<Vector3>();
                var uvs = new List<Vector2>();
                var tris = new List<int>();
                bool anyClimb = false, anyGrab = false;
                float gripSum = 0, gripCnt = 0;

                foreach (var mf in list)
                {
                    var mesh = mf.sharedMesh;
                    if (mesh == null) continue;

                    var cs = mf.GetComponent<ClimbableSurface>();
                    if (cs != null) { anyClimb = true; gripSum += cs.Grip; gripCnt++; }
                    if (mf.GetComponent<GrabPoint>() != null) anyGrab = true;
                    Matrix4x4 m = mf.transform.localToWorldMatrix;
                    Matrix4x4 nm = m;
                    nm.m00 = m.m00; nm.m01 = m.m01; nm.m02 = m.m02;
                    // нормали: только поворотная часть (для одинаковых масштабов достаточно)
                    int vOff = verts.Count;
                    for (int i = 0; i < mesh.vertexCount; i++)
                    {
                        verts.Add(m.MultiplyPoint3x4(mesh.vertices[i]));
                        norms.Add(Vector3.Normalize(m.MultiplyVector(mesh.normals[i])));
                        uvs.Add(i < mesh.uv.Length ? mesh.uv[i] : Vector2.zero);
                    }
                    for (int i = 0; i < mesh.triangles.Length; i++)
                        tris.Add(mesh.triangles[i] + vOff);
                }

                if (verts.Count == 0) continue;

                var combined = new Mesh { name = "Merged_" + gi };
                combined.SetVertices(verts);
                combined.SetNormals(norms);
                combined.SetUVs(0, uvs);
                combined.SetTriangles(tris, 0);
                combined.RecalculateBounds();
                if (combined.vertices.Length > 65000) combined.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;

                var go = new GameObject("Merged_" + gi);
                go.transform.SetParent(root, false);
                go.AddComponent<MeshFilter>().sharedMesh = combined;
                go.AddComponent<MeshRenderer>().sharedMaterial = kv.Key;
                var mc = go.AddComponent<MeshCollider>();
                mc.sharedMesh = combined;
                mc.convex = false;

                // переносим игровые свойства поверхностей на общий меш
                if (anyClimb)
                {
                    var cs = go.AddComponent<ClimbableSurface>();
                    cs.Grip = gripCnt > 0 ? gripSum / gripCnt : 1f;
                }
                if (anyGrab) go.AddComponent<GrabPoint>();

                foreach (var mf in list)
                {
                    if (mf == null) continue;
                    UnityEngine.Object.Destroy(mf.gameObject);
                }
                gi++;
            }
        }
    }

    // ======================================================================
    // Контекст построения карты
    // ======================================================================
    public class MapBuilderCtx
    {
        public Transform Root;
        public MapDef Def;
        public System.Random Rng = new System.Random(1234);
        public List<Vector3> Spawns = new List<Vector3>();
        public List<Vector3> Collects = new List<Vector3>();
        public List<Vector3> Parkour = new List<Vector3>();

        public MapBuilderCtx(Transform root, MapDef def) { Root = root; Def = def; }

        public float RR(float min, float max) => (float)(Rng.NextDouble() * (max - min) + min);
        public int RI(int min, int maxInclusive) => Rng.Next(min, maxInclusive + 1);

        public GameObject Box(string name, Vector3 pos, Vector3 size, Material mat, bool climb = false, float grip = 1f,
            bool grab = false, bool collider = true, Quaternion? rot = null)
            => MapKit.Box(Root, name, pos, size, mat, collider, climb, grip, grab, true, rot);

        public GameObject Sphere(string name, Vector3 pos, Vector3 scale, Material mat, bool climb = false, float grip = 1f, bool grab = false, bool collider = true)
            => MapKit.Sphere(Root, name, pos, scale, mat, collider, climb, grip, grab, true);

        public GameObject Cyl(string name, Vector3 pos, Vector3 scale, Material mat, bool climb = false, float grip = 1f, bool grab = false, bool collider = true, Quaternion? rot = null)
            => MapKit.Cyl(Root, name, pos, scale, mat, collider, climb, grip, grab, true, rot);

        public void Lamp(Vector3 pos, Color c, float intensity = 2.2f, float range = 14f) => MapKit.Lamp(pos, c, intensity, range);
        public void Panel(Vector3 pos, Vector3 size, Color c, Quaternion? rot = null) => MapKit.EmissivePanel(pos, size, c, rot ?? Quaternion.identity);

        public GameObject Water(Vector3 pos, Vector3 size) => MapKit.Water(Root, pos, size);

        public void SpawnAt(Vector3 p) => Spawns.Add(p);
        public void BananaSpot(Vector3 p) => Collects.Add(p);
        public void ParkourNode(Vector3 p) => Parkour.Add(p);

        public SecretSpot Secret(Vector3 pos, string spotId, string hintRu, int reward = 5, string rewardAcc = null, Door linkedDoor = null)
        {
            var go = new GameObject("Secret_" + spotId);
            go.transform.SetParent(Root, false);
            go.transform.position = pos;
            var col = go.AddComponent<SphereCollider>();
            col.isTrigger = true;
            col.radius = 1.3f;
            var s = go.AddComponent<SecretSpot>();
            s.mapId = Def.id;
            s.spotId = spotId;
            s.hintRu = hintRu;
            s.reward = reward;
            s.rewardAcc = rewardAcc;
            s.linkedDoor = linkedDoor;
            // лёгкое свечение-намёк (почти незаметное)
            var glow = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            glow.transform.SetParent(go.transform, false);
            glow.transform.localScale = Vector3.one * 0.16f;
            UnityEngine.Object.Destroy(glow.GetComponent<Collider>());
            glow.GetComponent<MeshRenderer>().sharedMaterial =
                MapKit.Mat("", new Color(1f, 0.9f, 0.4f, 0.8f), 1f, new Color(1f, 0.85f, 0.3f), 0f, 1f);
            return s;
        }

        public BananaPickup Banana(Vector3 pos)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            go.transform.SetParent(Root, false);
            go.transform.position = pos;
            go.transform.localScale = new Vector3(0.16f, 0.22f, 0.16f);
            go.transform.rotation = Quaternion.Euler(0, 0, 35);
            go.GetComponent<MeshRenderer>().sharedMaterial =
                MapKit.Mat("", new Color(0.95f, 0.82f, 0.25f), 1f, new Color(0.3f, 0.25f, 0.05f), 0f, 0.5f);
            var col = go.GetComponent<Collider>();
            if (col != null) col.isTrigger = true;
            var bp = go.AddComponent<BananaPickup>();
            Collects.Add(pos);
            return bp;
        }
    }
}
