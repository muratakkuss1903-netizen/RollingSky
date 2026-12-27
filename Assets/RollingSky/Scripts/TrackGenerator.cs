using System;
using System.Collections.Generic;
using UnityEngine;

namespace RollingSky
{
    /// <summary>
    /// Modüler sonsuz pist üretici (20 m segmentler). Godot sürümündeki desenlerin Unity karşılığı.
    /// </summary>
    public class TrackGenerator : MonoBehaviour
    {
        public event Action<int> BiomeChanged;

        public const float SegmentLength = 20f;
        const int AheadSegments = 7;
        const int BehindSegments = 2;
        public const float TrackWidth = 7f;
        // Ekran solundan sağa sıralanmıştır (Unity kamera -Z'ye bakar; ekran solu = +X).
        static readonly float[] LanesX = { 2.2f, 0f, -2.2f };
        public const int FinishIndex = 50; // 50 × 20 m = 1000 m ZAFER

        class PathSeg { public Vector3 Start; }
        readonly Dictionary<int, PathSeg> _pathSegs = new Dictionary<int, PathSeg>();
        Vector3 _nextSegStart = Vector3.zero;
        float _spawnBaseDist;
        int _difficulty = 1;
        PlayerBall _playerBall;

        static readonly Color[] FloorTints =
        {
            new Color(1f, 1f, 1f), new Color(1f, 0.72f, 0.85f), new Color(0.75f, 0.85f, 1f),
            new Color(0.85f, 1f, 0.9f), new Color(1f, 0.9f, 0.7f),
        };

        static readonly Color[] Accents =
        {
            new Color(0f, 0.9f, 1f), new Color(1f, 0f, 0.6f), new Color(0.55f, 0.4f, 1f),
            new Color(0f, 1f, 0.65f), new Color(1f, 0.6f, 0f),
        };

        readonly Dictionary<int, GameObject> _segments = new Dictionary<int, GameObject>();
        readonly Material[] _floorMats = new Material[5];
        readonly Material[] _accentMats = new Material[5];
        Material _darkMat;
        Material _hazardMat;
        Material _wallMat;
        Material _movingMat;
        Material _gemMat;
        Material _coreMat;
        Material _goldMat;
        Material _cyanGateMat;

        Transform _player;
        int _nextIndex;
        int _currentBiome = -1;
        Texture2D _floorTex;
        Texture2D _hazardTex;

        void Awake()
        {
            _floorTex = Resources.Load<Texture2D>("Textures/floor_texture");
            _hazardTex = Resources.Load<Texture2D>("Textures/hazard_texture");
            if (_floorTex != null)
            {
                _floorTex.wrapMode = TextureWrapMode.Repeat;
                _floorTex.anisoLevel = 8;
                _floorTex.filterMode = FilterMode.Trilinear;
            }
            if (_hazardTex != null)
            {
                _hazardTex.wrapMode = TextureWrapMode.Repeat;
                _hazardTex.anisoLevel = 8;
                _hazardTex.filterMode = FilterMode.Trilinear;
            }
            BuildMaterials();
        }

        void Start()
        {
            var pb = UnityEngine.Object.FindAnyObjectByType<PlayerBall>();
            if (pb != null) { _player = pb.transform; _playerBall = pb; }
            EnsureSegments();
        }

