using System.Collections.Generic;
using UnityEngine;

//All the behaviors the security guards will use
public enum CoordinationMode
{
    Routine,
    Flanking,
    Investigation
}

//Information about an agents sighting of the player
public class PlayerSightings
{
    public Vector3 pos;
    public float timeSeen;

    public PlayerSightings(Vector3 playerPos, float time)
    {
        pos = playerPos; 
        timeSeen = time;
    }
}

public class SharedBlackboard
{
    public Vector3 lastKnownPlayerPos;
    public float lastSeenTime;
    public bool hasPlayerCurrentPos = false;

    public bool alertState = false;
    public CoordinationMode coordinationMode = CoordinationMode.Routine;
    
    //All active sightings of the player
    public Dictionary<int, PlayerSightings> ActiveSightings = new Dictionary<int, PlayerSightings>();
    //All position assignments of the guards
    public Dictionary<int, Vector3> GuardAssignments = new Dictionary<int, Vector3>();
    //Position assignments reserved so there are no duplicate positions assigned
    public Dictionary<int, Vector3> ReservedPositions = new Dictionary<int, Vector3>();
    //All current positions of the guards
    public Dictionary<int, Vector3> GuardPositions = new Dictionary<int, Vector3>();

    //Reports any sightings of the player with their location
    public void ReportPlayerSighting(int observerId, Vector3 playerPos)
    {
        lastKnownPlayerPos = playerPos;
        lastSeenTime = Time.time;
        hasPlayerCurrentPos = true;

        ActiveSightings[observerId] = new PlayerSightings(playerPos, Time.time);
    }

    //Clear active sightings when they become obsolete
    public void RemoveActivePlayerSighting(int observerId)
    {
        ActiveSightings.Remove(observerId);
    }

    //Assigns the position of a specific guard
    public void AssignGuardPos(int guardId, Vector3 pos)
    {
        GuardAssignments[guardId] = pos;
    }

    //Gets the destination that the guard is heading to
    public bool GetGuardDestination(int guardId, out Vector3 pos)
    {
        return GuardAssignments.TryGetValue(guardId, out pos);
    }

    //Reserves the position of the guard to prevent duplicates
    public void ReserveGuardPosition(int guardId, Vector3 pos)
    {
        ReservedPositions[guardId] = pos;
    }

    //Release the position of the guard from the list to help prevent issues when assigning positions
    public void ReleaseGuardPosition(int guardId)
    {
        ReservedPositions.Remove(guardId);
    }

    //Updates the current guard's position
    public void UpdateGuardPos(int guardId, Vector3 pos)
    {
        GuardPositions[guardId] = pos;
    }

    //Makes sure that a specific position isn't already reserved
    public bool IsPosAlreadyReserved(Vector3 pos, float minDistance)
    {

        foreach (Vector3 guardPos in ReservedPositions.Values)
        {
            if(Vector3.Distance(pos, guardPos) < minDistance)
            {
                return true;
            }
        }

        return false;
    }
}
