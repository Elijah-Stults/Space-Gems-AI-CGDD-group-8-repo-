using System.Collections.Generic;
using System.IO;
using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.AI;

public class SecurityManagerController : MonoBehaviour
{
    public SharedBlackboard blackboard;

    public Vector3 playerLastKnownPos;
    public float lastSeenTime;
    private bool isFlankAssigned = false;
    private bool isSearchAssigned = false;

    private Vector3 lastFlankPlayerPosition;
    private bool hasFlankFormation = false;

    public List<SecurityGuardController> securityGuards = new List<SecurityGuardController>();

    private void Awake()
    {
        blackboard = new SharedBlackboard();
    }
    public void PlayerSpotted(Vector3 playerAlertPos, int observerId)
    {
        //true if there is a new sighting of the player by the camera
        bool newCameraSighting = !blackboard.ActiveSightings.ContainsKey(observerId);

        blackboard.ReportPlayerSighting(observerId, playerAlertPos);

        blackboard.alertState = true;
        blackboard.coordinationMode = CoordinationMode.Flanking;

        //checks if the player has moved and is sighted again
        bool playerMoved = !hasFlankFormation || Vector3.Distance(lastFlankPlayerPosition, playerAlertPos) >= 2f;

        if (newCameraSighting || playerMoved)
        {
            AssignAllFlankPos();

            lastFlankPlayerPosition = playerAlertPos;
            hasFlankFormation = true;
        }
    }

    //checks if the guards have lost sight of the player
    public void PlayerLost(int observerId)
    {
        blackboard.RemoveActivePlayerSighting(observerId);

        if (blackboard.ActiveSightings.Count == 0)
        {
            blackboard.coordinationMode = CoordinationMode.Investigation;
            AssignAllInvestigationPos();
        }
    }

    //generates the route that the guard will move along
    public NavMeshPath generateGuardRoute(Vector3 routeStart, Vector3 routeEnd)
    {
        NavMeshPath guardPath = new NavMeshPath();

        NavMesh.CalculatePath(routeStart, routeEnd, NavMesh.AllAreas, guardPath);

        return guardPath;
    }

    //ensures that the routes of the guards don't overlap
    public bool CheckRouteOverlap(NavMeshPath newPath, int guardId)
    {
        foreach (int otherGuardId in blackboard.GuardAssignments.Keys)
        {
            if (otherGuardId == guardId)
            {
                continue;
            }

            Vector3 otherGuardStart = blackboard.GuardPositions[otherGuardId];
            Vector3 otherGuardEnd = blackboard.GuardAssignments[otherGuardId];

            NavMeshPath otherPath = generateGuardRoute(otherGuardStart, otherGuardEnd);

            foreach(Vector3 corner in newPath.corners)
            {
                foreach(Vector3 otherCorner in otherPath.corners)
                {
                    float dist = Vector3.Distance(corner, otherCorner);

                    if (dist < 2f)
                    {
                        return true;
                    }
                }
            }
        }

        return false;
    }

    //updates the positions of the guards
    public void ReportGuardPosition(int guardId, Vector3 pos)
    {
        blackboard.UpdateGuardPos(guardId, pos);
    }

    //makes sure there isnt already a position nearby that the guard is assigned to and assigns a new position
    public bool AssignFlankPos(int guardId, Vector3 newPos)
    {
        if (!blackboard.GuardPositions.ContainsKey(guardId))
        {
            Debug.Log("No position reported");
            return false;
        }

        if (blackboard.IsPosAlreadyReserved(newPos, 3f))
        {
            return false;
        }

        Vector3 guardStartPos = blackboard.GuardPositions[guardId];
        NavMeshPath guardPath = generateGuardRoute(guardStartPos, newPos);

        if (guardPath.status != NavMeshPathStatus.PathComplete)
        {
            Debug.Log("Guard cannot reach the position");
            return false;
        }

        if (CheckRouteOverlap(guardPath, guardId))
        {
            Debug.Log("Guard route overlaps with another guard");
            return false;
        }

        blackboard.ReleaseGuardPosition(guardId);

        blackboard.AssignGuardPos(guardId, newPos);
        blackboard.ReserveGuardPosition(guardId, newPos);

        return true;
    }

