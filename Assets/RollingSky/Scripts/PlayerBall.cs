using System;
using UnityEngine;
using UnityEngine.InputSystem;

namespace RollingSky
{
    /// <summary>
    /// Top: ileri koşu (-Z), 3 şeritli yatay hareket, zıplama.
    /// Rigidbody ile kinematik-kontrollü hareket; engel yan çarpması ölümcül, üst iniş toleranslı.
    /// </summary>
    public class PlayerBall : MonoBehaviour
    {
        public event Action<string> Crashed;

        const float Gravity = 29f;
        const float JumpVelocity = 12.5f; // Yükseklik ~2.7 m: blokları/barajı rahat aşar
        const float JumpBufferTime = 0.15f; // İnişten önce basılan zıplama bu süre hatırlanır
        const float CoyoteTime = 0.1f; // Yerden ayrıldıktan hemen sonra da zıplanabilir
        const float DefaultStartSpeed = 8f;
        float _startSpeed = DefaultStartSpeed;
        float _maxSpeed = 24f;
        float _ramp = 0.28f;
        // Şerit konumları ekran-sağ ekseninde (sağ vektörü = Cross(up, forward)).
        // Soldan sağa: -2.2, 0, +2.2 (Unity kamerasında ekran solu +X'e karşılık gelir).
        static readonly float[] LaneOffsets = { -2.2f, 0f, 2.2f };

        // ------------------------------------------------------------------ top kaplamaları (skin)
        public class SkinDef
        {
            public string Name;
            public string Texture;
            public Color Tint;
            public Color[] Rings;
            public Color Trail;
        }

        public static readonly SkinDef[] Skins =
        {
            new SkinDef { Name = "Gökkuşağı", Texture = "ball_texture", Tint = Color.white,
                Rings = new[] { new Color(1f, 0f, 0.55f), new Color(0f, 0.95f, 1f), new Color(1f, 0.85f, 0.25f) },
                Trail = new Color(0.2f, 0.95f, 1f, 0.6f) },
            new SkinDef { Name = "Ateş", Texture = "fire_texture", Tint = Color.white,
                Rings = new[] { new Color(1f, 0.25f, 0f), new Color(1f, 0.55f, 0f), new Color(1f, 0.85f, 0.2f) },
                Trail = new Color(1f, 0.5f, 0.1f, 0.6f) },
            new SkinDef { Name = "Galaksi", Texture = "galaxy_texture", Tint = Color.white,
                Rings = new[] { new Color(0.65f, 0.3f, 1f), new Color(0.2f, 0.9f, 1f), new Color(1f, 0.4f, 0.9f) },
                Trail = new Color(0.65f, 0.4f, 1f, 0.6f) },
            new SkinDef { Name = "Altın", Texture = "gold_texture", Tint = Color.white,
                Rings = new[] { new Color(1f, 0.8f, 0.15f), new Color(1f, 0.95f, 0.6f), new Color(1f, 0.6f, 0.05f) },
                Trail = new Color(1f, 0.82f, 0.25f, 0.65f) },
        };

        public static int SkinCount { get { return Skins.Length; } }
        public static string SkinName(int idx) { return Skins[Mathf.Clamp(idx, 0, Skins.Length - 1)].Name; }

        Material _ballMat;
        Material[] _ringMats;
        const float FallY = -6f;

        public float CurrentSpeed { get; private set; } = DefaultStartSpeed;
        public int LaneIndex { get; private set; } = 1;
        /// <summary>Koşu boyunca kat edilen yol mesafesi (virajlı pistte mesafe hesabı).</summary>
        public float DistanceTravelled { get { return _distanceTravelled; } }
        /// <summary>Topun anlık ilerleme yönü (yatay, birim vektör).</summary>
        public Vector3 Forward { get; private set; } = new Vector3(0f, 0f, -1f);

        Rigidbody _rb;
        SphereCollider _col;
        Transform _tiltPivot;
        Transform _spinMesh;
        ParticleSystem _trail;
        ParticleSystem _crashBurst;

        bool _active;
        bool _dead;
        float _jumpBuffer;
        float _lastGroundedTime = -999f;
        bool _wasGrounded = true;
        float _distanceTravelled;
        float _headingDeg;
        float _velS;
        float _steerTimer;
        float _steerWindow;
        int _steerSign;
        int _steerCount;
        float _maxAbsLat;
        float _prevLaneChangeTime = -999f;
        float _swerveLogCooldown;
        TrackGenerator _track;
        int _swipeAxis; // 0=kararsız, 1=yatay (şerit), 2=dikey (zıplama)
        float _velY;
        readonly RaycastHit[] _groundHits = new RaycastHit[8];

