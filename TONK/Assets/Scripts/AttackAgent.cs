using UnityEngine;

public class AttackAgent : AgentMovement
{
    // Where the tank pushes toward when it has nothing to fight; if unset it uses the far side of the map from its spawn
    public Transform advancePoint;

    // Below this health the tank calls teammates in instead of retreating
    public int backupHealth = 40;

    private Vector2 lastKnownPosition;
    private bool searching = false;

    private Vector2 previousPosition;
    private float stuckTimer = 0f;
    private float checkTimer = 0f;
    private bool isStuck = false;

    private Vector2 attackPosition;
    private Vector2 attackTargetPosition;
    private bool hasAttackPosition = false;

    private Vector2 spawnPosition;
    private bool headingBack = false;

    private float checkInterval = 0.5f;
    private float stuckThreshold = 0.15f;
    private float attackDistance = 3f; // how far past and beside the enemy each attack run goes

    // MULTIAGENT SYSTEM
    private MultiAgent multiAgent;
    private int reportedEnemyId = -1;
    private bool calledBackup = false;

    protected override void Awake()
    {
        base.Awake();
        spawnPosition = transform.position;
    }

    protected override void AgentBehaviour()
    {
        if (multiAgent == null)
        {
            multiAgent = GetComponent<MultiAgent>();
        }

        Transform target = vision.visibleTarget;

        if (target != null && IsTeammate(target))
        {
            target = null;
        }

        CheckIfStuck();

        if (target != null)
        {
            lastKnownPosition = target.position;
            searching = true; // chase to the last known spot if we lose sight
            hasWaypoint = false; // fighting replaces any detour

            // MULTIAGENT: Share spotted enemy (and call backup when low)
            ReportEnemy(target);

            AimAt(target.position);
            ShootAt(target.position);

            // Start a new run when the last one is finished, blocked or out of date
            if (!hasAttackPosition || isStuck ||
                Vector2.Distance(rb.position, attackPosition) < 0.5f ||
                Vector2.Distance(attackTargetPosition, target.position) > 4f)
            {
                ChooseAttackPosition(target.position);
                attackTargetPosition = target.position;
                isStuck = false;
            }

            MoveToward(attackPosition);
            return;
        }

        // Reset reporting when target is lost
        reportedEnemyId = -1;
        calledBackup = false;

        // Finish the attack run even if the enemy left our view, then turn back to it
        if (hasAttackPosition)
        {
            if (isStuck || Vector2.Distance(rb.position, attackPosition) < 0.5f)
            {
                hasAttackPosition = false;
            }
            else
            {
                MoveToward(attackPosition);
                return;
            }
        }

        // Stuck on a wall: detour to a random open spot, then resume advancing
        if (isStuck)
        {
            FindWaypoint();
            isStuck = false;
            searching = false; // the last known spot may be unreachable
        }

        if (hasWaypoint)
        {
            MoveToward(waypoint);

            if (Vector2.Distance(transform.position, waypoint) < 0.5f)
            {
                hasWaypoint = false;
            }

            return;
        }

        // MULTIAGENT: Go where the team assigned us
        if (multiAgent != null && multiAgent.state != null &&
            multiAgent.state.isAssigned)
        {
            MoveToward(multiAgent.state.target);

            if (Vector2.Distance(transform.position,
                multiAgent.state.target) < 1f)
            {
                multiAgent.state.isAssigned = false;
            }

            return;
        }

        if (searching)
        {
            MoveToward(lastKnownPosition);

            if (Vector2.Distance(transform.position,
                lastKnownPosition) < 0.5f)
            {
                searching = false;
            }

            return;
        }

        // Default: push to the enemy side, then sweep back and forth
        // shortcut: assumes the map is centred on (0, 0), set advancePoint if it is not
        Vector2 farSide = advancePoint != null
            ? (Vector2)advancePoint.position
            : -spawnPosition;

        Vector2 goal = headingBack ? spawnPosition : farSide;

        if (Vector2.Distance(rb.position, goal) < 1f)
        {
            headingBack = !headingBack;
            FindWaypoint(); // look around before sweeping back
            return;
        }

        // Wall right ahead: go around now instead of waiting to get stuck
        if (Physics2D.Raycast(rb.position, goal - rb.position, 2f, obstacleMask))
        {
            FindWaypoint();
            return;
        }

        MoveToward(goal);
    }

    private bool IsTeammate(Transform other)
    {
        MultiAgent otherAgent = other.GetComponent<MultiAgent>();

        // Compares the state itself, not IsOnTeam(id): the Player's id is always 0, same as the first tank's
        return multiAgent != null && otherAgent != null &&
            multiAgent.board.tankStates.Contains(otherAgent.state);
    }

    private void ReportEnemy(Transform target)
    {
        if (multiAgent == null)
        {
            return;
        }

        MultiAgent enemyAgent = target.GetComponent<MultiAgent>();

        if (enemyAgent == null || enemyAgent.state == null)
        {
            return;
        }

        enemyAgent.state.position = target.position;

        bool needBackup = health <= backupHealth && !calledBackup;

        if (reportedEnemyId != enemyAgent.state.GetId() || needBackup)
        {
            multiAgent.SpotEnemy(enemyAgent.state);
            reportedEnemyId = enemyAgent.state.GetId();

            if (needBackup)
            {
                calledBackup = true;
            }
        }
    }

    private void CheckIfStuck()
    {
        checkTimer += Time.deltaTime;

        if (checkTimer >= checkInterval)
        {
            float distanceMoved = Vector2.Distance(
                transform.position, previousPosition);

            if (distanceMoved < stuckThreshold)
            {
                stuckTimer += checkTimer;
            }
            else
            {
                stuckTimer = 0f;
            }

            if (stuckTimer >= 1f)
            {
                isStuck = true;
                stuckTimer = 0f;
            }

            previousPosition = transform.position;
            checkTimer = 0f;
        }
    }

    // Aim past the enemy and off to one side, so the tank drives by instead of stopping
    private void ChooseAttackPosition(Vector2 targetPosition)
    {
        Vector2 forward = (targetPosition - rb.position).normalized;
        Vector2 side = Vector2.Perpendicular(forward)
            * (Random.value < 0.5f ? -1f : 1f);

        attackPosition = targetPosition + (forward + side) * attackDistance;

        // Use the other side if a wall is in the way
        if (Physics2D.Linecast(rb.position, attackPosition, obstacleMask))
        {
            attackPosition = targetPosition + (forward - side) * attackDistance;
        }

        // Pinned or walled in on both sides: break out to open ground, then come back
        if (isStuck ||
            Physics2D.Linecast(rb.position, attackPosition, obstacleMask))
        {
            FindWaypoint();

            if (hasWaypoint)
            {
                attackPosition = waypoint;
                hasWaypoint = false;
            }
        }

        hasAttackPosition = true;
    }
}
