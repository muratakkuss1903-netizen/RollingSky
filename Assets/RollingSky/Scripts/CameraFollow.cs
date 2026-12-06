using UnityEngine;

namespace RollingSky
{
    /// <summary>Topu geriden/yukarıdan yumuşak takip; hıza göre FOV + travma shake.</summary>
    public class CameraFollow : MonoBehaviour
    {
        public Transform Target;
        public Vector3 Offset = new Vector3(0f, 3.5f, 6.4f);
        public Vector3 LookAhead = new Vector3(0f, 0.6f, -6f);

        Camera _cam;
        PlayerBall _player;
        Vector3 _smoothPos;
        Vector3 _smoothLook;
        float _trauma;

        void Awake()
        {
            _cam = GetComponent<Camera>();
            if (_cam == null) _cam = gameObject.AddComponent<Camera>();
            _cam.fieldOfView = 64f;
            _cam.farClipPlane = 600f;
            EnsureUrpData();
            if (Target != null) _player = Target.GetComponent<PlayerBall>();
        }

        void EnsureUrpData()
        {
            // URP kamerası için ek veri bileşeni (ekran görüntüsü/render sırası için)
#if UNITY_6000_0_OR_NEWER
            var dataType = System.Type.GetType("UnityEngine.Rendering.Universal.UniversalAdditionalCameraData, Unity.RenderPipelines.Universal.Runtime");
#else
            var dataType = System.Type.GetType("UnityEngine.Rendering.Universal.UniversalAdditionalCameraData, Unity.RenderPipelines.Universal.Runtime");
#endif
            if (dataType != null && GetComponent(dataType) == null)
            {
                var comp = gameObject.AddComponent(dataType);
                var renderTypeProp = dataType.GetProperty("renderType");
                if (renderTypeProp != null)
                {
                    var enumType = renderTypeProp.PropertyType;
                    renderTypeProp.SetValue(comp, System.Enum.Parse(enumType, "Base"));
                }
            }
        }

        void Start()
        {
            if (Target == null)
            {
                var found = Object.FindAnyObjectByType<PlayerBall>();
                if (found != null) { Target = found.transform; _player = found; }
            }
            if (Target != null)
            {
                _smoothPos = Target.position + Offset;
                _smoothLook = Target.position + LookAhead;
                transform.position = _smoothPos;
                transform.LookAt(_smoothLook, Vector3.up);
            }
        }

        public void AddShake(float amount)
        {
            _trauma = Mathf.Clamp01(_trauma + amount);
        }

        void LateUpdate()
        {
            if (Target == null) return;
            if (_player == null) _player = Target.GetComponent<PlayerBall>();
            _trauma = Mathf.Max(_trauma - Time.unscaledDeltaTime * 1.4f, 0f);

            Vector3 fwd = _player != null ? _player.Forward : new Vector3(0f, 0f, -1f);
            Vector3 desiredPos = Target.position - fwd * Offset.z + Vector3.up * Offset.y;
            float w = 1f - Mathf.Exp(-7f * Time.unscaledDeltaTime);
            _smoothPos = Vector3.Lerp(_smoothPos, desiredPos, w);

            Vector3 desiredLook = Target.position + fwd * 6f + Vector3.up * 0.6f;
            _smoothLook = Vector3.Lerp(_smoothLook, desiredLook, 1f - Mathf.Exp(-8f * Time.unscaledDeltaTime));

            float vibFactor = RollingSkySettings.VibrationEnabled ? 1f : 0.3f;
            float shakeAmt = _trauma * _trauma * vibFactor;
            Vector3 shakeOffset = new Vector3(
                Random.Range(-1f, 1f) * shakeAmt * 0.5f,
                Random.Range(-1f, 1f) * shakeAmt * 0.4f,
                0f);

            transform.position = _smoothPos + shakeOffset;
            if ((transform.position - _smoothLook).sqrMagnitude > 0.001f)
                transform.LookAt(_smoothLook, Vector3.up);

            float speed = _player != null ? _player.CurrentSpeed : 8f;
            float targetFov = Mathf.Lerp(64f, 80f, Mathf.Clamp01((speed - 8f) / 16f));
            _cam.fieldOfView = Mathf.Lerp(_cam.fieldOfView, targetFov, Mathf.Clamp01(Time.unscaledDeltaTime * 3f));
        }
    }
}