        // Kaydırma (swipe) durumu
        Vector2 _swipeAccum;
        Vector2 _lastPointerPos;
        bool _pointerDown;
        bool _pointerIsTouch;

        public bool IsDead { get { return _dead; } }
        /// <summary>Debug/test: bu koşuda en büyük mutlak yanal sapma (m).</summary>
        public float MaxAbsLateral { get { return _maxAbsLat; } }
        /// <summary>Debug/test: son şerit değişikliğinden bu yana geçen süre (sn).</summary>
        public float TimeSinceLaneChange { get { return Time.time - _prevLaneChangeTime; } }

        void Awake()
        {
            // Not: "Player" etiketi kullanılmıyor; oyuncu PlayerBall bileşeniyle tanınır.
            _rb = GetComponent<Rigidbody>();
            if (_rb == null) _rb = gameObject.AddComponent<Rigidbody>();
            _rb.useGravity = false;
            _rb.interpolation = RigidbodyInterpolation.Interpolate;
            _rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
            _rb.constraints = RigidbodyConstraints.FreezeRotation;
            _rb.mass = 1f;

            _col = GetComponent<SphereCollider>();
            if (_col == null) _col = gameObject.AddComponent<SphereCollider>();
            _col.radius = 0.5f;

            BuildVisuals();
            BuildParticles();
            // Spawn zeminin tam kenarında (z=0) olursa küre, kutu kenarına çarpıp geriye (+Z) itilir ve boşluğa düşer.
            transform.position = new Vector3(0f, 0.55f, -2f);
        }

        void BuildVisuals()
        {
            _tiltPivot = new GameObject("BallTilt").transform;
            _tiltPivot.SetParent(transform, false);

            _spinMesh = new GameObject("BallSpin").transform;
            _spinMesh.SetParent(_tiltPivot, false);

            var ball = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            ball.name = "BallMesh";
            ball.transform.SetParent(_spinMesh, false);
            ball.transform.localScale = Vector3.one; // çap 1 m, yarıçap 0.5 m
            Destroy(ball.GetComponent<Collider>());

            var tex = Resources.Load<Texture2D>("Textures/ball_texture");
            var mat = MakeLitMaterial(Color.white, 0.05f, 0.65f);
            if (tex != null)
            {
                tex.wrapMode = TextureWrapMode.Repeat;
                tex.anisoLevel = 8;
                tex.filterMode = FilterMode.Trilinear;
                mat.mainTexture = tex;
            }
            _ballMat = mat;
            ball.GetComponent<MeshRenderer>().sharedMaterial = mat;

            // Dönüşü belirginleştiren 3 halka (düzleştirilmiş torus yerine ince silindir halkalar)
            Color[] ringColors = { new Color(1f, 0f, 0.55f), new Color(0f, 0.95f, 1f), new Color(1f, 0.85f, 0.25f) };
            _ringMats = new Material[3];
            for (int i = 0; i < 3; i++)
            {
                var ring = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                ring.name = "Ring" + i;
                ring.transform.SetParent(_spinMesh, false);
                ring.transform.localScale = new Vector3(1.08f, 0.07f, 1.08f);
                Destroy(ring.GetComponent<Collider>());
                if (i == 1) ring.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
                if (i == 2) ring.transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
                var ringMat = MakeEmissiveMaterial(ringColors[i], 0.55f);
                _ringMats[i] = ringMat;
                ring.GetComponent<MeshRenderer>().sharedMaterial = ringMat;
            }
        }

        void BuildParticles()
        {
            _trail = MakeParticles("Trail", new Color(0.2f, 0.95f, 1f, 0.6f), 0.45f, 36, 0.4f, 0.5f, true);
            _crashBurst = MakeParticles("CrashBurst", new Color(1f, 0.6f, 0.15f, 1f), 0.9f, 36, 0.7f, 7f, false);
            _trail.Play();
        }