        void BuildMaterials()
        {
            for (int i = 0; i < 5; i++)
            {
                var fm = PlayerBall.MakeLitMaterial(FloorTints[i], 0.1f, 0.55f);
                if (_floorTex != null)
                {
                    fm.mainTexture = _floorTex;
                    fm.mainTextureScale = new Vector2(3f, 12f);
                }
                _floorMats[i] = fm;
                _accentMats[i] = PlayerBall.MakeEmissiveMaterial(Accents[i], 1.8f);
            }
            _darkMat = PlayerBall.MakeLitMaterial(new Color(0.09f, 0.1f, 0.2f), 0f, 0.3f);

            _hazardMat = PlayerBall.MakeLitMaterial(new Color(0.95f, 0.75f, 0.1f), 0f, 0.45f);
            if (_hazardTex != null)
            {
                _hazardMat.mainTexture = _hazardTex;
                _hazardMat.mainTextureScale = new Vector2(2f, 1f);
            }

            _wallMat = PlayerBall.MakeLitMaterial(new Color(0.85f, 0.12f, 0.75f), 0.15f, 0.35f);
            if (_hazardTex != null)
            {
                _wallMat.mainTexture = _hazardTex;
                _wallMat.mainTextureScale = new Vector2(2f, 2f);
                _wallMat.color = new Color(0.9f, 0.35f, 0.85f);
            }

            _movingMat = PlayerBall.MakeEmissiveMaterial(new Color(1f, 0.45f, 0.05f), 0.35f);
            _gemMat = PlayerBall.MakeLitMaterial(new Color(0.65f, 0.9f, 1f), 0.85f, 0.2f);
            _gemMat.EnableKeyword("_EMISSION");
            _gemMat.SetColor("_EmissionColor", new Color(0.15f, 0.8f, 0.95f, 1f));
            if (_gemMat.HasProperty("_Cull")) _gemMat.SetInt("_Cull", 0);
            _coreMat = PlayerBall.MakeEmissiveMaterial(new Color(0.85f, 1f, 1f), 2f);
            _goldMat = PlayerBall.MakeEmissiveMaterial(new Color(1f, 0.85f, 0.2f), 1.8f);
            _cyanGateMat = PlayerBall.MakeEmissiveMaterial(new Color(0f, 0.9f, 1f), 1.6f);
        }

        void Update()
        {
            if (_player == null) return;
            EnsureSegments();
            CleanupSegments();
        }

        public void ResetTrack()
        {
            foreach (var kv in _segments)
            {
                if (kv.Value != null) Destroy(kv.Value);
            }
            _segments.Clear();
            _pathSegs.Clear();
            _nextSegStart = Vector3.zero;
            _nextIndex = 0;
            _currentBiome = -1;
            EnsureSegments();
        }

        /// <summary>Zorluk: 0=Kolay (daha seyrek engel), 1=Normal, 2=Zor (uzun boşluk, hızlı hareketli engel).</summary>
        public void SetDifficulty(int d)
        {
            _difficulty = Mathf.Clamp(d, 0, 2);
        }

        public static Vector3 ForwardFromDeg(float deg)
        {
            float r = deg * Mathf.Deg2Rad;
            return new Vector3(Mathf.Sin(r), 0f, -Mathf.Cos(r));
        }

        /// <summary>Mesafeye göre yol yön açısı (derece). Sürekli eğrilik: sinüzoidal oval virajlar.</summary>
        public static float HeadingDegAt(float s)
        {
            return 28f * Mathf.Sin(2f * Mathf.PI * s / 220f);
        }

        /// <summary>Ekran-sağ vektörü (yön açısından).</summary>
        public static Vector3 RightFromDeg(float deg)
        {
            float r = deg * Mathf.Deg2Rad;
            return new Vector3(-Mathf.Cos(r), 0f, -Mathf.Sin(r));
        }

        static Vector3 IntegrateFrom(Vector3 start, float fromDist, float toDist)
        {
            Vector3 p = start;
            float d = fromDist;
            while (d < toDist - 0.001f)
            {
                float step = Mathf.Min(1f, toDist - d);
                p += ForwardFromDeg(HeadingDegAt(d + step * 0.5f)) * step;
                d += step;
            }
            return p;
        }

        /// <summary>Yay mesafesinde (metre) pist merkez noktasını ve yön açısını verir.</summary>
        public void GetPathFrame(float distance, out Vector3 point, out float headingDeg)
        {
            headingDeg = HeadingDegAt(distance);
            int idx = Mathf.Max(Mathf.FloorToInt(distance / SegmentLength), 0);
            int fromIdx = idx;
            while (fromIdx > 0 && !_pathSegs.ContainsKey(fromIdx)) fromIdx--;
            if (_pathSegs.TryGetValue(fromIdx, out PathSeg seg))
            {
                point = IntegrateFrom(seg.Start, fromIdx * SegmentLength, distance);
            }
            else
            {
                point = _player != null ? _player.position : Vector3.zero;
            }
        }

