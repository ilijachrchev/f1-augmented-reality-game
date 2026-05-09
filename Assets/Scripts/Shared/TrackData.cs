using UnityEngine;
using System.Collections.Generic;

[System.Serializable]
public class TrackData
{
    public List<Vector3> waypoints;
    public float trackLength;
    public Vector3 startLine;
    public Transform trackRoot;
}