        ParticleSystem MakeParticles(string name, Color color, float size, int amount, float lifetime, float speed, bool looping)
        {
            var go = new GameObject(name);
            go.transform.SetParent(transform, false);
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main;
            main.loop = looping;
            main.playOnAwake = false;
            main.duration = looping ? 1f : lifetime;
            main.startLifetime = lifetime;
            main.startSpeed = speed;
            main.startSize = size;
            main.startColor = color;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.gravityModifier = looping ? 0f : 0.6f;

            var emission = ps.emission;
            emission.enabled = true;
            emission.rateOverTime = amount;
            if (!looping)
            {
                emission.rateOverTime = 0f; // Patlama Emit(amount) ile tetiklenir
            }

            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Sphere;
            shape.radius = 0.12f;

            var renderer = ps.GetComponent<ParticleSystemRenderer>();
            var mat = MakeEmissiveMaterial(color, 1.8f);
            mat.SetColor("_BaseColor", color);
            renderer.material = mat;
            return ps;
        }

        public static Material MakeLitMaterial(Color color, float metallic, float smoothness)
        {
            var shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null) shader = Shader.Find("Standard");
            var mat = new Material(shader);
            mat.color = color;
            if (mat.HasProperty("_Metallic")) mat.SetFloat("_Metallic", metallic);
            if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", smoothness);
            return mat;
        }

        public static Material MakeEmissiveMaterial(Color color, float intensity)
        {
            var mat = MakeLitMaterial(color, 0.1f, 0.4f);
            mat.EnableKeyword("_EMISSION");
            mat.SetColor("_EmissionColor", color * intensity);
            return mat;
        }

        void Update()
        {
            PollInput();
            float speedForSpin = _dead || !_active ? CurrentSpeed : CurrentSpeed;
            if (_spinMesh != null)
                _spinMesh.Rotate(Vector3.right, -(speedForSpin * Time.deltaTime / 0.5f) * Mathf.Rad2Deg, Space.Self);
            if (_tiltPivot != null)
            {
                float targetTilt = Mathf.Clamp(-_velS * 0.035f, -0.45f, 0.45f);
                var e = _tiltPivot.localRotation.eulerAngles;
                float current = Mathf.Repeat(e.z + 180f, 360f) - 180f;
                float next = Mathf.Lerp(current, targetTilt, Mathf.Clamp01(Time.deltaTime * 10f));
                _tiltPivot.localRotation = Quaternion.Euler(0f, 0f, next);
            }
        }

        void PollInput()
        {
            if (_dead || !_active) return;

            var kb = Keyboard.current;
            if (kb != null)
            {
                if (kb.leftArrowKey.wasPressedThisFrame || kb.aKey.wasPressedThisFrame) MoveLeft();
                if (kb.rightArrowKey.wasPressedThisFrame || kb.dKey.wasPressedThisFrame) MoveRight();
                if (kb.spaceKey.wasPressedThisFrame || kb.wKey.wasPressedThisFrame || kb.upArrowKey.wasPressedThisFrame)
                    _jumpBuffer = JumpBufferTime;
            }

            // Dokunmatik sürükleme
            var touch = Touchscreen.current;
            if (touch != null)
            {
                var t = touch.primaryTouch;
                if (t.phase.ReadValue() == UnityEngine.InputSystem.TouchPhase.Began)
                {
                    _pointerDown = true; _pointerIsTouch = true;
                    _swipeAccum = Vector2.zero;
                    _swipeAxis = 0;
                    _lastPointerPos = t.position.ReadValue();
                }
                else if (_pointerDown && _pointerIsTouch && t.phase.ReadValue() == UnityEngine.InputSystem.TouchPhase.Moved)
                {
                    Vector2 pos = t.position.ReadValue();
                    _swipeAccum += pos - _lastPointerPos;
                    _lastPointerPos = pos;
                    CheckSwipe();
                }
                else if (t.phase.ReadValue() == UnityEngine.InputSystem.TouchPhase.Ended ||
                         t.phase.ReadValue() == UnityEngine.InputSystem.TouchPhase.Canceled)
                {
                    _pointerDown = false;
                    _swipeAxis = 0;
                }
            }

            // Fare sürükleme
            var mouse = Mouse.current;
            if (mouse != null)
            {
                if (mouse.leftButton.wasPressedThisFrame)
                {
                    _pointerDown = true; _pointerIsTouch = false;
                    _swipeAccum = Vector2.zero;
                    _swipeAxis = 0;
                    _lastPointerPos = mouse.position.ReadValue();
                }
                else if (_pointerDown && !_pointerIsTouch && mouse.leftButton.isPressed)
                {
                    _swipeAccum += mouse.delta.ReadValue();
                    CheckSwipe();
                }
                if (mouse.leftButton.wasReleasedThisFrame)
                {
                    // Sürüklemeden yapılan tıklama = zıplama (fare ile test kolaylığı)
                    if (_pointerDown && !_pointerIsTouch &&
                        Vector2.Distance(mouse.position.ReadValue(), _lastPointerPos) < 30f &&
                        (UnityEngine.EventSystems.EventSystem.current == null ||
                         !UnityEngine.EventSystems.EventSystem.current.IsPointerOverGameObject()))
                        _jumpBuffer = JumpBufferTime;
                    _pointerDown = false;
                    _swipeAxis = 0;
                }
            }
        }