    //calculates the angles and directions at which the guards will flank the player's location
    public Vector3 CalcFlankPos(int guardId, int totalGuards)
    {
        Vector3 playerPos = blackboard.lastKnownPlayerPos;

        float angle = (360f / totalGuards) * guardId;

        float angleInRad = angle * Mathf.Deg2Rad;

        Vector3 dir = new Vector3(Mathf.Cos(angleInRad), 0, Mathf.Sin(angleInRad));

        Vector3 flankPos = playerPos + dir * 5f;

        return flankPos;
    }

    //assigns the calculated flanking positions to each guard
    public void AssignAllFlankPos()
    {
        int totalGuards = securityGuards.Count;

        if (totalGuards == 0)
        {
            return;
        }

        blackboard.ReservedPositions.Clear();
        blackboard.GuardAssignments.Clear();

        for (int i = 0; i < totalGuards; i++)
        {
            int guardId = securityGuards[i].guardId;

            isFlankAssigned = false;

            for (int attempt = 0; attempt < 10; attempt++)
            {
                float angle = (360f / totalGuards) * i + (attempt * 15f);

                Vector3 playerPos = blackboard.lastKnownPlayerPos;

                Vector3 dir = new Vector3(
                    Mathf.Cos(angle * Mathf.Deg2Rad),
                    0, 
                    Mathf.Sin(angle * Mathf.Deg2Rad)
                );

                Vector3 candidatePos = playerPos + dir * 5f;

                NavMeshHit hit;

                if (NavMesh.SamplePosition(candidatePos, out hit, 2f, NavMesh.AllAreas))
                {
                    if (AssignFlankPos(guardId, hit.position))
                    {
                        isFlankAssigned = true;
                        break;
                    }
                }
            }
        }
    }

    //assigns the positions for the guards to investigate at
    public void AssignAllInvestigationPos()
    {
        int totalGuards = securityGuards.Count;

        if(totalGuards == 0)
        {
            return;
        }

        for (int i = 0; i < totalGuards; i++)
        {
            int guardId = securityGuards[i].guardId;

            isSearchAssigned = false;

            for (int attempt = 0; attempt < 10; attempt++)
            {
                float angle = (360f / totalGuards) * i + (attempt * 15f);

                Vector3 playerPos = blackboard.lastKnownPlayerPos;

                Vector3 dir = new Vector3(
                    Mathf.Cos(angle * Mathf.Deg2Rad),
                    0,
                    Mathf.Sin(angle * Mathf.Deg2Rad)
                );

                Vector3 candidatePos = playerPos + dir * 7f;

                NavMeshHit hit;

                if (NavMesh.SamplePosition(candidatePos, out hit, 2f, NavMesh.AllAreas))
                {
                    if (AssignFlankPos(guardId, hit.position))
                    {
                        isSearchAssigned = true;
                        break;
                    }
                }
            }
        }
    }

    //Check if the guards reach the search position
    public void SearchPointReached(int guardId)
    {
        Debug.Log("Guard " + guardId + " reached its search point.");
        blackboard.ReleaseGuardPosition(guardId);
    }

    //Check if the guards reach the flanking position
    public void FlankPointReached(int guardId)
    {
        Debug.Log("Guard " + guardId + " reached its flank position.");
        blackboard.ReleaseGuardPosition(guardId);
    }

    //Check if the guards failed to get to their assigned position
    public void TaskFailed(int guardId)
    {
        if (!isFlankAssigned && !isSearchAssigned)
        {
            Debug.Log("Could not find an assigned pos for guard " + guardId);
        }
    }
}
