
using NUnit.Framework;
using System;
using System.Collections;
using System.Collections.Generic;
using Unity.Mathematics;
using UnityEngine;

[Serializable]
/*  CLASS BLACKBOARD
 *  This is the main blackboard that tanks will use as a centralized point of knowledge
 *  Tanks will be able to write and read from this class
 *  Here is what the blackboard will store:
 *  -   The blackboard will store all team information, like position, health, etc.
 *  -   The blackboard will store information on enemies that have been spotted by team members
 *  -   The blackboard will store all active bids that teammates have created
 *  As of right now, the squad leader will contain the blackboard
 *  At game start, every teammate will store a reference to their team's blackboard
 */
public class BlackBoard
{
    public List<TankState> tankStates = new List<TankState>(); // stores lists giving attributes of each tank on team
    public List<TankState> enemySightings = new List<TankState>(); // stores enemies that the "team" can see
    public List<Auction> auctions = new List<Auction>(); // stores auctions that tanks have called

    public void Initialize()
    {
        if (tankStates == null)
            tankStates = new List<TankState>();

        if (enemySightings == null)
            enemySightings = new List<TankState>();

        if (auctions == null)
            auctions = new List<Auction>();
    }

    public void AddTankState(TankState state)
    {
        if (!tankStates.Exists(t => t.GetId() == state.GetId()))
        {
            tankStates.Add(state);
        }
    }

    public void RemoveTankState(TankState state)
    {
        tankStates.Remove(state);
    }

    public void AddEnemySighting(TankState state)
    {
        // Check if enemy is already on the board
        TankState existing = enemySightings.Find(
            e => e.GetId() == state.GetId());

        if (existing == null)
        {
            enemySightings.Add(state);
        }
        else
        {
            existing.position = state.position;
            existing.health = state.health;
        }
    }

    public void RemoveEnemySighting(TankState state)
    {
        enemySightings.Remove(state);
    }

    public void AddAuction(Auction auction)
    {
        auctions.Add(auction);
    }

    public void HandleAuction(Auction auction)
    {
        Bid winningBid = auction.GetWinner();

        if (winningBid == null)
            return;

        TankState winner = winningBid.bidder;

        // assign winner new target from auction
        winner.target = auction.auctionTarget;
        winner.isAssigned = true;
    }

    public TankState GetTankState(int id)
    {
        return tankStates.Find(t => t.GetId() == id);
    }

    public bool IsOnTeam(int findId)
    {
        foreach (TankState state in tankStates)
        {
            if (state.id == findId)
            {
                return true;
            }
        }
        return false;
    }
}


/*  CLASS AUCTION
 *  This will be the basis for all types of requests made by tanks
 *  When a tank needs help or requires the utility of another tank, it will create an auction
 *  Here is what auctions can do:
 *  -   An auction can be to request backup by any other tank
 *  -   An auction can be to mark an enemy as a high priority target    ** This will likely only be made by the squad leader**
 *  -   An auction can []
 *  Once the auction has ended, it will pick the best bid that was made and assign the bidder for the task
 */
[Serializable]
public class Auction
{
    public int auctionId;
    public TankState requester; // this is the ID of the tank who is calling

    public List<Bid> bids; // all of the active bids that teammates have created

    public Vector2 auctionTarget;

    // MULTIAGENT ADDITION
    public float creationTime;

    public Auction(int id, TankState requester, Vector2 target)
    {
        auctionId = id;
        this.requester = requester;
        auctionTarget = target;

        bids = new List<Bid>();

        // Record when auction was created
        creationTime = Time.time;
    }

    public Bid GetWinner() // picks the winner of the auction
    {
        if (bids.Count == 0)
            return null;

        Bid bestBid = null;

        foreach (Bid bid in bids)
        {
            bool bidderIsAvailable = bid.bidder.isAssigned == false;

            if (bidderIsAvailable)
            {
                if (bestBid == null || bid.bidCost < bestBid.bidCost)
                {
                    bestBid = bid;
                }
            }
        }

        return bestBid;
    }

    public void AwardBidder(int bidderId)
    {
        Bid winner = bids.Find(b => b.bidderId == bidderId);

        if (winner == null || winner.bidder == null)
            return;

        if (winner.bidder.isAssigned)
            return;

        winner.bidder.target = auctionTarget;
        winner.bidder.isAssigned = true;
    }
}


[Serializable]
public class Bid
{
    public TankState bidder;

    public int bidderId;
    private Vector2 bidderPos;

    public float bidCost;

    public Bid(TankState tank, int id, float cost)
    {
        bidder = tank;
        bidderId = id;
        bidCost = cost;
    }

    private void PlaceBid(int auctionId, TankState bidder)
    {
        // Places a bid at auction auctionId
    }
}


/*
 * CLASS TANKSTATE
 * This class wraps attributes of each tank into an object to make it easier to organize
 */
[Serializable]
public class TankState
{
    public static int nextID = 0;

    public int id;
    public Vector2 position;
    public int health;

    public ROLE role;

    public Vector2 target;

    public bool isAssigned = false;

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
    PATROL
}