        void CheckSwipe()
        {
            // Eksen kilidi: tek kaydırma hareketi ya şerit değiştirir ya zıplatır, ikisi birden olmaz.
            // Zıplama için yukarı kaydırınca yatay hareket sayılmaz (kullanıcı isteği).
            if (_swipeAxis == 2) return; // Dikey kilitli (zıplama zaten tetiklendi)

            float ax = Mathf.Abs(_swipeAccum.x);
            if (_swipeAxis == 1)
            {
                if (ax >= 80f)
                {
                    if (_swipeAccum.x < 0f) MoveLeft(); else MoveRight();
                    _swipeAccum.x = 0f;
                }
                return;
            }

            float ay = _swipeAccum.y; // Unity ekran koordinatlarında yukarı = +y
            if (ax >= 80f && ax > Mathf.Abs(ay) * 1.25f)
            {
                _swipeAxis = 1;
                if (_swipeAccum.x < 0f) MoveLeft(); else MoveRight();
                _swipeAccum = Vector2.zero;
            }
            else if (ay >= 70f && ay > ax * 1.25f)
            {
                _swipeAxis = 2;
                _jumpBuffer = JumpBufferTime;
                _swipeAccum = Vector2.zero;
            }
        }

        bool CheckGround()
        {
            Vector3 origin = transform.position + Vector3.up * 2f;
            int count = Physics.RaycastNonAlloc(origin, Vector3.down, _groundHits, 2.6f, ~0, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < count; i++)
            {
                var hit = _groundHits[i];
                if (hit.collider == _col) continue;
                if (hit.collider.isTrigger) continue;
                return true;
            }
            return false;
        }

