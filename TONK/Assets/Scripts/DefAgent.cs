using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using static UnityEngine.GraphicsBuffer;

public enum Behaviors {
    FOLLOW,
    RESPOND,
    RETREAT,
    ATTACK,
    PATROL
}
public class DefAgent : AgentMovement
{
    [SerializeField]

    List<TankState> teammates = new List<TankState>();
    bool hasTeammateToDefend;
    Vector2 teammateToDefendPos;


    private float stuckTimer = 0f;
    private float checkTimer = 0f;
    private bool isStuck = false;

    private float checkInterval = 1f;
    private float stuckThreshold = 0.15f;
    private Vector2 previousPosition;

    GameObject enemyInMemory;
    Vector2 spottedEnemyPos;
    float memoryTimer;
    float memoryDuration = 3f;
    int reportedEnemyId = -1;
    bool hasEnemyInMemory;


    float[] utilities = { 0, 0, 0 };
    Behaviors currentBehavior = Behaviors.FOLLOW;

    // Multi-agent

    bool wasAssigned;
    float timeAssigned;

    float responseTimer = 20f;
    protected override void AgentBehaviour()
    {
        if (state == null) return;

        SenseEnemies();
        TrackAssignment();
        GatherTeammates();

        currentBehavior = CalculateUtility();

        if (currentBehavior != Behaviors.RETREAT)
        {
            EngageEnemy();
        }
        RunBehaviors();

        CheckIfStuck();

        if (isStuck)
        {
            hasWaypoint = false;
            FindWaypoint();
            isStuck = false;
        }
    }

    public void GatherTeammates()
    {
        teammates.Clear();

        if (agent == null || agent.board == null)
        {
            return;
        }

        foreach (TankState ts in agent.board.tankStates)
        {
            if (ts.GetId() == state.GetId()) continue;

            teammates.Add(ts);


        }
        if (teammates != null)
        {

        }
    }

    public void SenseEnemies()
    {
        enemyInMemory = null;

        Transform seen = vision.visibleTarget;

        if (seen != null && IsEnemy(seen))
        {
            enemyInMemory = seen.gameObject;
        }

        if (enemyInMemory != null)
        {
            ReportEnemy(enemyInMemory.transform);

            spottedEnemyPos = enemyInMemory.transform.position;
            hasEnemyInMemory = true;
            memoryTimer = memoryDuration;
        } else
        {
            reportedEnemyId = -1;

            if (hasEnemyInMemory)
            {
                memoryTimer -= Time.deltaTime;

                if (memoryTimer < 0) hasEnemyInMemory = false;
            }
        }


    }
    bool IsEnemy(Transform t)
    {
        MultiAgent other = t.GetComponent<MultiAgent>();

        if (other != null && other.state != null && agent != null && agent.board != null)
        {
            return !agent.board.IsOnTeam(other.state.GetId());
        }

        // Not a blackboard tank (e.g. the player): fall back to the manual list.
        return teammates == null || !teammates.Contains(other.state);
    }
    void ReportEnemy(Transform enemy)
    {
        if (agent == null || agent.board == null) return;

        MultiAgent enemyAgent = enemy.GetComponent<MultiAgent>();
        if (enemyAgent == null || enemyAgent.state == null) return;   // e.g. the player

        enemyAgent.state.position = enemy.position;

        if (reportedEnemyId != enemyAgent.state.GetId())
        {
            agent.SpotEnemy(enemyAgent.state);
            reportedEnemyId = enemyAgent.state.GetId();
        }
    }

    public bool GetNearestThreat(Vector2 from, float range, out Vector2 threat)
    {
        bool found = false;
        float bestSqr = range * range;
        Vector2 best = Vector2.zero;

        void Consider(Vector2 p)
        {
            float distance = (p - from).magnitude;

            if (distance < bestSqr)
            {
                bestSqr = distance;
                best = p;
                found = true;
            }
        }

        if (hasEnemyInMemory)
        {
            Consider(spottedEnemyPos);
        }
        if (agent != null && agent.board != null)
        {
            foreach (TankState s in agent.board.enemySightings)
            {
                Consider(s.position);
            }
        }

        threat = best;
        return found;
    }
    void EngageEnemy()
    {
        if (enemyInMemory != null)
        {
            AimAt(enemyInMemory.transform.position);
            ShootAt(enemyInMemory.transform.position);
        }
        else if (hasEnemyInMemory)
        {
            AimAt(spottedEnemyPos);   // keep the turret on where we last saw it
        }
    }
    public void TrackAssignment()
    {
        if (state.isAssigned  && !wasAssigned)
        {
            timeAssigned = Time.time;
        }

        wasAssigned = state.isAssigned;

        if (state.isAssigned && Time.time - timeAssigned > responseTimer)
        {
            state.isAssigned = false;
            wasAssigned = false;
            
        }
    }
    public void RunBehaviors()
    {
        switch (currentBehavior)
        {
            case Behaviors.FOLLOW:
                Follow();
                break;
            case Behaviors.RESPOND:
                Respond();
                break;
            case Behaviors.RETREAT:
                Retreat();
                break;
            case Behaviors.PATROL:
                
                Patrol();
                break;
        }
    }
    public void Follow()
    {
        if (teammateToDefendPos == null) return;

        Vector2 destination;
        Vector2 threat;

        if (GetNearestThreat(teammateToDefendPos, 10, out threat))
        {
            // Cover position: on the far side of the ally from the threat.
            // (This is the original math. Flip the sign to stand between them.)
            Vector2 threatToAlly = teammateToDefendPos - threat;
            destination = teammateToDefendPos + threatToAlly.normalized * 4;
        }
        else
        {
            // No known threat: hang around the ally on our own side of it.
            Vector2 offset = rb.position - teammateToDefendPos;
            destination = offset.sqrMagnitude > 0.01f
                ? teammateToDefendPos + offset.normalized * 4
                : teammateToDefendPos;
        }

        if (Vector2.Distance(destination, rb.position) < 4)
        {
            rb.linearVelocity = Vector2.zero;
            return;
        }

        if (isStuck)
        {
            FindWaypoint();
            destination = waypoint;
        }
        MoveToward(destination);
    }

