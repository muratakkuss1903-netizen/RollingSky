using UnityEngine;

namespace RollingSky
{
    /// <summary>
    /// Engel bloğu. Hareket, engelin kendi yanal ekseninde (dünya uzayı) salınım yapar;
    /// böylece virajlı segmentlerde de doğru yönde hareket eder.
    /// </summary>
    public class ObstacleBlock : MonoBehaviour
    {
        public string Kind = "block";
        public Vector3 BoxSize = new Vector3(2f, 1f, 1f);
        public float MoveAmplitude;
        public float MoveSpeed = 1.4f;

        Vector3 _basePos;
        Vector3 _moveDir = Vector3.right;
        float _time;

        void Start()
        {
            CaptureBase();
        }

        public void Configure(string kind, Vector3 size, float amplitude, float speed)
        {
            Kind = kind;
            BoxSize = size;
            MoveAmplitude = amplitude;
            MoveSpeed = speed;
            CaptureBase();
        }

        void CaptureBase()
        {
            _basePos = transform.position;
            _moveDir = transform.right;
        }

        void Update()
        {
            if (MoveAmplitude <= 0.001f) return;
            _time += Time.deltaTime;
            transform.position = _basePos + _moveDir * (Mathf.Sin(_time * MoveSpeed) * MoveAmplitude);
        }
    }
}
