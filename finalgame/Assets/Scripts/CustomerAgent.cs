using System;
using UnityEngine;

namespace BrewRush
{
    public enum CustomerState
    {
        Arriving,
        Waiting,
        Satisfied,
        Leaving
    }

    public sealed class CustomerAgent : MonoBehaviour
    {
        [SerializeField, Min(.1f)] private float walkSpeed = 2.15f;
        [SerializeField, Min(0f)] private float satisfiedDelay = .9f;
        [SerializeField] private CustomerOrderBubble bubble;
        [SerializeField] private Transform body;
        [SerializeField] private Transform head;
        [SerializeField] private Transform leftLeg;
        [SerializeField] private Transform rightLeg;
        [SerializeField] private Transform leftArm;
        [SerializeField] private Transform rightArm;
        [SerializeField] private Renderer[] jacketRenderers = Array.Empty<Renderer>();
        [SerializeField] private Material[] jacketColors = Array.Empty<Material>();
        [SerializeField] private GameObject capCrown;
        [SerializeField] private GameObject capBrim;
        [SerializeField] private GameObject scarf;
        [SerializeField] private GameObject satchelStrap;
        [SerializeField] private ParkFigure[] replacementFigures = Array.Empty<ParkFigure>();

        private CustomerServicePoint stop;
        private Camera playerCamera;
        private Vector3 exitApproach;
        private Vector3 exit;
        private Vector3[] route;
        private int waypoint;
        private float patience;
        private float satisfiedRemaining;
        private float gait;
        private ParkFigure figure;

        public CustomerState State { get; private set; }
        public CustomerOrder Order { get; private set; }
        public float PatienceRemaining { get; private set; }
        public float PatienceFraction => patience > 0f ? Mathf.Clamp01(PatienceRemaining / patience) : 0f;
        internal CustomerServicePoint ServicePoint => stop;

        internal void Initialize(CustomerServicePoint destination, CustomerOrder order, Camera view,
            Vector3 entrance, Vector3 exitApproach, Vector3 exit, float patienceDuration)
        {
            stop = destination;
            Order = order;
            playerCamera = view;
            this.exitApproach = exitApproach;
            this.exit = exit;
            patience = Mathf.Max(.1f, patienceDuration);
            PatienceRemaining = patience;
            State = CustomerState.Arriving;
            route = new[] { entrance, stop.ApproachWaypoint.position, stop.WaitingPosition.position };
            waypoint = 0;
            bubble.Hide();
            ChooseJacket();
        }

        internal bool CanReceive(ItemDefinition item) => State == CustomerState.Waiting &&
            PatienceRemaining > 0f && Order != null && Order.CanFulfill(item);

        internal bool TryReceive(ItemDefinition item)
        {
            if (!CanReceive(item) || !Order.TryFulfill(item))
                return false;

            bubble.RefreshCheckmarks(Order);
            if (Order.IsComplete)
            {
                State = CustomerState.Satisfied;
                satisfiedRemaining = satisfiedDelay;
                BrewFeedback.Emit(FeedbackParticles.Served, transform.position + Vector3.up * 1.90f, transform);
            }
            return true;
        }

        private void Update()
        {
            if (Time.timeScale == 0f)
                return;
            if (stop == null)
            {
                Destroy(gameObject);
                return;
            }
            float deltaTime = Time.deltaTime;
            switch (State)
            {
                case CustomerState.Arriving:
                    if (FollowRoute(deltaTime))
                    {
                        State = CustomerState.Waiting;
                        FacePlayer(deltaTime);
                        bubble.Show(Order, playerCamera);
                        BrewFeedback.Play(FeedbackSound.Arrival, .57f);
                    }
                    break;
                case CustomerState.Waiting:
                    FacePlayer(deltaTime);
                    Animate(false, deltaTime);
                    PatienceRemaining = Mathf.Max(0f, PatienceRemaining - deltaTime);
                    bubble.SetPatience(PatienceFraction);
                    if (PatienceRemaining <= 0f)
                    {
                        BeginLeaving();
                        stop.RecordTimeout(this);
                    }
                    break;
                case CustomerState.Satisfied:
                    FacePlayer(deltaTime);
                    Animate(false, deltaTime);
                    ReactToOrder();
                    satisfiedRemaining -= deltaTime;
                    if (satisfiedRemaining <= 0f)
                        BeginLeaving();
                    break;
                case CustomerState.Leaving:
                    if (FollowRoute(deltaTime))
                    {
                        ReleaseStop();
                        Destroy(gameObject);
                    }
                    break;
            }
        }

