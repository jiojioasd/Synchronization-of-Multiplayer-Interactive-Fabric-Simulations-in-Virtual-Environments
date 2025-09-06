using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class PhysXMoveTest : MonoBehaviour
{
    public bool Move;
    public Transform Target;

    private new Rigidbody rigidbody;

    private void Awake()
    {
        rigidbody = GetComponent<Rigidbody>();
    }

    // Start is called before the first frame update
    void Start()
    {
        
    }

    // Update is called once per frame
    void Update()
    {
        
    }

    private Vector3? V;
    private Vector3 velocityBeforeAdjustment;
    private Vector3 previousVelocity;
    private Vector3 impulse;

    private void FixedUpdate()
    {
        if(V.HasValue)
        {
            if (impulse.magnitude > 0)
            {
                // if there has been a collision, then depending on the elasticity, some of the corrective impulse energy will have been dissipated, while
                // some may have been redirected.
                // The term below clamps the new velocity and therefore momentum. This does not include perfectly valid accelerations, therefore, it is an
                // approximation only.
                rigidbody.linearVelocity = rigidbody.linearVelocity.normalized * Mathf.Clamp(rigidbody.linearVelocity.magnitude, 0f, velocityBeforeAdjustment.magnitude);

                // todo: if another body hits this, it can add energy, so we must detect this in the collision responses (using the relative velocity term)
            }
            else
            {
                // if there has been no collision, then all the corrective impulse energy will remain in the system, so remove it
                rigidbody.linearVelocity -= V.Value;
            }

            V = null;
        }

        velocityBeforeAdjustment = rigidbody.linearVelocity;

        if (Move)
        {
            /*
            var expectedPosition = rigidbody.position + (rigidbody.velocity * Time.fixedDeltaTime); // expected position after the integration
            var positionDifference = Target.position - expectedPosition;
            var correctiveVelocity = positionDifference / Time.fixedDeltaTime;
            V = correctiveVelocity;
            rigidbody.velocity += correctiveVelocity;
            */

            rigidbody.MovePosition(Target.position);
            rigidbody.linearVelocity = Vector3.down * 10f;

            Move = false;
        }

        previousVelocity = rigidbody.linearVelocity;

        impulse = Vector3.zero;

        Debug.Log(rigidbody.linearVelocity);
    }

    private void OnCollisionEnter(Collision collision)
    {
        impulse += collision.impulse;
    }

    private void OnCollisionStay(Collision collision)
    {
        impulse += collision.impulse;
    }

    private void OnCollisionExit(Collision collision)
    {
        impulse += collision.impulse;
    }
}
