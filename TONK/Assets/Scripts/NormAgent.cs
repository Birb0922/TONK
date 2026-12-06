using UnityEngine;

public class NormAgent : AgentMovement
{
    private Vector2 lastKnownPosition;
    private bool hasLastKnownPosition = false;

    private float enemyMemoryDuration = 3f;
    private float lostSightTimer = 0f;

    private Vector2 previousPosition;
    private float stuckTimer = 0f;
    private float checkTimer = 0f;
    private bool isStuck = false;

    private float checkInterval = 1f;
    private float stuckThreshold = 0.15f;

    protected override void AgentBehaviour()
    {
        Transform target = vision.visibleTarget;

        if (health < 30)
        {
            if (target != null)
            {
                Vector2 away = (Vector2)transform.position - (Vector2)target.position;

                Vector2 retreatPosition = (Vector2)transform.position + away.normalized * vision.visionRange;

                MoveToward(retreatPosition);
            }
            else
            {
                rb.linearVelocity = Vector2.zero;
                rb.angularVelocity = 0f;
            }

            return;
        }

        if (target != null)
        {
            lastKnownPosition = target.position;
            hasLastKnownPosition = true;

            lostSightTimer = 0f;

            rb.linearVelocity = Vector2.zero;
            rb.angularVelocity = 0f;

            AimAt(target.position);
            ShootAt(target.position);

            stuckTimer = 0f;
            checkTimer = 0f;
            isStuck = false;
            previousPosition = transform.position;

            return;
        }

        if (hasLastKnownPosition && lostSightTimer < enemyMemoryDuration)
        {
            lostSightTimer += Time.deltaTime;

            if (Vector2.Distance(transform.position,lastKnownPosition) > 0.5f)
            {
                MoveToward(lastKnownPosition);
            }
            else
            {
                rb.linearVelocity = Vector2.zero;
                rb.angularVelocity = 0f;
            }

            return;
        }

        CheckIfStuck();

        if (isStuck)
        {
            hasWaypoint = false;
            FindWaypoint();
            isStuck = false;
        }

        if (!hasWaypoint || Vector2.Distance(transform.position, waypoint) < 0.5f)
        {
            FindWaypoint();
        }

        MoveToward(waypoint);
    }

    private void CheckIfStuck()
    {
        checkTimer += Time.deltaTime;

        if (checkTimer >= checkInterval)
        {
            float distanceMoved = Vector2.Distance(transform.position, previousPosition);

            if (distanceMoved < stuckThreshold)
            {
                stuckTimer += checkTimer;
            }
            else
            {
                stuckTimer = 0f;
            }

            if (stuckTimer >= 2f)
            {
                isStuck = true;
                stuckTimer = 0f;
            }

            previousPosition = transform.position;
            checkTimer = 0f;
        }
    }
}