        /// <summary>
        /// Topun konumunu piste izdüşürür: yay mesafesi, merkez noktası, yön açısı ve yanal kaymayı verir.
        /// Böylece virajlarda "kayma" oluşmaz; kontrol gerçek pist konumuna göre yapılır.
        /// </summary>
        public void ProjectOnPath(Vector3 pos, float hintDist, out Vector3 point, out float headingDeg, out float lateral, out float dist)
        {
            float best = Mathf.Max(0f, hintDist);
            float bestSq = float.MaxValue;
            Vector3 bestP = pos;
            float start = Mathf.Max(0f, hintDist - 6f);
            float end = hintDist + 6f;
            for (float d = start; d <= end + 0.001f; d += 0.5f)
            {
                GetPathFrame(d, out Vector3 p, out float h);
                float dx = pos.x - p.x;
                float dz = pos.z - p.z;
                float sq = dx * dx + dz * dz;
                if (sq < bestSq) { bestSq = sq; best = d; bestP = p; }
            }
            dist = best;
            point = bestP;
            headingDeg = HeadingDegAt(best);
            lateral = Vector3.Dot(pos - point, RightFromDeg(headingDeg));
        }

        int PlayerSegmentIndex()
        {
            if (_playerBall != null)
                return Mathf.Max(Mathf.FloorToInt(_playerBall.DistanceTravelled / SegmentLength), 0);
            if (_player == null) return 0;
            return Mathf.Max(Mathf.FloorToInt(-_player.position.z / SegmentLength), 0);
        }

        void EnsureSegments()
        {
            if (_player == null) return;
            int playerIdx = PlayerSegmentIndex();
            int target = playerIdx + AheadSegments;
            while (_nextIndex <= target)
            {
                SpawnSegment(_nextIndex);
                _nextIndex++;
            }
            int biome = (playerIdx / 5) % FloorTints.Length;
            if (biome != _currentBiome)
            {
                _currentBiome = biome;
                BiomeChanged?.Invoke(biome);
            }
        }

        void CleanupSegments()
        {
            int keepFrom = Mathf.Max(PlayerSegmentIndex() - BehindSegments, 0);
            var toRemove = new List<int>();
            foreach (var key in _segments.Keys)
                if (key < keepFrom) toRemove.Add(key);
            foreach (int idx in toRemove)
            {
                var node = _segments[idx];
                _segments.Remove(idx);
                _pathSegs.Remove(idx);
                if (node != null) Destroy(node);
            }
        }

        // ------------------------------------------------------------------ yardımcılar

        GameObject MakeBox(Transform parent, string name, Vector3 size, Vector3 pos, Material mat, bool withCollider)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localScale = size;
            go.transform.localPosition = pos;
            if (!withCollider)
            {
                var col = go.GetComponent<Collider>();
                if (col != null) Destroy(col);
            }
            if (mat != null) go.GetComponent<MeshRenderer>().sharedMaterial = mat;
            return go;
        }

        /// <summary>Yay mesafesinde, pist yerel X konumunda ve yükseklikte kutu oluşturur (segment kökü dönmesizdir).</summary>
        GameObject MakeBoxAtDist(GameObject parent, string name, Vector3 size, float distAbs, float localX, float y, Material mat, bool withCollider)
        {
            GetPathFrame(distAbs, out Vector3 center, out float heading);
            Vector3 worldPos = center - RightFromDeg(heading) * localX + Vector3.up * y;
            var go = MakeBox(parent.transform, name, size, worldPos - parent.transform.position, mat, withCollider);
            go.transform.localRotation = Quaternion.Euler(0f, -heading, 0f);
            return go;
        }

