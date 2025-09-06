using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Casms.ConsensusBasedNetworking;

public class ConstraintsPropertiesController : MonoBehaviour
{
    public bool setStartingRemoteInfluence = true;
    public bool overrideRemoteInfluence = false;
    public float remoteInfluence = 1f;

    public AnimationCurve Falloff;
    public bool enableFalloff;

    private void Start()
    {
        if (setStartingRemoteInfluence)
        {
            foreach (var item in GetComponentsInChildren<ConsensusBasedConstraintsHandler>())
            {
                item.remoteInfluence = remoteInfluence;
            }
        }
    }


    private void Update()
    {
        if (overrideRemoteInfluence)
        {
            foreach (var item in GetComponentsInChildren<ConsensusBasedConstraintsHandler>())
            {
                item.remoteInfluence = remoteInfluence;
            }
        }
    }
}
