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
    public List<TankState> tankStates; // stores lists giving attributes of each team on team
    public List<TankState> enemySightings; // stores enemies that the "team" can see
    public List<Auction> auctions; // stores auctions that tanks have called

    public void AddTankState(TankState  state)
    {
        tankStates.Add(state);
    }
    public void RemoveTankState(TankState state)
    {
        tankStates.Remove(state);
    }
    public void AddEnemySighting(TankState state)
    {
        enemySightings.Add(state);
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
        TankState winner = auction.GetWinner().bidder;

        // assign winner new target from auction
        winner.target = auction.auctionTarget;
        winner.isAssigned = true;

    }
    public TankState GetTankState(int id)
    {
        return tankStates.Find(t => t.GetId() == id);
    }
}

/*  CLASS AUCTION
 *  This will be the basis for all types of requests made my tanks 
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

    public List<Bid> bids; // all of the active bids for this auction

    public Vector2 auctionTarget;

    public Auction (int id, TankState requester, Vector2 target)
    {
        auctionId = id;
        this.requester = requester;
        auctionTarget = target;
    }

    public Bid GetWinner() // picks the winner of the auction
    {
        Bid bestBid = bids[0];

        foreach (Bid bid in bids)
        {
            bool bidderIsAvailable = bid.bidder.isAssigned == false;

            if (bid.bidCost < bestBid.bidCost && bidderIsAvailable)
            {
                bestBid = bid;
            }
        }

        return bestBid;
    }

    public void AwardBidder(int bidderId)
    {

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
