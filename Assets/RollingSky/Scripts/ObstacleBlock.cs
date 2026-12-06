using UnityEngine;

namespace RollingSky
{
    /// <summary>Engel bloğu. Görsel/çarpışma TrackGenerator tarafından kurulur; bu sınıf hareketi yönetir.</summary>
    public class ObstacleBlock : MonoBehaviour
    {
        public string Kind = "block";
        public Vector3 BoxSize = new Vector3(2f, 1f, 1f);
        public float MoveAmplitude;
        public float MoveSpeed = 1.4f;

        float _baseX;
        float _time;

        void Start()
        {
            _baseX = transform.localPosition.x;
        }

        public void Configure(string kind, Vector3 size, float amplitude, float speed)
        {
            Kind = kind;
            BoxSize = size;
            MoveAmplitude = amplitude;
            MoveSpeed = speed;
            _baseX = transform.localPosition.x;
        }

        void Update()
        {
            if (MoveAmplitude <= 0.001f) return;
            _time += Time.deltaTime;
            var p = transform.localPosition;
            p.x = _baseX + Mathf.Sin(_time * MoveSpeed) * MoveAmplitude;
            transform.localPosition = p;
        }
    }
}