        void FixedUpdate()
        {
            if (_dead)
            {
                _velY -= Gravity * Time.fixedDeltaTime;
                var v = _rb.linearVelocity;
                v.x = Mathf.MoveTowards(v.x, 0f, 20f * Time.fixedDeltaTime);
                v.z = Mathf.MoveTowards(v.z, 0f, 20f * Time.fixedDeltaTime);
                v.y = _velY;
                _rb.linearVelocity = v;
                return;
            }

            bool grounded = CheckGround();
            if (grounded) _lastGroundedTime = Time.time;

            // Virajlı pist çerçevesi: ilerleme yönü + ekran-sağ vektörü
            if (_track == null) _track = UnityEngine.Object.FindAnyObjectByType<TrackGenerator>();
            float targetHeading = _headingDeg;
            Vector3 pathPoint = transform.position;
            float lateral = 0f;
            if (_track != null)
            {
                // Topun piste olan en yakın noktaya projeksiyonu (virajlarda kaymayı önler)
                _track.ProjectOnPath(transform.position, _distanceTravelled, out pathPoint, out targetHeading, out lateral, out float projDist);
                _distanceTravelled = projDist;
            }
            _headingDeg = Mathf.MoveTowardsAngle(_headingDeg, targetHeading, 240f * Time.fixedDeltaTime);
            float hr = _headingDeg * Mathf.Deg2Rad;
            Forward = new Vector3(Mathf.Sin(hr), 0f, -Mathf.Cos(hr));
            Vector3 right = Vector3.Cross(Vector3.up, Forward).normalized;
            float absLat = Mathf.Abs(lateral);
            if (absLat > _maxAbsLat) _maxAbsLat = absLat;

            // Direksiyon: kuvvet tabanlı (PD) kontrol — top hedef şeride yumuşakça oturur
            float target = LaneOffsets[LaneIndex];
            float err = target - lateral;
            float latVel = Vector3.Dot(_rb.linearVelocity, right);
            float accel = err * 80f - latVel * 10f;
            _velS = Mathf.Clamp(latVel + accel * Time.fixedDeltaTime, -14f, 14f);

            // Hızlı sağ-sol (zigzag) algılama: 1 sn içinde 3 kez yön değiştirilirse top savrulur.
            // Savrulma sırasında direksiyon zayıflar; top kendi hızıyla kenara kayar ve yoldan düşer.
            if (_steerTimer <= 0f) _steerCount = 0;
            _steerTimer = Mathf.Max(0f, _steerTimer - Time.fixedDeltaTime);
            _steerWindow = Mathf.Max(0f, _steerWindow - Time.fixedDeltaTime);
            bool swerving = _active && _steerWindow > 0f;
            if (swerving)
            {
                if (_swerveLogCooldown <= 0f)
                {
                    Debug.LogWarning("[RollingSky] SAVRULMA! zigzag algılandı, maxLat=" + _maxAbsLat);
                    _swerveLogCooldown = 0.5f;
                }
                _velS *= 0.3f; // Direksiyon tutunuşu kaybolur
                _velS += Mathf.Sign(lateral) * 10f; // Dış kenara savrulma (merkeze değil)
            }
            _swerveLogCooldown = Mathf.Max(0f, _swerveLogCooldown - Time.fixedDeltaTime);

            if (!_active)
            {
                CurrentSpeed = Mathf.MoveTowards(CurrentSpeed, 0f, 18f * Time.fixedDeltaTime);
                // Mesafe yukarıdaki projeksiyondan güncellenir
                _velY = (grounded && _velY <= 0f) ? -2f : _velY - Gravity * Time.fixedDeltaTime;
                _rb.linearVelocity = Forward * CurrentSpeed + right * _velS + Vector3.up * _velY;
                _rb.MoveRotation(Quaternion.Euler(0f, -_headingDeg, 0f));
                _wasGrounded = grounded;
                return;
            }

            CurrentSpeed = Mathf.Min(CurrentSpeed + _ramp * Time.fixedDeltaTime, _maxSpeed);
            _distanceTravelled += CurrentSpeed * Time.fixedDeltaTime;

            bool didJump = false;
            bool canJump = grounded || (Time.time - _lastGroundedTime <= CoyoteTime);
            if (canJump && _jumpBuffer > 0f)
            {
                _velY = JumpVelocity;
                _jumpBuffer = 0f;
                didJump = true;
                Debug.Log("[RollingSky] Zıplama! konum=" + transform.position);
                if (RollingSkyAudio.Instance != null) RollingSkyAudio.Instance.PlayJump();
                RollingSkySettings.Vibrate();
            }
            _jumpBuffer = Mathf.Max(0f, _jumpBuffer - Time.fixedDeltaTime);

            if (grounded)
            {
                if (!_wasGrounded && !didJump)
                {
                    if (RollingSkyAudio.Instance != null) RollingSkyAudio.Instance.PlayLand();
                    RollingSkySettings.Vibrate();
                }
                // Yükselirken (velY > 0) yere sabitleme yapma; aksi halde zıplama ikinci adımda iptal olur
                if (!didJump && _velY <= 0f) _velY = -2f;
            }
            else
            {
                _velY -= Gravity * Time.fixedDeltaTime;
            }

            _rb.linearVelocity = Forward * CurrentSpeed + right * _velS + Vector3.up * _velY;
            _rb.MoveRotation(Quaternion.Euler(0f, -_headingDeg, 0f));
            _wasGrounded = grounded;

            if (transform.position.y < FallY)
                Crash("Uçurumdan düştün!");
        }

        void OnCollisionEnter(Collision collision)
        {
            if (_dead) return;
            if (collision.collider.GetComponent<ObstacleBlock>() == null) return;
            Vector3 normal = collision.contacts.Length > 0 ? collision.contacts[0].normal : Vector3.forward;
            if (normal.y > 0.65f) return; // üste iniş toleranslı
            Crash("Engele çarptın!");
        }

        public void MoveLeft()
        {
            if (_dead || !_active) return;
            int next = Mathf.Max(LaneIndex - 1, 0);
            if (next == LaneIndex) return;
            LaneIndex = next;
            RegisterSteer(-1);
        }

        public void MoveRight()
        {
            if (_dead || !_active) return;
            int next = Mathf.Min(LaneIndex + 1, 2);
            if (next == LaneIndex) return;
            LaneIndex = next;
            RegisterSteer(1);
        }

        void RegisterSteer(int dir)
        {
            _prevLaneChangeTime = Time.time;
            if (_steerTimer > 0f && _steerSign != 0 && dir != _steerSign)
            {
                _steerCount++;
                if (_steerCount >= 3) _steerWindow = 1.2f; // Zigzag: savrulma başlar
            }
            _steerSign = dir;
            _steerTimer = 0.6f;
        }

