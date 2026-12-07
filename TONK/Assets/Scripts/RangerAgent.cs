using UnityEngine;

// Scouts for enemies, then holds a firing spot at long range with a clear shot.
// The vision cone is on the body, so it reverses away from close enemies to keep them in sight.
public class RangerAgent : AgentMovement
{
    public float preferredRange = 9f; // distance it tries to shoot from (vision reaches 12)
    public float minRange = 5.5f;     // closer than this and it backs off (other tanks see 5)
    public int retreatHealth = 30;

    private float enemyMemoryDuration = 1.5f; // keeps firing at an enemy this long after losing sight
    private float sightingMemoryDuration = 5f; // how old a teammate's report can be
    private float huntDuration = 10f;          // how long it keeps heading to a report after it leaves the board

    private Vector2 huntPosition;
    private float huntUntil = -1f;

    private Vector2 lastKnownPosition;
    private float lastSeenTime = -100f;

    private Vector2 firingSpot;
    private bool hasFiringSpot = false;
    private Vector2 firingSpotEnemy; // enemy position the firing spot was picked for

    private Vector2 viaPoint; // stop on the way round a wall
    private bool hasViaPoint = false;

    private float detourUntil = 0f;
    private bool backingOff = false;

    private Vector2 previousPosition;
    private float stuckTimer = 0f;
    private float checkTimer = 0f;
    private bool isStuck = false;

    private float checkInterval = 0.5f;
    private float stuckThreshold = 0.15f;

    protected override void Awake()
    {
        base.Awake();
        previousPosition = transform.position;
    }

    protected override void AgentBehaviour()
    {
        Transform target = vision.visibleTarget;

        if (target != null && IsFriendly(target))
        {
            target = null;
        }

        CheckIfStuck();

        if (target != null)
        {
            lastKnownPosition = target.position;
            lastSeenTime = Time.time;

            // MULTIAGENT: Share what we see; this is the ranger's main job
            agent.SpotEnemy(target);
        }

        bool rememberEnemy = Time.time - lastSeenTime < enemyMemoryDuration;

        if (health < retreatHealth)
        {
            Retreat(rememberEnemy);
            return;
        }

        if (target != null)
        {
            state.isAssigned = false;
            Engage(target.position);
            return;
        }

        // Just lost sight: keep firing where it was and turn back toward it
        if (rememberEnemy)
        {
            AimAt(lastKnownPosition);
            ShootAt(lastKnownPosition);
            Face(lastKnownPosition);
            return;
        }

        // Stuck: drive to a random open spot for a moment, then carry on
        if (isStuck)
        {
            FindWaypoint();
            detourUntil = Time.time + 1.5f;
            hasFiringSpot = false;
            isStuck = false;
        }

        if (Time.time < detourUntil && hasWaypoint)
        {
            MoveToward(waypoint);
            return;
        }

        // MULTIAGENT: Go where the team assigned us, but stop at long range
        if (state.isAssigned)
        {
            if (TakeFiringPosition(state.target))
            {
                state.isAssigned = false;
            }

            return;
        }

        // MULTIAGENT: Line up on the most recent enemy a teammate reported.
        // Teammates clear old reports off the board after a few seconds, so keep our own copy until we get there.
        TankState sighting = agent.GetLatestEnemySighting(sightingMemoryDuration);

        if (sighting != null)
        {
            huntPosition = sighting.position;
            huntUntil = Time.time + huntDuration;
        }

        if (Time.time < huntUntil)
        {
            if (TakeFiringPosition(huntPosition))
            {
                // In position but nothing in sight: look for a moment, then go back to scouting
                huntUntil = Mathf.Min(huntUntil, Time.time + 1.5f);
            }

            return;
        }

        Scout();
    }

    private void Engage(Vector2 enemyPosition)
    {
        AimAt(enemyPosition);

        // Can see it but the gun's line is clipped by a wall: move to a spot with a clean shot
        if (!ClearShot(firingpoint.position, enemyPosition))
        {
            if (TakeFiringPosition(enemyPosition))
            {
                ShootAt(enemyPosition); // at the best spot we found: take the shot anyway
            }

            return;
        }

        hasFiringSpot = false;
        ShootAt(enemyPosition);
        Face(enemyPosition); // keep it in the vision cone

        // Start backing off when it gets inside minRange, and keep going until back at preferredRange
        float distance = Vector2.Distance(rb.position, enemyPosition);

        if (distance < minRange)
        {
            backingOff = true;
        }
        else if (distance >= preferredRange)
        {
            backingOff = false;
        }

        if (!backingOff)
        {
            return; // hold position and shoot
        }

        // Too close: reverse while still facing it

        if (!Physics2D.Raycast(rb.position, -transform.up, 1.2f, obstacleMask))
        {
            MoveForward(-1f);
            return;
        }

        // Wall behind: slide out sideways instead
        Vector2 away = (rb.position - enemyPosition).normalized;
        Vector2 side = Vector2.Perpendicular(away) * 3f;
        Vector2 sidestep = Physics2D.Linecast(rb.position, rb.position + side, obstacleMask)
            ? rb.position - side
            : rb.position + side;

        MoveToward(sidestep);
    }

