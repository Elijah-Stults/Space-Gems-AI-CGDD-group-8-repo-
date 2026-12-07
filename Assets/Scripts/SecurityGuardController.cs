using System.Threading;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;

public class SecurityGuardController : MonoBehaviour
{
    public bool isAlerted;
    public GameObject player;
    public NavMeshAgent agent;
    public bool playerInArea;

    public float viewDist = 10f;
    public float viewAngle = 90f;
    public float eyeHeight = 1.5f;
    public bool playerInSight = false;

    public SecurityManagerController securityManager;
    public int guardId;

    public GuardModes currentGuardMode;
    private GuardModes previousGuardMode;

    public Vector3 playerAlertPos;

    private float posTimer = 0;
    private float playerSightLostTimer = 0f;
    private float playerSightLostDelay = 1f;

    public Transform[] patrolPoints;
    private int currentPIndex = 0;
    private bool patrolDestSet = false;
    private bool isAttacking = false;
    private bool searchPointReached = false;

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        isAlerted = false;
        playerInArea = false;
        currentGuardMode = GuardModes.Routine;
        agent.stoppingDistance = 0f;
        agent.radius = 0.1f;
        agent.autoBraking = true;
    }



    // Update is called once per frame
    void Update()
    {
        if (securityManager == null || securityManager.blackboard == null)
        {
            return;
        }

        CheckFOVForPlayer();

        posTimer += Time.deltaTime;
        
        //Reports guard positions to security manager after a set time
        if (posTimer >= 0.5f)
        {
            securityManager.ReportGuardPosition(guardId, transform.position);

            posTimer = 0;
        }

        //gives a grace period to the guards before they switch back to investigation
        if(playerInSight)
        {
            playerSightLostTimer = 0f;
            currentGuardMode = GuardModes.Pursuit;
        }
        //changes the guards mode accordingly
        else if(currentGuardMode == GuardModes.Pursuit && playerSightLostTimer < playerSightLostDelay)
        {
            playerSightLostTimer += Time.deltaTime;
        } else if (securityManager.blackboard.coordinationMode == CoordinationMode.Flanking)
        {
            currentGuardMode = GuardModes.Flanking;
        } else if (securityManager.blackboard.coordinationMode == CoordinationMode.Investigation)
        {
            currentGuardMode = GuardModes.Investigation;
        } else
        {
            currentGuardMode = GuardModes.Routine;
        }

        if (currentGuardMode == GuardModes.Investigation && previousGuardMode != GuardModes.Investigation)
        {
            searchPointReached = false;
        }

        previousGuardMode = currentGuardMode;

        switch (currentGuardMode)
        {
            case GuardModes.Routine:
                Routine();
                break;
            case GuardModes.Flanking:
                FlankPlayer();
                break;
            case GuardModes.Investigation:
                chasePlayerLastKnownPos();
                break;
            case GuardModes.Pursuit:
                chasePlayerInSight();
                break;
        }
    }

    //Checks the guard's FOV for sight of the player
    void CheckFOVForPlayer()
    {
        playerInSight = false;

        Vector3 eyePos = transform.position + Vector3.up * eyeHeight;
        Vector3 dirToPlayer = player.transform.position - eyePos;

        float distToPlayer = dirToPlayer.magnitude;
        float angleToPlayer = Vector3.Angle(transform.forward, dirToPlayer);

        if (distToPlayer <= viewDist && angleToPlayer <= viewAngle / 2f)
        {
            RaycastHit hit;

            if (Physics.Raycast(eyePos, dirToPlayer.normalized, out hit, viewDist))
            {
                if (hit.collider.CompareTag("Player"))
                {
                    playerInSight = true;
                    playerInArea = true;

                    Debug.Log("Guard " + guardId + " detected player");
                }
            }
        }

        if (!playerInSight)
        {
            playerInArea = false;
        }
    }

    //enum for the different guard behaviors
    public enum GuardModes
    {
        Routine,
        Flanking,
        Investigation,
        Pursuit
    }

    //Has the guard follow along a given patrol route using waypoints
    void Routine()
    {
        if (patrolPoints.Length == 0)
        {
            return;
        }

        agent.isStopped = false;

        if(!patrolDestSet)
        {
            agent.SetDestination(patrolPoints[currentPIndex].position);
            patrolDestSet = true;
            return;
        }

        Transform patrolTargetPoint = patrolPoints[currentPIndex];

        if (!agent.pathPending && agent.remainingDistance <= 1f)
        {
            currentPIndex++;

            if (currentPIndex >= patrolPoints.Length)
            {
                currentPIndex = 0;
            }

            patrolTargetPoint = patrolPoints[currentPIndex];
        }

        agent.SetDestination(patrolTargetPoint.position);
    }

    //if the player is spotted the guard will chase the player
    void chasePlayerInSight()
    {
        if (!playerInSight || isAttacking)
        {
            return;
        }

        agent.isStopped = false;
        agent.SetDestination(player.transform.position);
    }

    //The guard will go to the last known position of the player given by the security camera alert
    void chasePlayerLastKnownPos()
    {
        if (searchPointReached)
        {
            return;
        }

        Vector3 assignedPos;

        if (securityManager.blackboard.GetGuardDestination(guardId, out assignedPos))
        {
            agent.SetDestination(assignedPos);

            float distToSearchPos = Vector3.Distance(transform.position, assignedPos);

            if (distToSearchPos <= 2f && ! searchPointReached)
            {
                searchPointReached = true;
                agent.isStopped = true;

                //Once the guard reaches the position they will look towards the center so that they can spot the player better 
                Vector3 center = Vector3.zero;

                foreach (Vector3 pos in securityManager.blackboard.GuardAssignments.Values)
                {
                    center += pos;
                }

                center /= securityManager.blackboard.GuardAssignments.Count;
                Vector3 lookDirection = center - transform.position;

                lookDirection.y = 0;

                if (lookDirection != Vector3.zero)
                {
                    transform.rotation = Quaternion.LookRotation(lookDirection);
                }

                securityManager.SearchPointReached(guardId);
            }
        }
        securityManager.TaskFailed(guardId);
    }

    //Assigns a position for the guard to flank the player
    void FlankPlayer() {
        if (isAttacking)
        {
            return;
        }

        Vector3 assignedPos;

        if(securityManager.blackboard.GetGuardDestination(guardId, out assignedPos))
        {
            agent.isStopped = false;
            agent.SetDestination(assignedPos);
        }


    }

    //when the player is spotted and caught it transfers to the game over scene
    void attackPlayer()
    {
        Debug.Log("guard is attacking");
        SceneManager.LoadScene("GameOverScene");
    }

    public void OnTriggerEnter(Collider other)
    {
        if(other.CompareTag("Player"))
        {
            attackPlayer();
        }
    }
}
