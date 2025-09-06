using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using System;

public enum RotationAveraging
{
    None,
    EVD,
    Geometric
}

public enum PhysXUpdateMethod
{
    MovePosition,
    Impulse
}

[Flags]
public enum DrawGizmos : int
{
    None = 0,
    Constraints = 1,
    Solved = 2
}

public class ConsensusBasedSettings : MonoBehaviour
{
    public bool UsePrediction = true;

    public float transmissionRate = 60f;

    public float positionSleep = 0.001f; // in m
    public float velocitySleep = 0.01f; // in m
    public float velocityDamping = 0.01f; // 0..1, applied only to reflected 
    public float rotationSleep = 0.1f; // in degrees

    public RotationAveraging rotationAveraging = RotationAveraging.EVD;

    public PhysXUpdateMethod updateMethod = PhysXUpdateMethod.MovePosition;

    public bool setVelocity = true;

    public DrawGizmos DrawGizmos;

    public float transmissionPeriod
    {
        get { return 1f / transmissionRate; }
    }

}