        void ApplyFloor(GameObject root, int idx, float gapLen)
        {
            int biome = (idx / 5) % Accents.Length;
            var accent = _accentMats[biome];
            float baseDist = idx * SegmentLength;
            float gapStart = baseDist + 8f;
            float gapEnd = gapStart + gapLen;

            // 4 m'lik dilimler halinde bükümlü zemin (yumuşak viraj geometrisi)
            for (int j = 0; j < 5; j++)
            {
                float dMid = baseDist + j * 4f + 2f;
                if (gapLen > 0f && dMid > gapStart && dMid < gapEnd) continue;
                MakeBoxAtDist(root, "Floor", new Vector3(TrackWidth, 1f, 4.05f), dMid, 0f, -0.5f, _floorMats[biome], true);
                MakeBoxAtDist(root, "Rail", new Vector3(0.22f, 0.22f, 4.05f), dMid, TrackWidth * 0.5f + 0.12f, 0.16f, accent, false);
                MakeBoxAtDist(root, "Rail", new Vector3(0.22f, 0.22f, 4.05f), dMid, -(TrackWidth * 0.5f + 0.12f), 0.16f, accent, false);
            }
            MakeBoxAtDist(root, "Support", new Vector3(1.6f, 7f, 18f), baseDist + 10f, 0f, -4.6f, _darkMat, false);
        }

        void AddObstacle(GameObject parent, string kind, Vector3 pos, Vector3 size, float amplitude = 0f, float speed = 1.4f)
        {
            float dist = _spawnBaseDist - pos.z;
            GetPathFrame(dist, out Vector3 center, out float heading);
            Vector3 worldPos = center - RightFromDeg(heading) * pos.x;
            var root = new GameObject("Obstacle_" + kind);
            // Not: Özel tag kullanılmıyor; engel, üzerindeki ObstacleBlock bileşeniyle tanınır.
            root.transform.SetParent(parent.transform, false);
            root.transform.localPosition = worldPos - parent.transform.position;
            root.transform.localRotation = Quaternion.Euler(0f, -heading, 0f);

            var col = root.AddComponent<BoxCollider>();
            col.size = size;
            col.center = new Vector3(0f, size.y * 0.5f, 0f);

            var block = root.AddComponent<ObstacleBlock>();
            block.Configure(kind, size, amplitude, speed);

            Material mat = kind == "wall" ? _wallMat : (kind == "moving" ? _movingMat : _hazardMat);
            MakeBox(root.transform, "Block", size, new Vector3(0f, size.y * 0.5f, 0f), mat, false);

            var stripMat = PlayerBall.MakeEmissiveMaterial(new Color(1f, 0.85f, 0.25f), 1.4f);
            MakeBox(root.transform, "TopStrip", new Vector3(size.x + 0.06f, 0.12f, size.z + 0.06f),
                new Vector3(0f, size.y + 0.05f, 0f), stripMat, false);
        }

        static Mesh _gemMesh;