        /// <summary>Dışarıdan (HUD düğmesi) zıplama isteği; kuyruğa alınır ve yerdeyse uygulanır.</summary>
        public void DoJump()
        {
            if (_dead || !_active) return;
            _jumpBuffer = JumpBufferTime;
        }

        /// <summary>Top kaplamasını (skin) uygular: doku, halka renkleri ve iz rengi.</summary>
        public void SetSkin(int idx)
        {
            idx = Mathf.Clamp(idx, 0, Skins.Length - 1);
            var def = Skins[idx];

            if (_ballMat != null)
            {
                var tex = Resources.Load<Texture2D>("Textures/" + def.Texture);
                if (tex != null)
                {
                    tex.wrapMode = TextureWrapMode.Repeat;
                    tex.anisoLevel = 8;
                    tex.filterMode = FilterMode.Trilinear;
                    _ballMat.mainTexture = tex;
                }
                _ballMat.color = def.Tint;
            }

            if (_ringMats != null)
            {
                for (int i = 0; i < _ringMats.Length && i < def.Rings.Length; i++)
                {
                    if (_ringMats[i] == null) continue;
                    _ringMats[i].color = def.Rings[i];
                    _ringMats[i].SetColor("_EmissionColor", def.Rings[i] * 0.55f);
                }
            }

            if (_trail != null)
            {
                var tmain = _trail.main;
                tmain.startColor = def.Trail;
                var rend = _trail.GetComponent<ParticleSystemRenderer>();
                if (rend != null && rend.material != null)
                {
                    rend.material.color = def.Trail;
                    if (rend.material.HasProperty("_EmissionColor"))
                        rend.material.SetColor("_EmissionColor", def.Trail * 1.6f);
                }
            }
        }

        /// <summary>Zorluk: 0=Kolay, 1=Normal, 2=Zor (hız profili).</summary>
        public void SetDifficulty(int d)
        {
            if (d == 0) { _startSpeed = 7f; _maxSpeed = 18f; _ramp = 0.18f; }
            else if (d == 2) { _startSpeed = 9.5f; _maxSpeed = 30f; _ramp = 0.45f; }
            else { _startSpeed = DefaultStartSpeed; _maxSpeed = 24f; _ramp = 0.28f; }
        }

        public void BeginRun()
        {
            _dead = false;
            _active = true;
            CurrentSpeed = _startSpeed;
            if (_trail != null) _trail.Play();
        }

        public void StopControl()
        {
            _active = false;
        }

        public void ResumeEndless()
        {
            _dead = false;
            _active = true;
            CurrentSpeed = Mathf.Max(CurrentSpeed, _startSpeed);
            if (_trail != null) _trail.Play();
        }

        public void ResetToStart()
        {
            _dead = false;
            _active = false;
            _jumpBuffer = 0f;
            _velY = 0f;
            _distanceTravelled = 0f;
            _headingDeg = 0f;
            _velS = 0f;
            _steerTimer = 0f;
            _steerWindow = 0f;
            _steerSign = 0;
            _steerCount = 0;
            _maxAbsLat = 0f;
            _prevLaneChangeTime = -999f;
            _swerveLogCooldown = 0f;
            _swipeAxis = 0;
            Forward = new Vector3(0f, 0f, -1f);
            CurrentSpeed = _startSpeed;
            LaneIndex = 1;
            transform.position = new Vector3(0f, 0.55f, -2f);
            transform.rotation = Quaternion.identity;
            if (_rb != null)
            {
                _rb.position = transform.position;
                _rb.linearVelocity = Vector3.zero;
                _rb.WakeUp();
            }
            if (_spinMesh != null) _spinMesh.localRotation = Quaternion.identity;
            if (_tiltPivot != null) _tiltPivot.localRotation = Quaternion.identity;
            if (_trail != null) _trail.Play();
        }

        public void Crash(string reason)
        {
            if (_dead) return;
            Debug.LogWarning("[RollingSky] Crash: " + reason + " at pos=" + transform.position + " speed=" + CurrentSpeed);
            _dead = true;
            _active = false;
            if (_trail != null) _trail.Stop();
            if (_crashBurst != null) { _crashBurst.Play(); _crashBurst.Emit(36); }
            Crashed?.Invoke(reason);
        }
    }
}
