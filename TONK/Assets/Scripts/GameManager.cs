
using System.Collections.Generic;
using TMPro;
using UnityEngine;

public class GameManager : MonoBehaviour
{
    public static GameManager Instance { get; private set; }

    public List<GameObject> tankTypes;
    public GameObject player;

    [Header("UI")]
    public GameObject menu;
    public GameObject endScreen;

    public List<Transform> spawnpointsA;
    public List<Transform> spawnpointsB;

    public List<GameObject> teamA = new List<GameObject>();
    public BlackBoard blackBoardA = new BlackBoard();

    public List<GameObject> teamB = new List<GameObject>();
    public BlackBoard blackBoardB = new BlackBoard();

    private GameObject playerInstance;
    private bool gameEnded = false;

    void Awake()
    {
        Instance = this;
    }

    void Start()
    {
        blackBoardA = new BlackBoard();
        blackBoardB = new BlackBoard();

        int teamACount = Mathf.Min(
            Mathf.Max(0, tankTypes.Count - 1),
            Mathf.Max(0, spawnpointsA.Count - 1)
        );

        for (int i = 0; i < teamACount; i++)
        {
            SpawnTank(
                tankTypes[i],
                spawnpointsA[i],
                teamA,
                blackBoardA,
                0
            );
        }

        if (player != null && spawnpointsA.Count > 0)
        {
            Transform spawn = spawnpointsA[spawnpointsA.Count - 1];

            if (spawn != null)
            {
                playerInstance = Instantiate(
                    player,
                    spawn.position,
                    spawn.rotation
                );

                teamA.Add(playerInstance);

                AgentMovement playerMovement =
                    playerInstance.GetComponent<AgentMovement>();

                if (playerMovement != null)
                {
                    playerMovement.team = 0;
                }

                MultiAgent ma =
                    playerInstance.GetComponent<MultiAgent>();

                if (ma != null)
                {
                    ma.board = blackBoardA;
                }


                PlayerMovement plMovement = playerInstance.GetComponent<PlayerMovement>();

                if (plMovement != null)
                {
                    plMovement.menu = menu;
                }
            }
        }

        int teamBCount = Mathf.Min(
            tankTypes.Count,
            spawnpointsB.Count
        );

        for (int i = 0; i < teamBCount; i++)
        {
            SpawnTank(
                tankTypes[i],
                spawnpointsB[i],
                teamB,
                blackBoardB,
                1
            );
        }
    }

    void SpawnTank(
        GameObject tankType,
        Transform spawn,
        List<GameObject> team,
        BlackBoard board,
        int teamID)
    {
        if (tankType == null || spawn == null)
        {
            return;
        }

        GameObject tank = Instantiate(
            tankType,
            spawn.position,
            spawn.rotation
        );

        team.Add(tank);

        AgentMovement movement =
            tank.GetComponent<AgentMovement>();

        if (movement != null)
        {
            movement.team = teamID;
            movement.state.team = teamID;
        }

        MultiAgent ma = tank.GetComponent<MultiAgent>();

        if (ma != null)
        {
            ma.board = board;
        }
    }

    void Update()
    {
        if (gameEnded) return;

        if (teamA.Count == 0 || teamB.Count == 0)
        {
            if (teamA.Count <= teamB.Count)
            {
                EndGame(false);
            }
            else if (teamA.Count > teamB.Count)
            {
                EndGame(true);
            }
        }

        
    }

    public bool AreTeammates(GameObject first, GameObject second)
    {
        if (first == null || second == null)
        {
            return false;
        }

        first = first.transform.root.gameObject;
        second = second.transform.root.gameObject;

        bool bothTeamA =
            teamA.Contains(first) && teamA.Contains(second);

        bool bothTeamB =
            teamB.Contains(first) && teamB.Contains(second);

        return bothTeamA || bothTeamB;
    }

    public void RemoveTank(GameObject tank)
    {
        if (tank == null) return;

        teamA.Remove(tank);
        teamB.Remove(tank);

        if (tank == playerInstance)
        {
            EndGame(false);
            return;
        }

        if (teamA.Count == 0 || teamB.Count == 0)
        {
            if (teamA.Count <= teamB.Count)
            {
                EndGame(false);
            }
            else if (teamA.Count > teamB.Count)
            {
                EndGame(true);
            }
        }
    }

    public void PlayerDied()
    {
        if (playerInstance != null)
        {
            teamA.Remove(playerInstance);
            playerInstance = null;
        }

        EndGame(false);
    }

    public void EndGame(bool isWin)
    {
        if (gameEnded) return;

        gameEnded = true;

        TextMeshProUGUI panelText = endScreen.GetComponentInChildren<TextMeshProUGUI>();

        if (panelText != null)
        {
            if (isWin)
            {
                panelText.text = "TONK is Win!!11!1!";
            } else
            {
                panelText.text = "TONK is Lose :(((";
            }
        }

        if (!endScreen.activeSelf)
        {
            endScreen.SetActive(true);
        }

        Time.timeScale = 0f;
    }

    void OnDestroy()
    {
        if (Instance == this)
        {
            Instance = null;
        }
    }
}
