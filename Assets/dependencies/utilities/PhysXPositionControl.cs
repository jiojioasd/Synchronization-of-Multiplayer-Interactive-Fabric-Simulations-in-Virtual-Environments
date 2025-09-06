using System.Collections;
using System.Collections.Generic;
using System;
using UnityEngine;

public class PhysXPositionControl : MonoBehaviour
{
    public Vector3 position;

    private new Rigidbody rigidbody;

    private void Awake()
    {
        rigidbody = GetComponent<Rigidbody>();
        velocityCorrection = Vector3.zero;
    }

    // Start is called before the first frame update
    void Start()
    {
        
    }

    // Update is called once per frame
    void Update()
    {
        Debug.Log(Time.frameCount +  " Velocity In Update: " + rigidbody.linearVelocity);
    }

    [NonSerialized]
    public bool doFixedUpdate = false;

    Vector3 velocityCorrection;

    private void FixedUpdate()
    {
        if(velocityCorrection.magnitude > 0)
        {
            Debug.Log(Time.frameCount + " Velocity Before Correction: " + rigidbody.linearVelocity);

            rigidbody.linearVelocity -= Mathf.Clamp(Vector3.Dot(rigidbody.linearVelocity, velocityCorrection.normalized) / velocityCorrection.magnitude, 0, 1) * velocityCorrection;
            velocityCorrection = Vector3.zero;

            Debug.Log(Time.frameCount + " Velocity After Correction: " + rigidbody.linearVelocity);
        }

        if (doFixedUpdate)
        {
            //GetComponent<Rigidbody>().MovePosition(position);

            Debug.Log(Time.frameCount + " Velocity Before Addforce: " + rigidbody.linearVelocity);

            Vector3 dV = (position - rigidbody.position) / Time.fixedDeltaTime;
            rigidbody.AddForce(dV, ForceMode.VelocityChange);
            velocityCorrection += dV;

            Debug.Log(Time.frameCount + " Velocity After Addforce: " + rigidbody.linearVelocity);

            doFixedUpdate = false;
        }

    }



}
