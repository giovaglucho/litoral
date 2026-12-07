using UnityEngine;

namespace Litoral.Client.Pruebas
{
    /// <summary>
    /// Prueba H1.1 (descartable): mueve la cámara por un recorrido cerrado a
    /// velocidad constante, para que cada medición de FPS vea lo mismo.
    /// </summary>
    public sealed class BenchmarkFlythrough : MonoBehaviour
    {
        [SerializeField] private Vector3[] waypoints;
        [SerializeField] private float lapSeconds = 70f;
        [SerializeField] private float lookAheadMeters = 12f;

        private float[] cumulative;
        private float totalLength;
        private float elapsed;

        public int CompletedLaps { get; private set; }
        public float LapProgress => elapsed / lapSeconds;

        public void Configure(Vector3[] points, float secondsPerLap)
        {
            waypoints = points;
            lapSeconds = secondsPerLap;
        }

        private void Awake()
        {
            int count = waypoints.Length;
            cumulative = new float[count + 1];
            for (int i = 0; i < count; i++)
            {
                cumulative[i + 1] = cumulative[i] + Vector3.Distance(waypoints[i], waypoints[(i + 1) % count]);
            }
            totalLength = cumulative[count];
        }

        private void Start()
        {
            Place(snapRotation: true);
        }

        private void Update()
        {
            elapsed += Time.deltaTime;
            if (elapsed >= lapSeconds)
            {
                elapsed -= lapSeconds;
                CompletedLaps++;
            }
            Place(snapRotation: false);
        }

        private void Place(bool snapRotation)
        {
            float distance = LapProgress * totalLength;
            Vector3 position = Sample(distance);
            Vector3 direction = Sample(distance + lookAheadMeters) - position;
            transform.position = position;
            if (direction.sqrMagnitude < 1e-4f) return;

            Quaternion target = Quaternion.LookRotation(direction);
            transform.rotation = snapRotation
                ? target
                : Quaternion.Slerp(transform.rotation, target, 1f - Mathf.Exp(-4f * Time.deltaTime));
        }

        private Vector3 Sample(float distance)
        {
            int count = waypoints.Length;
            distance = Mathf.Repeat(distance, totalLength);
            int i = 0;
            while (i < count - 1 && cumulative[i + 1] < distance) i++;
            float length = cumulative[i + 1] - cumulative[i];
            float t = length > 0f ? (distance - cumulative[i]) / length : 0f;

            Vector3 p0 = waypoints[(i - 1 + count) % count];
            Vector3 p1 = waypoints[i];
            Vector3 p2 = waypoints[(i + 1) % count];
            Vector3 p3 = waypoints[(i + 2) % count];
            float t2 = t * t;
            float t3 = t2 * t;
            return 0.5f * (2f * p1 + (p2 - p0) * t + (2f * p0 - 5f * p1 + 4f * p2 - p3) * t2 + (3f * p1 - p0 - 3f * p2 + p3) * t3);
        }
    }
}
