using System.Collections.Generic;
using System.Linq;
using UnityEngine;

public class GameManager : MonoBehaviour
{
    public List<GameObject> tankTypes;
    public GameObject player;
    public List<Transform> spawnpointsA;
    public List<Transform> spawnpointsB;

    public List<GameObject> teamA = new List<GameObject>();
    public BlackBoard blackBoardA = new BlackBoard();

    public List<GameObject> teamB = new List<GameObject>();
    public BlackBoard blackBoardB = new BlackBoard();


    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        // Instantiate one of each tank type, one team spawns the player
        
        // Team A
        for (int i = 0; i < tankTypes.Count - 1; i++)
        {
            GameObject g = Instantiate(tankTypes[i], spawnpointsA[i].position, spawnpointsA[i].rotation);

            MultiAgent ma = g.GetComponent<MultiAgent>();

            if (ma != null)
            {
                ma.board = blackBoardA;
            }
        }
        // Temp add player to team A
        
        //GameObject p = Instantiate(player, spawnpointsA[spawnpointsA.Count - 1]);

        // Player needs to be added to the blackboard so that teammates see the player

        // Team B
        for (int i = 0; i < tankTypes.Count; i++)
        {
            GameObject g = Instantiate(tankTypes[i], spawnpointsB[i].position, spawnpointsB[i].rotation);

            MultiAgent ma = g.GetComponent<MultiAgent>();

            if (ma != null)
            {
                ma.board = blackBoardB;
            }
        }

        // Subscribe to death signal to update active tank list

        // Subscribe to player death to end game
    }

    // Update is called once per frame
    void Update()
    {
        
    }

    public void EndGame()
    {

    }
}
