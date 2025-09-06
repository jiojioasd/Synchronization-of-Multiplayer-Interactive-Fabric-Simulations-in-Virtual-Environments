using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class HapticToolGizmo : MonoBehaviour
{
    // Start is called before the first frame update
    void Start()
    {
        
    }

    // Update is called once per frame
    void Update()
    {
        
    }

    private void OnDrawGizmos()
    {
        Gizmos.color = Color.blue;
        Gizmos.matrix = Matrix4x4.identity;
        Gizmos.DrawSphere(transform.position, 0.1f);
    }
}
