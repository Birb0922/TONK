
using System.Collections.Generic;
using UnityEngine;

public class MultiAgent : MonoBehaviour
{
    public TankState state;
    public BlackBoard board;
    public AgentMovement agent;

    public Vector2 assignedTarget;

    public float costThreshold = 100f;
    public float healthModifier = 10f;

    public float auctionDuration = 1f;
    public float helpRequestCooldown = 5f;

    private float lastHelpRequestTime = -10f;

    private static int nextAuctionID = 0;

    void Start()
    {
        agent = GetComponent<AgentMovement>();

        state.team = agent.team;

        board.AddTankState(state);
    }

    void Update()
    {
        if (board == null || state == null || agent == null)
        {
            return;
        }

        state.position = transform.position;
        state.health = agent.health;
        state.team = agent.team;
        state.role = agent.role;

        if (state.isAssigned)
        {
            assignedTarget = state.target;
        }

        ProcessAuctions();
    }


    public void SpotEnemy(Transform enemy)
    {
        if (board == null || enemy == null) return;

        AgentMovement enemyAgent = enemy.GetComponentInParent<AgentMovement>();

        TankState enemyState;

            if (enemyAgent.team == agent.team)
            {
                return;
            }

            enemyState = enemyAgent.state;

        board.AddEnemySighting(enemyState);
    }

    public TankState GetLatestEnemySighting(float memoryDuration)
    {
        if (board == null) return null;

        return board.GetLatestEnemySighting(memoryDuration);
    }


    public void RequestHelp(Vector2 enemyPosition)
    {
        if (board == null || state == null) return;

        if (Time.time - lastHelpRequestTime < helpRequestCooldown)
        {
            return;
        }

        foreach (Auction auction in board.auctions)
        {
            if (auction.requester.id == state.id && !auction.resolved)
            {
                return;
            }
        }

        PlaceAuction(enemyPosition);

        lastHelpRequestTime = Time.time;
    }

    void PlaceAuction(Vector2 target)
    {
        Auction auction = new Auction(
            nextAuctionID++,
            state,
            target
        );

        board.AddAuction(auction);

        Debug.Log("auction has been created");
    }


    void ProcessAuctions()
    {
        List<Auction> activeAuctions =
            new List<Auction>(board.auctions);

        foreach (Auction auction in activeAuctions)
        {
            if (auction.resolved)
            {
                continue;
            }

            if (auction.requester.id == state.id)
            {
                if (Time.time - auction.createdAt >= auctionDuration)
                {
                    Bid winner = auction.GetWinner();

                    board.HandleAuction(auction);
                }

                continue;
            }

            if (state.isAssigned || agent.health < 30)
            {
                continue;
            }

            if (Time.time - auction.createdAt > auctionDuration)
            {
                continue;
            }

            bool alreadyBid = false;

            foreach (Bid bid in auction.bids)
            {
                if (bid.bidderId == state.id)
                {
                    alreadyBid = true;
                    break;
                }
            }

            if (alreadyBid)
            {
                continue;
            }

            float cost = CalculateCost(auction);

            if (cost <= costThreshold)
            {
                PlaceBid(auction, cost);
            }
        }

        board.CleanupAuctions();
    }

    void PlaceBid(Auction auction, float cost)
    {
        Bid bid = new Bid(state, state.GetId(), cost);

        auction.bids.Add(bid);
    }


    float CalculateCost(Auction auction)
    {
        float distance = Vector2.Distance(
            state.position,
            auction.auctionTarget
        );

        float healthPenalty =
            (1f - Mathf.Clamp01(
                (float)state.health / AgentMovement.MAX_HEALTH
            )) * healthModifier;

        return (distance + healthPenalty)
            * GetRoleModifier(state.role);
    }

    public static float GetRoleModifier(ROLE role)
    {
        switch (role)
        {
            case ROLE.ATTACK:
                return 1.5f;

            case ROLE.DEFENSE:
                return 1.2f;

            case ROLE.NORMAL:
                return 1f;

            case ROLE.PATROL:
                return 0.9f;

            case ROLE.RANGER:
                return 1f;
            case ROLE.PLAYER: // player should not place bids
                return Mathf.Infinity;
            default:
                return 1f;
        }
    }

    void OnDestroy()
    {
        if (board != null && state != null)
        {
            board.RemoveTankState(state);
        }
    }
}