    void Respond()
    {
        if (!state.isAssigned) return;

        Vector2 goal = state.target;

        if (Vector2.Distance(rb.position, goal) < 5f)
        {
            state.isAssigned = false;
            wasAssigned = false;
            return;
        }

        if (isStuck)
        {
            FindWaypoint();
            goal = waypoint;
        }

        MoveToward(goal);
    }
    public void Patrol()
    {
        if (spottedEnemyPos != null)
        {
            if (Vector2.Distance(rb.position, enemyInMemory.transform.position) < 3f)
            {
                rb.linearVelocity = Vector2.zero;
                return;
            }

            MoveToward(spottedEnemyPos);
            return;
        }


        Transform target = vision.visibleTarget;
        if (agent.board != null && agent.board.enemySightings.Count > 0)
        {
            Vector2 threat;
            GetNearestThreat(transform.position, 30f, out threat);

            if (Vector2.Distance(transform.position, threat) < 3)
            {
                rb.linearVelocity = Vector2.zero;
                return;
            }

            Debug.Log("Moving to threat");
            MoveToward(threat);
        }
        else
        {
            

            if (waypoint == null || Vector2.Distance(transform.position, waypoint) < 1 )
            {
                FindWaypoint();
            }
            MoveToward(waypoint);
        }

        if (isStuck)
        {
            FindWaypoint();
            MoveToward(waypoint);
        }
    }

    public void Retreat()
    {
        Vector2 threat;
        if (GetNearestThreat(transform.position, 5, out threat))
        {
            Vector2 away = (Vector2)transform.position - threat;
            MoveToward((Vector2)transform.position + away.normalized * vision.visionRange);
        } else
        {
            if (hasTeammateToDefend)
            {
                MoveToward(teammateToDefendPos);
            }
        }
        
    }
    public Behaviors CalculateUtility()
    {
        float follow = CalculateUtilityOfTeammates() * 2f;

        // Rises as OUR health drops (0 at full health, about 2.4 at 10 hp).
        float retreat = Mathf.Pow(1f - Mathf.Clamp01(health / 100f), 2f) * 3f;

        float patrol = follow == 0f ? 0.5f : 0f;

        float respond = state.isAssigned ? 0.8f : 0f;

        Behaviors best = Behaviors.PATROL;
        float bestScore = float.MinValue;

        void Consider(Behaviors b, float utility)
        {
            if (b == currentBehavior) utility += 0.1f;
            if (utility > bestScore)
            {
                bestScore = utility;
                best = b;
            }
        }

        Consider(Behaviors.FOLLOW, follow);
        Consider(Behaviors.RESPOND, respond);
        Consider(Behaviors.RETREAT, retreat);
        Consider(Behaviors.PATROL, patrol);

        return best;
    }

    public float CalculateUtilityOfTeammates()
    {
        
        if (teammates.Count == 0)
        {
           
            return 0;
        }
        float bestUtil = 0.0f;
        TankState bestMate = teammates[0];
        foreach (TankState teammate in teammates)
        {
            
            if (teammate == null) continue;

            //AgentMovement agent = teammate.GetComponent<AgentMovement>();

            

            if (agent != null)
            {
                
                float util;
                if (teammate.health == 100)
                {
                    util = 0.2f;
                } else {
                    float healthRatio = Mathf.Clamp01(teammate.health / 100f);
                    float distRatio = Mathf.Clamp01(Vector2.Distance(transform.position, teammate.position) / 10f);
                    util = (1 - healthRatio) * (1 - distRatio);
                }
                if (util > bestUtil)
                {
                    bestUtil = util;
                    bestMate = teammate;
                }
            }

            
            
        }

        teammateToDefendPos = bestMate.position;
        return bestUtil;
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