        private void BeginLeaving()
        {
            if (head != null)
                head.localRotation = Quaternion.identity;
            bubble.Hide();
            State = CustomerState.Leaving;
            route = new[] { stop.ApproachWaypoint.position, exitApproach, exit };
            waypoint = 0;
        }

        private void ReactToOrder()
        {
            float elapsed = 1f - Mathf.Clamp01(satisfiedRemaining / Mathf.Max(.05f, satisfiedDelay));
            float gesture = Mathf.Sin(elapsed * Mathf.PI);
            if (head != null)
                head.localRotation = Quaternion.Euler(Mathf.Sin(elapsed * Mathf.PI * 3f) * gesture * 12f, 0f, -gesture * 7f);
            rightArm.localRotation = Quaternion.Euler(-26f * gesture, 0f, 12f * gesture);
            body.localPosition += Vector3.up * (.043f * gesture);
        }

        private bool FollowRoute(float deltaTime)
        {
            Vector3 target = route[waypoint];
            TurnTowards(target - transform.position, deltaTime);
            transform.position = Vector3.MoveTowards(transform.position, target, walkSpeed * deltaTime);
            Animate(true, deltaTime);
            if ((transform.position - target).sqrMagnitude <= .0001f)
                waypoint++;
            return waypoint >= route.Length;
        }

        private void FacePlayer(float deltaTime)
        {
            if (playerCamera != null)
                TurnTowards(playerCamera.transform.position - transform.position, deltaTime);
        }

        private void TurnTowards(Vector3 direction, float deltaTime)
        {
            direction.y = 0f;
            if (direction.sqrMagnitude > .0001f)
                transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(direction), 540f * deltaTime);
        }

        private void Animate(bool walking, float deltaTime)
        {
            if (figure != null)
                figure.SetMoving(walking);
            gait += deltaTime * (walking ? 11f : 2.6f);
            float step = walking ? Mathf.Sin(gait) : 0f;
            leftLeg.localRotation = Quaternion.Euler(step * 25f, 0f, 0f);
            rightLeg.localRotation = Quaternion.Euler(-step * 25f, 0f, 0f);
            leftArm.localRotation = Quaternion.Euler(-step * 17f, 0f, 0f);
            rightArm.localRotation = Quaternion.Euler(step * 17f, 0f, 0f);
            body.localPosition = Vector3.up * (walking ? Mathf.Abs(step) * .028f : Mathf.Sin(gait) * .009f);
        }

        private void ChooseJacket()
        {
            if (replacementFigures.Length > 0)
            {
                figure = replacementFigures[UnityEngine.Random.Range(0, replacementFigures.Length)];
                foreach (var variant in replacementFigures)
                    if (variant != null)
                        variant.gameObject.SetActive(variant == figure);
                if (figure != null)
                    return;
            }
            if (jacketColors.Length == 0)
                return;
            int outfit = UnityEngine.Random.Range(0, jacketColors.Length);
            Material color = jacketColors[outfit];
            foreach (var renderer in jacketRenderers)
                renderer.sharedMaterial = color;
            bool wearsCap = outfit % 2 == 0;
            if (capCrown != null) capCrown.SetActive(wearsCap);
            if (capBrim != null) capBrim.SetActive(wearsCap);
            if (scarf != null) scarf.SetActive(outfit % 4 != 2);
            if (satchelStrap != null) satchelStrap.SetActive(outfit % 4 != 0);
        }

        private void OnDisable()
        {
            if (bubble != null)
                bubble.Hide();
            ReleaseStop();
        }

        private void ReleaseStop()
        {
            if (stop != null)
                stop.Release(this);
            stop = null;
        }
    }
}