    // Drives to a spot preferredRange from the enemy with a clear line of fire. Returns true once there.
    private bool TakeFiringPosition(Vector2 enemyPosition)
    {
        if (!hasFiringSpot || Vector2.Distance(firingSpotEnemy, enemyPosition) > 2f)
        {
            hasFiringSpot = PickFiringSpot(enemyPosition, out firingSpot);
            firingSpotEnemy = enemyPosition;
        }

        if (!hasFiringSpot)
        {
            GoTo(enemyPosition); // nowhere good to stand: close in until we can see it
            return false;
        }

        if (Vector2.Distance(rb.position, firingSpot) < 0.75f)
        {
            Face(enemyPosition);
            return true;
        }

        GoTo(firingSpot);
        return false;
    }

    // Drive to a point; if a wall is in the way, go via a spot with a clear run to both us and the goal
    private void GoTo(Vector2 goal)
    {
        if (ClearPath(rb.position, goal))
        {
            hasViaPoint = false;
            MoveToward(goal);
            return;
        }

        if (hasViaPoint && Vector2.Distance(rb.position, viaPoint) < 0.75f)
        {
            hasViaPoint = false; // reached it; pick the next leg
        }

        if (!hasViaPoint || !ClearPath(viaPoint, goal))
        {
            hasViaPoint = FindViaPoint(goal, out viaPoint);
        }

        MoveToward(hasViaPoint ? viaPoint : goal);
    }

    // shortcut: only finds routes with one turn, so long mazes still rely on the stuck detour
    private bool FindViaPoint(Vector2 goal, out Vector2 best)
    {
        best = goal;
        float bestLength = float.MaxValue;

        for (float radius = 3f; radius <= 12f; radius += 3f)
        {
            for (float angle = 0f; angle < 360f; angle += 15f)
            {
                Vector2 candidate = rb.position + (Vector2)(Quaternion.Euler(0f, 0f, angle) * Vector2.up) * radius;

                if (Physics2D.OverlapCircle(candidate, 0.6f, obstacleMask) != null ||
                    !ClearPath(rb.position, candidate) ||
                    !ClearPath(candidate, goal))
                {
                    continue;
                }

                float length = radius + Vector2.Distance(candidate, goal);

                if (length < bestLength)
                {
                    bestLength = length;
                    best = candidate;
                }
            }
        }

        return bestLength < float.MaxValue;
    }

    // Bullet-wide line, so a shot that would clip a wall corner counts as blocked
    private bool ClearShot(Vector2 from, Vector2 to)
    {
        Vector2 direction = to - from;
        return !Physics2D.CircleCast(from, 0.2f, direction, direction.magnitude, obstacleMask);
    }

    // Wide enough for the tank's body, not just a thin line
    private bool ClearPath(Vector2 from, Vector2 to)
    {
        Vector2 direction = to - from;
        return !Physics2D.CircleCast(from, 0.45f, direction, direction.magnitude, obstacleMask);
    }

    private bool PickFiringSpot(Vector2 enemyPosition, out Vector2 spot)
    {
        Vector2 fromEnemy = rb.position - enemyPosition;
        Vector2 direction = fromEnemy.sqrMagnitude > 0.01f ? fromEnemy.normalized : Vector2.up;

        // Prefer our own side of the enemy, then swing further round
        float[] angles = { 0f, 35f, -35f, 70f, -70f, 110f, -110f };

        foreach (float angle in angles)
        {
            Vector2 candidate = enemyPosition +
                (Vector2)(Quaternion.Euler(0f, 0f, angle) * direction) * preferredRange;

            bool open = Physics2D.OverlapCircle(candidate, 0.6f, obstacleMask) == null;
            bool clearShot = ClearShot(candidate, enemyPosition);

            if (open && clearShot)
            {
                spot = candidate;
                return true;
            }
        }

        spot = enemyPosition;
        return false;
    }

    private void Retreat(bool rememberEnemy)
    {
        if (!rememberEnemy)
        {
            return; // nothing to run from: sit still
        }

        // MULTIAGENT: Call teammates onto the enemy
        agent.RequestHelp(lastKnownPosition);

        AimAt(lastKnownPosition);
        ShootAt(lastKnownPosition);

        Vector2 away = (rb.position - lastKnownPosition).normalized;
        MoveToward(rb.position + away * vision.visionRange);
    }

    private void Scout()
    {
        if (!hasWaypoint || Vector2.Distance(rb.position, waypoint) < 0.75f)
        {
            FindWaypoint();
        }

        MoveToward(waypoint);
    }

    // Turn on the spot to face a point (keeps the vision cone on it)
    private void Face(Vector2 position)
    {
        Vector2 direction = position - rb.position;

        if (direction.sqrMagnitude < 0.01f)
        {
            return;
        }

        float targetAngle = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg - 90f;
        Turn(Mathf.DeltaAngle(rb.rotation, targetAngle));
    }

    // Same check as NormAgent: GameManager's team lists first, then the team number
    private bool IsFriendly(Transform target)
    {
        GameObject targetObject = target.root.gameObject;

        if (GameManager.Instance != null && GameManager.Instance.AreTeammates(gameObject, targetObject))
        {
            return true;
        }

        AgentMovement other = target.GetComponentInParent<AgentMovement>();

        if (other != null)
        {
            return other.team == team;
        }

        return true;
    }

    private void CheckIfStuck()
    {
        checkTimer += Time.deltaTime;

        if (checkTimer < checkInterval)
        {
            return;
        }

        // Standing still on purpose (fighting, or holding a firing spot) is not stuck
        bool wantsToMove = !(hasFiringSpot && Vector2.Distance(rb.position, firingSpot) < 0.75f)
            && Time.time - lastSeenTime >= enemyMemoryDuration;

        if (wantsToMove && Vector2.Distance(transform.position, previousPosition) < stuckThreshold)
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
