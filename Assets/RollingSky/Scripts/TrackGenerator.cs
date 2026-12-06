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

        class PathSeg { public Vector3 Start; public float HeadingDeg; }
        readonly Dictionary<int, PathSeg> _pathSegs = new Dictionary<int, PathSeg>();
        Vector3 _pathEnd = Vector3.zero;
        float _pathHeadingDeg;
        int _turnRemaining;
        float _turnDelta;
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
            _gemMat = PlayerBall.MakeEmissiveMaterial(new Color(0.15f, 0.95f, 1f), 1.6f);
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
            _pathEnd = Vector3.zero;
            _pathHeadingDeg = 0f;
            _turnRemaining = 0;
            _turnDelta = 0f;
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

        /// <summary>Yay mesafesinde (metre) pist merkez noktasını ve yön açısını verir.</summary>
        public void GetPathFrame(float distance, out Vector3 point, out float headingDeg)
        {
            int idx = Mathf.Max(Mathf.FloorToInt(distance / SegmentLength), 0);
            if (_pathSegs.TryGetValue(idx, out PathSeg seg))
            {
                point = seg.Start + ForwardFromDeg(seg.HeadingDeg) * (distance - idx * SegmentLength);
                headingDeg = seg.HeadingDeg;
            }
            else
            {
                point = _player != null ? _player.position : Vector3.zero;
                headingDeg = _pathHeadingDeg;
            }
        }

        void AdvanceHeading(int spawnedIdx, System.Random rng)
        {
            // Her ~180 m'de bir düzenli viraj (rastgeleliğe kalmadan garantili)
            if (_turnRemaining <= 0 && spawnedIdx >= 8 && spawnedIdx % 9 == 0)
            {
                _turnDelta = rng.NextDouble() < 0.5 ? -8f : 8f;
                if (_pathHeadingDeg + _turnDelta * 4f > 50f || _pathHeadingDeg + _turnDelta * 4f < -50f)
                    _turnDelta = -_turnDelta;
                _turnRemaining = 4;
            }
            if (_turnRemaining > 0)
            {
                _pathHeadingDeg = Mathf.Clamp(_pathHeadingDeg + _turnDelta, -50f, 50f);
                _turnRemaining--;
            }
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

        void MakeFloor(Transform parent, int idx, float length, float zCenter)
        {
            if (length <= 0.05f) return;
            int biome = (idx / 5) % FloorTints.Length;
            MakeBox(parent, "Floor", new Vector3(TrackWidth, 1f, length),
                new Vector3(0f, -0.5f, zCenter), _floorMats[biome], true);
        }

        void ApplyFloor(GameObject root, int idx, float length)
        {
            MakeFloor(root.transform, idx, length, -length * 0.5f);
            int biome = (idx / 5) % Accents.Length;
            var accent = _accentMats[biome];
            foreach (float sx in new[] { -1f, 1f })
            {
                MakeBox(root.transform, "Rail", new Vector3(0.22f, 0.22f, length),
                    new Vector3(sx * (TrackWidth * 0.5f + 0.12f), 0.16f, -length * 0.5f), accent, false);
            }
            MakeBox(root.transform, "Support", new Vector3(1.6f, 7f, length * 0.9f),
                new Vector3(0f, -4.6f, -length * 0.5f), _darkMat, false);
        }

        void RebuildFloorWithGap(GameObject root, int idx, float gapLen)
        {
            var floors = new List<GameObject>();
            for (int i = 0; i < root.transform.childCount; i++)
            {
                var child = root.transform.GetChild(i);
                if (child.name == "Floor") floors.Add(child.gameObject);
            }
            foreach (var f in floors) Destroy(f);

            float gapStart = -8f;
            MakeFloor(root.transform, idx, Mathf.Abs(gapStart), gapStart * 0.5f);
            float secondStart = Mathf.Abs(gapStart) + gapLen;
            float secondLen = SegmentLength - secondStart;
            MakeFloor(root.transform, idx, secondLen, -(secondStart + secondLen * 0.5f));
        }

        void AddObstacle(GameObject parent, string kind, Vector3 pos, Vector3 size, float amplitude = 0f, float speed = 1.4f)
        {
            var root = new GameObject("Obstacle_" + kind);
            // Not: Özel tag kullanılmıyor; engel, üzerindeki ObstacleBlock bileşeniyle tanınır.
            root.transform.SetParent(parent.transform, false);
            root.transform.localPosition = pos;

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

        void AddCoin(GameObject parent, Vector3 pos)
        {
            var root = new GameObject("Coin");
            root.transform.SetParent(parent.transform, false);
            root.transform.localPosition = pos;
            var col = root.AddComponent<SphereCollider>();
            col.isTrigger = true;
            col.radius = 0.6f;

            var spin = new GameObject("Spin");
            spin.transform.SetParent(root.transform, false);
            var mesh = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            mesh.name = "Gem";
            mesh.transform.SetParent(spin.transform, false);
            mesh.transform.localScale = new Vector3(0.55f, 1f, 0.28f);
            Destroy(mesh.GetComponent<Collider>());
            mesh.GetComponent<MeshRenderer>().sharedMaterial = _gemMat;

            var core = GameObject.CreatePrimitive(PrimitiveType.Cube);
            core.name = "Core";
            core.transform.SetParent(mesh.transform, false);
            core.transform.localScale = new Vector3(0.62f, 0.62f, 0.62f);
            core.transform.localRotation = Quaternion.Euler(0f, 0f, 45f);
            Destroy(core.GetComponent<Collider>());
            core.GetComponent<MeshRenderer>().sharedMaterial = _coreMat;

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
            var root = new GameObject("Segment_" + idx);
            root.transform.SetParent(transform, false);
            root.transform.localPosition = _pathEnd;
            root.transform.localRotation = Quaternion.Euler(0f, -_pathHeadingDeg, 0f);
            _segments[idx] = root;
            _pathSegs[idx] = new PathSeg { Start = _pathEnd, HeadingDeg = _pathHeadingDeg };
            _pathEnd = _pathEnd + ForwardFromDeg(_pathHeadingDeg) * SegmentLength;

            var rng = new System.Random(987654 + idx * 137);
            ApplyFloor(root, idx, SegmentLength);
            ApplyPattern(root, idx, rng);

            if (idx == 0) AddStartGate(root);
            if (idx == FinishIndex) AddFinishGate(root);
            AdvanceHeading(idx, rng);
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
            bool isTurnSegment = _pathSegs.TryGetValue(idx, out PathSeg curSeg) &&
                                 _pathSegs.TryGetValue(idx - 1, out PathSeg prevSeg) &&
                                 Mathf.Abs(curSeg.HeadingDeg - prevSeg.HeadingDeg) > 0.01f;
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
                case 2: // boşluk
                {
                    float gapLen = Mathf.Clamp(3.4f + idx * 0.015f, 3.4f, _difficulty == 2 ? 5.6f : 4.8f);
                    RebuildFloorWithGap(root, idx, gapLen);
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
            foreach (float sx in new[] { -1f, 1f })
                MakeBox(root.transform, "StartPillar", new Vector3(0.5f, 4.5f, 0.5f),
                    new Vector3(sx * 3.9f, 2.25f, -2f), _cyanGateMat, false);
            MakeBox(root.transform, "StartBeam", new Vector3(8.3f, 0.6f, 0.6f),
                new Vector3(0f, 4.6f, -2f), _cyanGateMat, false);
        }

        void AddFinishGate(GameObject root)
        {
            foreach (float sx in new[] { -1f, 1f })
                MakeBox(root.transform, "FinishPillar", new Vector3(0.6f, 5.5f, 0.6f),
                    new Vector3(sx * 3.9f, 2.75f, -1f), _goldMat, false);
            MakeBox(root.transform, "FinishBeam", new Vector3(8.4f, 0.8f, 0.8f),
                new Vector3(0f, 5.6f, -1f), _goldMat, false);
            AddCoinLine(root, 0f, 2f, 5, 1.3f);
        }
    }
}
