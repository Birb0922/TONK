
using UnityEngine;

public class RoutePatrolAgent : AgentMovement
{
    public enum PatrolState
    {
        Patrol,
        Pausing,
        Engage,
        Investigate
    }

    [Header("Patrol Route")]
    public Transform[] patrolPoints;
    public bool loopRoute = true;
    public float arrivalDistance = 0.5f;
    private int routeDirection = 1;

    [Header("Waypoint Pause")]
    public float pauseDuration = 2f;

    [Header("Investigation")]
    public float investigationPause = 4f;
    public float investigationArrivalDistance = 0.75f;

    [Header("Combat")]
    public bool shootAtVisibleEnemies = true;

    //  Stuck Detection
    [Header("Stuck Detection")]
    public float stuckCheckInterval = 1f;
    public float stuckMovementThreshold = 0.15f;
    public float stuckTimeLimit = 2f;

    private Vector2 previousPosition;
    private float stuckTimer = 0f;
    private float checkTimer = 0f;

    public PatrolState currentState = PatrolState.Patrol;

    private int currentPointIndex = 0;
    private float pauseTimer = 0f;

    private Vector2 lastKnownPosition;
    private bool hasLastKnownPosition = false;
    private bool wasEngaging = false;

    protected override void Awake()
    {
        base.Awake();

        previousPosition = transform.position;

        if (patrolPoints == null || patrolPoints.Length == 0)
        {
            Debug.LogWarning(
                name + ": No patrol points assigned!",
                this
            );
        }
    }

    protected override void AgentBehaviour()
    {
        Transform target = vision != null
            ? vision.visibleTarget
            : null;

        // ENEMY VISIBLE
        if (target != null)
        {
            lastKnownPosition = target.position;
            hasLastKnownPosition = true;
            wasEngaging = true;

            currentState = PatrolState.Engage;

            AimAt(target.position);

            if (shootAtVisibleEnemies)
            {
                ShootAt(target.position);
            }

            return;
        }

        // ENEMY LOST
        if (wasEngaging)
        {
            wasEngaging = false;

            if (hasLastKnownPosition)
            {
                currentState = PatrolState.Investigate;
                pauseTimer = 0f;
            }
            else
            {
                currentState = PatrolState.Patrol;
            }
        }

        switch (currentState)
        {
            case PatrolState.Patrol:
                PatrolRoute();
                break;

            case PatrolState.Pausing:
                PauseAtWaypoint();
                break;

            case PatrolState.Investigate:
                InvestigatePosition();
                break;
        }
    }

    private void PatrolRoute()
    {
        if (patrolPoints == null || patrolPoints.Length == 0)
        {
            return;
        }

        Transform point = patrolPoints[currentPointIndex];

        if (point == null)
        {
            AdvanceToNextPoint();
            return;
        }

        // NEW: Check whether the tank is stuck.
        if (CheckIfStuck())
        {
            Debug.Log(name + " is stuck! Moving to next waypoint.");

            AdvanceToNextPoint();

            currentState = PatrolState.Patrol;
            pauseTimer = 0f;

            ResetStuckDetection();

            return;
        }

        float distance = Vector2.Distance(
            rb.position,
            point.position
        );

        if (distance <= arrivalDistance)
        {
            currentState = PatrolState.Pausing;
            pauseTimer = 0f;
            ResetStuckDetection();
            return;
        }

        MoveToward(point.position);
    }

    private void PauseAtWaypoint()
    {
        pauseTimer += Time.deltaTime;

        if (pauseTimer >= pauseDuration)
        {
            AdvanceToNextPoint();
            currentState = PatrolState.Patrol;
            ResetStuckDetection();
        }
    }

    private void AdvanceToNextPoint()
    {
        if (patrolPoints == null || patrolPoints.Length < 2)
        {
            return;
        }

        if (loopRoute)
        {
            currentPointIndex += routeDirection;

            // Reverse direction at either end.
            if (currentPointIndex >= patrolPoints.Length - 1)
            {
                currentPointIndex = patrolPoints.Length - 1;
                routeDirection = -1;
            }
            else if (currentPointIndex <= 0)
            {
                currentPointIndex = 0;
                routeDirection = 1;
            }
        }
        else
        {
            if (currentPointIndex < patrolPoints.Length - 1)
            {
                currentPointIndex++;
            }
        }
    }

    private void InvestigatePosition()
    {
        float distance = Vector2.Distance(
            rb.position,
            lastKnownPosition
        );

        if (distance > investigationArrivalDistance)
        {
            MoveToward(lastKnownPosition);
            return;
        }

        pauseTimer += Time.deltaTime;

        if (pauseTimer >= investigationPause)
        {
            hasLastKnownPosition = false;
            pauseTimer = 0f;
            currentState = PatrolState.Patrol;
            ResetStuckDetection();
        }
    }

    // NEW: Detects whether the tank has stopped moving.
    private bool CheckIfStuck()
    {
        checkTimer += Time.deltaTime;

        if (checkTimer >= stuckCheckInterval)
        {
            float distanceMoved = Vector2.Distance(
                transform.position,
                previousPosition
            );

            if (distanceMoved < stuckMovementThreshold)
            {
                stuckTimer += checkTimer;
            }
            else
            {
                stuckTimer = 0f;
            }

            previousPosition = transform.position;
            checkTimer = 0f;

            if (stuckTimer >= stuckTimeLimit)
            {
                return true;
            }
        }

        return false;
    }

    // NEW: Reset stuck detection when changing behavior.
    private void ResetStuckDetection()
    {
        stuckTimer = 0f;
        checkTimer = 0f;
        previousPosition = transform.position;
    }

    public void InvestigatePosition(Vector2 position)
    {
        lastKnownPosition = position;
        hasLastKnownPosition = true;
        wasEngaging = false;
        pauseTimer = 0f;
        currentState = PatrolState.Investigate;

        ResetStuckDetection();
    }

    public void ResumePatrol()
    {
        wasEngaging = false;
        pauseTimer = 0f;
        currentState = PatrolState.Patrol;

        ResetStuckDetection();
    }
}
