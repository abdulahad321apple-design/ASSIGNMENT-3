using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

[RequireComponent(typeof(NavMeshAgent))]
public class MazeNavigator : MonoBehaviour
{
    private enum Phase { ToDestination, CollectRedCoins, ReturnToStart, Finished }

    [Header("Destinations")]
    [Tooltip("Points visited in order. The LAST one is the final destination that teleports to the start point.")]
    [SerializeField] private Transform[] destinations;
    [Tooltip("If ticked, the ball keeps repeating the destinations and the red coin sequence never starts.")]
    [SerializeField] private bool loop = false;

    [Header("After the destination is reached")]
    [Tooltip("Where the ball began. The final destination teleports here.")]
    [SerializeField] private Transform startPoint;
    [Tooltip("Hidden at the start and shown once the destination is reached. A parent object works too: every child coin is visited.")]
    [SerializeField] private GameObject[] redCoins;

    [Header("Wall Clearance")]
    [SerializeField] private float agentRadius = 0.5f;
    [SerializeField] private float sideCheckDistance = 1.5f;
    [SerializeField] private float pushSpeed = 1f;
    [SerializeField] private LayerMask obstacleMask = ~0;

    private NavMeshAgent agent;
    private Phase phase = Phase.ToDestination;
    private readonly List<Transform> targets = new List<Transform>();
    private int currentIndex = 0;
    private Transform currentTarget;
    private Transform finalDestination;

    private void Start()
    {
        agent = GetComponent<NavMeshAgent>();

        // A larger radius keeps the agent further from walls
        agent.radius = agentRadius;
        agent.obstacleAvoidanceType = ObstacleAvoidanceType.HighQualityObstacleAvoidance;

        // Stop if there is nothing to walk to or the agent is not on the NavMesh
        if (destinations == null || destinations.Length == 0 || !agent.isOnNavMesh)
        {
            Debug.LogWarning("Assign destinations and place the agent on the NavMesh.", this);
            enabled = false;
            return;
        }

        // The last destination is the one that will teleport to the start point
        finalDestination = destinations[destinations.Length - 1];

        // The teleport and red coin sequence needs a start point
        if (!loop && startPoint == null)
        {
            Debug.LogWarning("Assign the Start Point.", this);
            enabled = false;
            return;
        }

        // Red coins stay hidden until the destination has been reached
        foreach (GameObject coin in redCoins)
        {
            if (coin != null) coin.SetActive(false);
        }

        // Phase 1 targets are the destinations in order
        foreach (Transform point in destinations)
        {
            targets.Add(point);
        }

        currentIndex = 0;
        MoveTo(targets[currentIndex]);
    }

    private void Update()
    {
        if (phase == Phase.Finished) return;

        KeepAwayFromWalls();

        // Wait until the path has been calculated
        if (agent.pathPending) return;

        // A collected coin is destroyed or hidden, which counts as reached
        bool targetGone = currentTarget == null || !currentTarget.gameObject.activeInHierarchy;
        bool reached = !targetGone && agent.remainingDistance <= agent.stoppingDistance + 0.1f;

        if (targetGone || reached)
        {
            NextTarget();
        }
    }

    private void NextTarget()
    {
        currentIndex++;

        // Still more targets in the current phase
        if (currentIndex < targets.Count)
        {
            MoveTo(targets[currentIndex]);
            return;
        }

        // The current phase is complete
        switch (phase)
        {
            case Phase.ToDestination:
                if (loop)
                {
                    // Start again from the first destination
                    currentIndex = 0;
                    MoveTo(targets[currentIndex]);
                }
                else
                {
                    OnReachedDestination();
                }
                break;

            case Phase.CollectRedCoins:
                BeginReturn();
                break;

            case Phase.ReturnToStart:
                FinishGame();
                break;
        }
    }

    private void OnReachedDestination()
    {
        // Teleport the final destination back to the start point
        finalDestination.position = startPoint.position;

        // Reveal the red coins and collect their transforms
        targets.Clear();
        foreach (GameObject coin in redCoins)
        {
            if (coin == null) continue;
            coin.SetActive(true);

            if (coin.transform.childCount > 0)
            {
                // A parent object: visit every child coin inside it
                foreach (Transform child in coin.transform)
                {
                    targets.Add(child);
                }
            }
            else
            {
                targets.Add(coin.transform);
            }
        }

        phase = Phase.CollectRedCoins;
        currentIndex = 0;

        if (targets.Count == 0)
        {
            BeginReturn();
            return;
        }

        MoveTo(targets[currentIndex]);
    }

    private void BeginReturn()
    {
        // All red coins are collected, so head back to the destination at the start
        targets.Clear();
        targets.Add(finalDestination);

        phase = Phase.ReturnToStart;
        currentIndex = 0;
        MoveTo(targets[currentIndex]);
    }

    private void FinishGame()
    {
        phase = Phase.Finished;
        agent.ResetPath();
        Debug.Log("Game over: the ball collected every red coin and returned to the start.");
    }

    // Casts a ray to the left and right, then nudges the agent
    // away from whichever wall is closer so it stays in the middle
    private void KeepAwayFromWalls()
    {
        Vector3 origin = transform.position + Vector3.up * 0.5f;
        float leftDist = sideCheckDistance;
        float rightDist = sideCheckDistance;

        if (Physics.Raycast(origin, -transform.right, out RaycastHit leftHit,
            sideCheckDistance, obstacleMask, QueryTriggerInteraction.Ignore))
        {
            leftDist = leftHit.distance;
        }

        if (Physics.Raycast(origin, transform.right, out RaycastHit rightHit,
            sideCheckDistance, obstacleMask, QueryTriggerInteraction.Ignore))
        {
            rightDist = rightHit.distance;
        }

        // Positive balance pushes right, negative pushes left
        float balance = (rightDist - leftDist) / sideCheckDistance;
        agent.Move(transform.right * balance * pushSpeed * Time.deltaTime);
    }

    // Sends the agent to the given target
    private void MoveTo(Transform target)
    {
        currentTarget = target;

        // An empty slot or an already destroyed coin is skipped
        if (target == null)
        {
            NextTarget();
            return;
        }

        // Snap the target onto the NavMesh, because coins float above the floor
        if (NavMesh.SamplePosition(target.position, out NavMeshHit hit, 3f, NavMesh.AllAreas))
        {
            agent.SetDestination(hit.position);
        }
        else
        {
            Debug.LogWarning(target.name + " is too far from the NavMesh.", this);
            agent.SetDestination(target.position);
        }
    }
}