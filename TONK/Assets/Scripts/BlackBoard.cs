
using System;
using System.Collections.Generic;
using UnityEngine;

[Serializable]
public class BlackBoard
{
    public List<TankState> tankStates;
    public List<TankState> enemySightings;
    public List<Auction> auctions;

    public BlackBoard()
    {
        tankStates = new List<TankState>();
        enemySightings = new List<TankState>();
        auctions = new List<Auction>();
    }

    public void AddTankState(TankState state)
    {
        if (state == null) return;

        if (!tankStates.Contains(state))
        {
            tankStates.Add(state);
        }
    }

    public void RemoveTankState(TankState state)
    {
        tankStates.Remove(state);
    }

    public void AddEnemySighting(TankState enemy)
    {
        if (enemy == null) return;

        TankState existing = enemySightings.Find(
            e => e.id == enemy.id
        );

        if (existing == null)
        {
            existing = new TankState(
                enemy.position,
                enemy.health,
                enemy.role
            );

            existing.id = enemy.id;
            existing.team = enemy.team;

            enemySightings.Add(existing);
        }

        existing.position = enemy.position;
        existing.health = enemy.health;
        existing.role = enemy.role;
        existing.team = enemy.team;
        existing.lastSeenTime = Time.time;
    }

    public void RemoveEnemySighting(TankState state)
    {
        if (state == null) return;

        enemySightings.RemoveAll(e => e.id == state.id);
    }

    public TankState GetLatestEnemySighting(float memoryDuration)
    {
        enemySightings.RemoveAll(
            e => Time.time - e.lastSeenTime > memoryDuration
        );

        if (enemySightings.Count == 0)
        {
            return null;
        }

        TankState latest = enemySightings[0];

        foreach (TankState enemy in enemySightings)
        {
            if (enemy.lastSeenTime > latest.lastSeenTime)
            {
                latest = enemy;
            }
        }

        return latest;
    }

    public void AddAuction(Auction auction)
    {
        if (auction != null)
        {
            auctions.Add(auction);
        }
    }

    public void HandleAuction(Auction auction)
    {
        if (auction == null || auction.resolved) return;

        Bid winner = auction.GetWinner();

        if (winner != null)
        {
            winner.bidder.target = auction.auctionTarget;
            winner.bidder.isAssigned = true;
            Debug.Log("Bidder" + winner.bidder.role + " was assigned.");
        }

        auction.resolved = true;
    }

    public TankState GetTankState(int id)
    {
        return tankStates.Find(t => t.GetId() == id);
    }

    public void CleanupAuctions()
    {
        auctions.RemoveAll(
            a => a.resolved && Time.time - a.createdAt > 10f
        );
    }
}

[Serializable]
public class Auction
{
    public int auctionId;
    public TankState requester;
    public List<Bid> bids;
    public Vector2 auctionTarget;

    public float createdAt;
    public bool resolved = false;

    public Auction(int id, TankState requester, Vector2 target)
    {
        auctionId = id;
        this.requester = requester;
        auctionTarget = target;

        bids = new List<Bid>();
        createdAt = Time.time;
    }

    public Bid GetWinner()
    {
        Bid bestBid = null;

        foreach (Bid bid in bids)
        {
            if (bid.bidder == null || bid.bidder.isAssigned)
            {
                continue;
            }

            if (bestBid == null || bid.bidCost < bestBid.bidCost)
            {
                bestBid = bid;
            }
        }

        return bestBid;
    }

    public void AwardBidder(int bidderId) { }
}

[Serializable]
public class Bid
{
    public TankState bidder;
    public int bidderId;
    public float bidCost;

    public Bid(TankState tank, int id, float cost)
    {
        bidder = tank;
        bidderId = id;
        bidCost = cost;
    }
}

[Serializable]
public class TankState
{
    public static int nextID = 0;

    public int id;
    public Vector2 position;
    public int health;
    public ROLE role;
    public int team;

    public Vector2 target;
    public bool isAssigned = false;

    public float lastSeenTime;

    public TankState(Vector2 pos, int health, ROLE role)
    {
        id = nextID++;
        position = pos;
        this.health = health;
        this.role = role;
    }

    public int GetId()
    {
        return id;
    }
}

public enum ROLE
{
    ATTACK,
    DEFENSE,
    NORMAL,
    RANGER,
    PATROL,
    PLAYER
}
