using UnityEngine;

[RequireComponent(typeof(Rigidbody))]
public class SimpleBall : MonoBehaviour
{
    public enum StartDirection { Right, Left }

    [Header("Movement")]
    [SerializeField] private float speed = 3f;
    [SerializeField] private StartDirection startDirection = StartDirection.Right;

    [Header("Rolling")]
    [Tooltip("Tick this if the ball spins the wrong way.")]
    [SerializeField] private bool reverseSpin = false;

    [Header("Wall Turning")]
    [SerializeField] private float turnCooldown = 0.2f;

    private Rigidbody rb;
    private float direction = 1f; // 1 = right, -1 = left
    private float lastTurnTime = -999f;
    private float ballRadius = 0.5f;

    private void Awake()
    {
        rb = GetComponent<Rigidbody>();

        // Lock height and depth so the ball stays on one line and cannot bounce.
        // Rotation is NOT locked, because the script rolls the ball itself.
        rb.constraints = RigidbodyConstraints.FreezePositionY
                       | RigidbodyConstraints.FreezePositionZ;

        rb.collisionDetectionMode = CollisionDetectionMode.Continuous;
        rb.interpolation = RigidbodyInterpolation.Interpolate;
    }

    private void Start()
    {
        direction = (startDirection == StartDirection.Right) ? 1f : -1f;

        // Work out the real radius from the solid (non-trigger) sphere collider
        float maxScale = Mathf.Max(transform.lossyScale.x,
                         Mathf.Max(transform.lossyScale.y, transform.lossyScale.z));
        ballRadius = 0.5f * maxScale;

        foreach (SphereCollider sphere in GetComponents<SphereCollider>())
        {
            if (!sphere.isTrigger)
            {
                ballRadius = sphere.radius * maxScale;
                break;
            }
        }
    }

    private void FixedUpdate()
    {
        // Constant sideways speed, nothing else moves the ball
        rb.linearVelocity = new Vector3(direction * speed, 0f, 0f);

        // Cancel any spin that collisions add, the script controls the rolling
        rb.angularVelocity = Vector3.zero;

        // Distance travelled this step divided by the radius gives the roll angle
        float distance = direction * speed * Time.fixedDeltaTime;
        float angle = (distance / ballRadius) * Mathf.Rad2Deg;
        if (reverseSpin) angle = -angle;

        // Roll around the Z axis, exactly like a tyre moving along X
        Quaternion roll = Quaternion.AngleAxis(angle, Vector3.back);
        rb.MoveRotation(roll * rb.rotation);
    }

    private void OnCollisionEnter(Collision collision)
    {
        // Player collision: pass through the player instead of pushing it
        if (collision.gameObject.CompareTag("Player"))
        {
            Debug.Log("Ball Hit Player!");

            // Ignore every collider on this ball, not just the first one
            foreach (Collider mine in GetComponents<Collider>())
            {
                Physics.IgnoreCollision(mine, collision.collider, true);
            }
            return;
        }

        CheckForWall(collision);
    }

    private void OnCollisionStay(Collision collision)
    {
        // Also runs while pressed against a wall, so the ball never stays stuck
        if (!collision.gameObject.CompareTag("Player"))
        {
            CheckForWall(collision);
        }
    }

    private void CheckForWall(Collision collision)
    {
        // Avoid turning twice in a row
        if (Time.time < lastTurnTime + turnCooldown) return;

        // Check every contact point, because the first one is often the floor
        foreach (ContactPoint contact in collision.contacts)
        {
            // Only side walls count, not the floor
            bool isSideWall = Mathf.Abs(contact.normal.y) < 0.5f;

            // The wall must be in front of the direction the ball is moving
            bool wallInFront = Vector3.Dot(contact.normal, Vector3.right * direction) < -0.3f;

            if (isSideWall && wallInFront)
            {
                direction = -direction;
                lastTurnTime = Time.time;
                return;
            }
        }
    }
}