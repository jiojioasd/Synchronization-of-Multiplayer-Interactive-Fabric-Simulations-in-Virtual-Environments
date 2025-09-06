using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Connects the haptic actuator to the specified object. This Component does not use the physics engine. Rather, the object transform is updated directly.
/// </summary>
public class HapticAttachment : MonoBehaviour
{
    public Transform attached;

    private HapticPlugin device;

    private void Awake()
    {
        device = GetComponentInParent<HapticPlugin>();
    }

    // Start is called before the first frame update
    void Start()
    {
        
    }

    // Update is called once per frame
    void Update()
    {
        if(attached)
        {
            // get the current position with which to set the objects transform
            //device.Anchor = attached.position;
            attached.position = transform.position;
        }
    }
}
