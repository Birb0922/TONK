using UnityEngine;

public class MultiAgent : MonoBehaviour
{
    public TankState state;

    public BlackBoard board;

    public AgentMovement agent;

    public Vector2 assignedTarget;

    public float costThreshold;

    public float healthModifier;

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        agent = GetComponent<AgentMovement>();

        // Subsribe tank to black board
        board.AddTankState(state);
    }

    // BLACKBOARD READ/WRITE
    void Update()
    {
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
                    // Place bid
                    PlaceBid(auction);
                }

            }
        }

    }

    // SPOTTING ENEMIES
    public void SpotEnemy(TankState enemy)
    {
        board.AddEnemySighting(enemy);
    }

    
    


    // AUCTIONS AND BIDDING
    void PlaceAuction(Vector2 target)
    {
        Auction auction = new Auction(board.auctions.Count, state, target);
        board.AddAuction(auction);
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
        Vector2 auctionerPos = auction.requester.position;

        float distance = Vector2.Distance(state.position, auctionerPos);
        float healthPenalty = (1 - state.health / AgentMovement.MAX_HEALTH) * healthModifier;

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


