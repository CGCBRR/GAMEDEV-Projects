using UnityEngine;

namespace BrewRush
{
    [DisallowMultipleComponent]
    public sealed class ParkMotion : MonoBehaviour
    {
        [SerializeField] private Vector3[] waypoints;
        [SerializeField, Min(1f)] private float loopSeconds = 24f;
        [SerializeField, Range(0f, 1f)] private float startOffset;
        [SerializeField, Min(0f)] private float bobHeight;
        [SerializeField, Min(0f)] private float swayDegrees;
        [SerializeField, Min(0f)] private float frequency = .3f;
        [SerializeField] private Vector3 drift;

        private Vector3 restPosition;
        private Quaternion restRotation;
        private float elapsed;

        private void OnEnable()
        {
            restPosition = transform.localPosition;
            restRotation = transform.localRotation;
            elapsed = 0f;
        }

        private void LateUpdate()
        {
            elapsed += Time.deltaTime;
            float wave = Mathf.Sin((elapsed * frequency + startOffset) * 2f * Mathf.PI);
            Vector3 lift = Vector3.up * (wave * bobHeight);
            if (waypoints == null || waypoints.Length < 3)
            {
                transform.localPosition = restPosition + lift + drift * wave;
                transform.localRotation = restRotation * Quaternion.Euler(0f, 0f, wave * swayDegrees);
                return;
            }

            float progress = Mathf.Repeat(startOffset + elapsed / loopSeconds, 1f) * waypoints.Length;
            Vector3 position = Sample(progress);
            Vector3 heading = Sample(progress + .02f) - position;
            transform.localPosition = position + lift;
            if (heading.sqrMagnitude > .000001f)
                transform.localRotation = Quaternion.LookRotation(heading) * Quaternion.Euler(0f, 0f, wave * swayDegrees);
        }

        private Vector3 Sample(float progress)
        {
            int count = waypoints.Length;
            int segment = Mathf.FloorToInt(progress);
            float t = progress - segment;
            Vector3 before = waypoints[(segment + count - 1) % count];
            Vector3 start = waypoints[segment % count];
            Vector3 end = waypoints[(segment + 1) % count];
            Vector3 after = waypoints[(segment + 2) % count];
            return .5f * ((2f * start) + (end - before) * t +
                (2f * before - 5f * start + 4f * end - after) * t * t +
                (-before + 3f * start - 3f * end + after) * t * t * t);
        }
    }
}
