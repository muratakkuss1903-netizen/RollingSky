using UnityEngine;

namespace RollingSky
{
    /// <summary>Elmas: dokunma (trigger) ile toplanır. Görsel TrackGenerator tarafından kurulur.</summary>
    public class Coin : MonoBehaviour
    {
        public Transform Spinner; // dönen/sallanan görsel parça

        bool _collected;
        float _phase;
        Vector3 _spinBasePos;
        ParticleSystem _sparkles;

        void Awake()
        {
            _phase = Random.Range(0f, Mathf.PI * 2f);
            if (Spinner != null) _spinBasePos = Spinner.localPosition;
            BuildSparkles();
        }

        void BuildSparkles()
        {
            var go = new GameObject("Sparkles");
            go.transform.SetParent(transform, false);
            _sparkles = go.AddComponent<ParticleSystem>();
            _sparkles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = _sparkles.main;
            main.loop = false;
            main.playOnAwake = false;
            main.duration = 0.38f;
            main.startLifetime = 0.38f;
            main.startSpeed = new ParticleSystem.MinMaxCurve(1.2f, 3f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.05f, 0.09f);
            main.startColor = new Color(0.3f, 1f, 1f, 1f);
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.gravityModifier = 0.2f;
            var emission = _sparkles.emission;
            emission.enabled = true;
            emission.rateOverTime = 0f; // Patlama Emit(14) ile tetiklenir
            var shape = _sparkles.shape;
            shape.shapeType = ParticleSystemShapeType.Sphere;
            shape.radius = 0.15f;
            var renderer = _sparkles.GetComponent<ParticleSystemRenderer>();
            renderer.material = PlayerBall.MakeEmissiveMaterial(new Color(0.3f, 1f, 1f), 2f);
        }

        void Update()
        {
            if (_collected || Spinner == null) return;
            Spinner.Rotate(Vector3.up, 180f * Time.deltaTime, Space.Self);
            var p = Spinner.localPosition;
            p.y = _spinBasePos.y + Mathf.Sin(Time.time * 3f + _phase) * 0.1f;
            Spinner.localPosition = p;
        }

        void OnTriggerEnter(Collider other)
        {
            if (_collected) return;
            if (other.GetComponent<PlayerBall>() == null) return;
            _collected = true;
            GameManager.AddCoin();
            if (RollingSkyAudio.Instance != null) RollingSkyAudio.Instance.PlayCoin();
            RollingSkySettings.Vibrate();
            if (Spinner != null) Spinner.gameObject.SetActive(false);
            if (_sparkles != null) { _sparkles.Play(); _sparkles.Emit(14); }
            Destroy(gameObject, 0.4f);
        }
    }
}
