
using UnityEngine;

public class MultiAgent : MonoBehaviour
{
    public TankState state;

    public BlackBoard board;

    public AgentMovement agent;

    public Vector2 assignedTarget;

    public float costThreshold;

    public float healthModifier;

    // MULTIAGENT ADDITION
    public float auctionDuration = 2f;

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        agent = GetComponent<AgentMovement>();

        // Initialize blackboard lists
        board.Initialize();

        // Subscribe tank to blackboard
        board.AddTankState(state);
    }

    // BLACKBOARD READ/WRITE
    void Update()
    {
        // Update tank information on blackboard
        state.position = transform.position;
        state.health = agent.health;

        //write to board

        // reading

        // reading auctions and bidding

        if (state.isAssigned == false)
        {
            var auctions = board.auctions;

            foreach (Auction auction in auctions)
            {
                // Find the cost
                float cost = CalculateCost(auction);

                // Determine if cost of this auction is feasible and not already assigned
                if (cost < costThreshold)
                {
                    // Check if already bid
                    bool alreadyBid = false;

                    foreach (Bid bid in auction.bids)
                    {
                        if (bid.bidderId == state.GetId())
                        {
                            alreadyBid = true;
                            break;
                        }
                    }

                    // Place bid
                    if (!alreadyBid)
                    {
                        PlaceBid(auction);
                    }
                }
            }
        }

        // MULTIAGENT ADDITION: Resolve expired auctions
        foreach (Auction auction in board.auctions.ToArray())
        {
            if (Time.time >= auction.creationTime + auctionDuration)
            {
                if (auction.bids.Count > 0)
                {
                    board.HandleAuction(auction);
                }

                board.auctions.Remove(auction);
            }
        }
    }

    // SPOTTING ENEMIES
    public void SpotEnemy(TankState enemy)
    {
        board.AddEnemySighting(enemy);

        // Create an auction for the spotted enemy
        PlaceAuction(enemy.position);
    }

    // AUCTIONS AND BIDDING
    void PlaceAuction(Vector2 target)
    {
        // Prevent duplicate auctions
        foreach (Auction auction in board.auctions)
        {
            if (auction.requester.GetId() == state.GetId() &&
                Vector2.Distance(auction.auctionTarget, target) < 2f)
            {
                return;
            }
        }

        Auction newAuction = new Auction(
            board.auctions.Count, state, target);

        board.AddAuction(newAuction);
    }

    void PlaceBid(Auction auction)
    {
        // board.getauction.getlist of bids
        // Auction auction = board.auctions.Find(a => a.auctionId == auctionId);

        Bid bid = new Bid(state, state.GetId(), CalculateCost(auction));

        auction.bids.Add(bid);
    }

    // HELPER METHODS

    float CalculateCost(Auction auction)
    {
        // Calculate distance to the auction target
        Vector2 auctionerPos = auction.auctionTarget;

        float distance = Vector2.Distance(state.position, auctionerPos);

        float healthPenalty =
            (1f - (float)state.health / AgentMovement.MAX_HEALTH)
            * healthModifier;

        return (distance + healthPenalty) * GetRoleModifier(state.role);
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
                return 1;

            case ROLE.PATROL:
                return 0.9f;

            case ROLE.RANGER:
                return 1;

            default:
                return 1;
        }
    }
}
