using UnityEngine;

namespace BrewRush
{
    [DisallowMultipleComponent]
    public sealed class ParkFigure : MonoBehaviour
    {
        [SerializeField] private MeshFilter display;
        [SerializeField] private Mesh idle;
        [SerializeField] private Mesh[] moving;
        [SerializeField, Min(.1f)] private float cycleSeconds = .95f;
        [SerializeField] private bool movingOnStart;

        private bool isMoving;
        private float cycle;

        private void OnEnable()
        {
            isMoving = movingOnStart;
            cycle = 0f;
        }

        internal void SetMoving(bool value)
        {
            if (isMoving == value)
                return;
            isMoving = value;
            cycle = 0f;
        }

        private void LateUpdate()
        {
            if (display == null)
                return;

            Mesh pose = idle;
            if (isMoving && moving != null && moving.Length > 0)
            {
                cycle = Mathf.Repeat(cycle + Time.deltaTime, cycleSeconds);
                pose = moving[Mathf.Min(moving.Length - 1, (int)(cycle / cycleSeconds * moving.Length))];
            }
            if (pose != null && display.sharedMesh != pose)
                display.sharedMesh = pose;
        }
    }
}
