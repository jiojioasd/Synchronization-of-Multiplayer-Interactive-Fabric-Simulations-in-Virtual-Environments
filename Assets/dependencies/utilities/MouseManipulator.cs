using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class MouseManipulator : MonoBehaviour
{
    private GameObject gripped;
    private float originalInfluence;
    private Vector3 lastMousePosition;
    private Vector3 mouseDelta;

    public float sensitivity = 1f;

    // Start is called before the first frame update
    void Start()
    {
        lastMousePosition = Input.mousePosition;
        mouseDelta = Vector3.zero;
    }

    // Update is called once per frame
    void Update()
    {
        mouseDelta = Input.mousePosition - lastMousePosition;
        lastMousePosition = Input.mousePosition;

        if (Input.GetMouseButtonDown(0))
        {
            RaycastHit result;
            if (Physics.Raycast(Camera.main.ScreenPointToRay(Input.mousePosition), out result))
            {
                if (result.collider.gameObject.GetComponent<Rigidbody>())
                {
                    gripped = result.collider.gameObject;
                    originalInfluence = gripped.GetComponent<Casms.ConsensusBasedNetworking.ConsensusBasedConstraintsHandler>().remoteInfluence;
                }
            }
        }
        else
        {
            if (Input.GetMouseButton(0))
            {
                if (gripped != null)
                {
                    gripped.transform.position += Camera.main.transform.right * mouseDelta.x * sensitivity;
                    gripped.transform.position += Vector3.Lerp(Camera.main.transform.forward, Vector3.up, 0.5f) * mouseDelta.y * sensitivity;

                    gripped.GetComponent<Casms.ConsensusBasedNetworking.ConsensusBasedConstraintsHandler>().remoteInfluence = 1000f;
                    gripped.GetComponent<Casms.ConsensusBasedNetworking.ConsensusBasedSolver>().localInfluence = 1000f;
                }
            }
            else
            {
                if (gripped != null)
                {
                    gripped.GetComponent<Casms.ConsensusBasedNetworking.ConsensusBasedConstraintsHandler>().remoteInfluence = originalInfluence;
                    gripped.GetComponent<Casms.ConsensusBasedNetworking.ConsensusBasedConstraintsHandler>().remoteInfluence = 1f;
                }
                gripped = null;
            }
        }
    }

    private void FixedUpdate()
    {

    }
}