        /// <summary>Fasetli elmas modeli: üst tabla + taç + kuşak + alt sivri uç (6 köşeli, düz gölgeli).</summary>
        static Mesh GemMesh()
        {
            if (_gemMesh != null) return _gemMesh;
            var verts = new List<Vector3>();
            void Tri(Vector3 a, Vector3 b, Vector3 c)
            {
                Vector3 n = Vector3.Cross(b - a, c - a);
                if (Vector3.Dot(n, (a + b + c) / 3f) < 0f) { var t = b; b = c; c = t; }
                verts.Add(a); verts.Add(b); verts.Add(c);
            }
            const int seg = 6;
            var topRing = new Vector3[seg];
            var girdle = new Vector3[seg];
            for (int i = 0; i < seg; i++)
            {
                float a = i * Mathf.PI * 2f / seg + Mathf.PI / 6f;
                var dir = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                topRing[i] = dir * 0.34f + Vector3.up * 0.42f;
                girdle[i] = dir * 0.55f;
            }
            var topCenter = Vector3.up * 0.55f;
            var bottom = Vector3.up * -0.62f;
            for (int i = 0; i < seg; i++)
            {
                int j = (i + 1) % seg;
                Tri(topCenter, topRing[j], topRing[i]);
                Tri(topRing[i], girdle[i], girdle[j]);
                Tri(topRing[i], girdle[j], topRing[j]);
                Tri(girdle[i], bottom, girdle[j]);
            }
            var mesh = new Mesh();
            mesh.name = "DiamondGem";
            mesh.SetVertices(verts);
            // Üçgen indeksi olmadan mesh çizilmez (vertex sayısı tek başına yetmez)
            var indices = new int[verts.Count];
            for (int i = 0; i < indices.Length; i++) indices[i] = i;
            mesh.SetTriangles(indices, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            _gemMesh = mesh;
            return mesh;
        }

        void AddCoin(GameObject parent, Vector3 pos)
        {
            float dist = _spawnBaseDist - pos.z;
            GetPathFrame(dist, out Vector3 center, out float heading);
            Vector3 worldPos = center - RightFromDeg(heading) * pos.x + Vector3.up * pos.y;
            var root = new GameObject("Coin");
            root.transform.SetParent(parent.transform, false);
            root.transform.localPosition = worldPos - parent.transform.position;
            root.transform.localRotation = Quaternion.Euler(0f, -heading, 0f);
            var col = root.AddComponent<SphereCollider>();
            col.isTrigger = true;
            col.radius = 0.6f;

            var spin = new GameObject("Spin");
            spin.transform.SetParent(root.transform, false);
            var meshGo = new GameObject("Gem");
            meshGo.transform.SetParent(spin.transform, false);
            var mf = meshGo.AddComponent<MeshFilter>();
            mf.sharedMesh = GemMesh();
            var mr = meshGo.AddComponent<MeshRenderer>();
            mr.sharedMaterial = _gemMat;

            var coin = root.AddComponent<Coin>();
            coin.Spinner = spin.transform;
        }

        void AddCoinLine(GameObject parent, float x, float zStart, int count, float y = 0.9f)
        {
            for (int i = 0; i < count; i++)
                AddCoin(parent, new Vector3(x, y, zStart - i * 1.3f));
        }

        void AddCoinArc(GameObject parent, float x, float centerZ, float span, float peakY)
        {
            int count = 7;
            for (int i = 0; i < count; i++)
            {
                float t = (float)i / (count - 1);
                float z = centerZ + span * 0.5f - t * span;
                float y = 0.75f + Mathf.Sin(t * Mathf.PI) * (peakY - 0.75f);
                AddCoin(parent, new Vector3(x, y, z));
            }
        }

        // ------------------------------------------------------------------ desenler

        void SpawnSegment(int idx)
        {
            float baseDist = idx * SegmentLength;
            var root = new GameObject("Segment_" + idx);
            root.transform.SetParent(transform, false);
            root.transform.localPosition = _nextSegStart;
            _segments[idx] = root;
            _pathSegs[idx] = new PathSeg { Start = _nextSegStart };
            _nextSegStart = IntegrateFrom(_nextSegStart, baseDist, baseDist + SegmentLength);
            _spawnBaseDist = baseDist;

            var rng = new System.Random(987654 + idx * 137);
            int pattern = idx < 3 ? -1 : (idx - 3) % 8;
            float gapLen = (pattern == 2)
                ? Mathf.Clamp(3.4f + idx * 0.015f, 3.4f, _difficulty == 2 ? 5.6f : 4.8f)
                : 0f;
            ApplyFloor(root, idx, gapLen);
            ApplyPattern(root, idx, rng);

            if (idx == 0) AddStartGate(root);
            if (idx == FinishIndex) AddFinishGate(root);
        }

        void ApplyPattern(GameObject root, int idx, System.Random rng)
        {
            if (idx < 3)
            {
                if (idx == 2) AddCoinLine(root, LanesX[1], -4f, 6);
                return;
            }

            int pattern = (idx - 3) % 8;

            // Kolay modda engellerin bir kısmı atlanır (yalnızca elmas çizgisi)
            if (_difficulty == 0 && pattern != 2 && pattern != 6 && rng.NextDouble() < 0.4)
            {
                AddCoinLine(root, LanesX[1], -6f, 5);
                return;
            }

            // Viraj segmentlerinde duvar/çift blok deseni yok:
            // yön değiştirirken şerit değiştirmek zaten zor; engel tek blokla sınırlı kalır.
            bool isTurnSegment = Mathf.Abs(HeadingDegAt(idx * SegmentLength + 10f)) > 3f;
            if (isTurnSegment && (pattern == 7 || pattern == 5)) pattern = 1;

            switch (pattern)
            {
                case 0: // tam genişlik bariyer
                    AddObstacle(root, "block", new Vector3(0f, 0f, -11f), new Vector3(TrackWidth, 0.85f, 0.8f));
                    AddCoinArc(root, LanesX[1], -11f, 7f, 2.1f);
                    break;
                case 1: // tek şerit blok
                {
                    int lane = rng.Next(0, 3);
                    AddObstacle(root, "block", new Vector3(LanesX[lane], 0f, -10f), new Vector3(2f, 1.15f, 1f));
                    AddCoinLine(root, LanesX[(lane + 1) % 3], -5f, 5);
                    break;
                }
                case 2: // boşluk (zemin dilimleri ApplyFloor'da atlanır)
                {
                    AddCoinArc(root, LanesX[1], -10f, 8f, 2f);
                    break;
                }
                case 3: // boş şeritli duvar
                {
                    int freeLane = rng.Next(0, 3);
                    for (int li = 0; li < 3; li++)
                    {
                        if (li == freeLane) continue;
                        AddObstacle(root, "wall", new Vector3(LanesX[li], 0f, -12f), new Vector3(2.3f, 2.6f, 1f));
                    }
                    AddCoinLine(root, LanesX[freeLane], -7f, 5);
                    break;
                }
                case 4: // hareketli blok
                {
                    int startLane = rng.Next(0, 3);
                    AddObstacle(root, "moving", new Vector3(LanesX[startLane], 0f, -11f),
                        new Vector3(2f, 1.2f, 1f), 2.1f, (1.3f + idx * 0.008f) * (_difficulty == 2 ? 1.35f : 1f));
                    AddCoinArc(root, LanesX[1], -11f, 7f, 2f);
                    break;
                }
                case 5: // çift blok
                {
                    int laneA = rng.Next(0, 3);
                    int laneB = rng.Next(0, 3);
                    AddObstacle(root, "block", new Vector3(LanesX[laneA], 0f, -6f), new Vector3(2f, 1f, 0.9f));
                    AddObstacle(root, "block", new Vector3(LanesX[laneB], 0f, -16f), new Vector3(2f, 1f, 0.9f));
                    AddCoinLine(root, LanesX[(laneA + 1) % 3], -4f, 3);
                    break;
                }
                case 6: // zigzag elmas
                    for (int i = 0; i < 7; i++)
                        AddCoin(root, new Vector3(LanesX[i % 3], 0.9f, -3f - i * 2f));
                    break;
                case 7: // boş şeritli duvar + kemer
                {
                    int freeLane = rng.Next(0, 3);
                    for (int li = 0; li < 3; li++)
                    {
                        if (li == freeLane) continue;
                        AddObstacle(root, "wall", new Vector3(LanesX[li], 0f, -7f), new Vector3(2.3f, 2.4f, 1f));
                    }
                    AddCoinLine(root, LanesX[freeLane], -4f, 3);
                    AddCoinArc(root, LanesX[freeLane], -15f, 6f, 1.9f);
                    break;
                }
            }

            if (idx % 6 == 4)
                AddCoinLine(root, LanesX[rng.Next(0, 3)], -16.5f, 3);
        }

        void AddStartGate(GameObject root)
        {
            float d = _spawnBaseDist + 2f;
            MakeBoxAtDist(root, "StartPillar", new Vector3(0.5f, 4.5f, 0.5f), d, 3.9f, 2.25f, _cyanGateMat, false);
            MakeBoxAtDist(root, "StartPillar", new Vector3(0.5f, 4.5f, 0.5f), d, -3.9f, 2.25f, _cyanGateMat, false);
            MakeBoxAtDist(root, "StartBeam", new Vector3(8.3f, 0.6f, 0.6f), d, 0f, 4.6f, _cyanGateMat, false);
        }

        void AddFinishGate(GameObject root)
        {
            float d = _spawnBaseDist + 1f;
            MakeBoxAtDist(root, "FinishPillar", new Vector3(0.6f, 5.5f, 0.6f), d, 3.9f, 2.75f, _goldMat, false);
            MakeBoxAtDist(root, "FinishPillar", new Vector3(0.6f, 5.5f, 0.6f), d, -3.9f, 2.75f, _goldMat, false);
            MakeBoxAtDist(root, "FinishBeam", new Vector3(8.4f, 0.8f, 0.8f), d, 0f, 5.6f, _goldMat, false);
            AddCoinLine(root, 0f, 2f, 5, 1.3f);
        }
    }
}
