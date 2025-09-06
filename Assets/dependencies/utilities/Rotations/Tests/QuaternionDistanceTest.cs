using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class QuaternionDistanceTest : MonoBehaviour
{
    public Transform a;
    public Transform b;

    public float distance;

    // Start is called before the first frame update
    void Start()
    {
        
    }

    // Update is called once per frame
    void Update()
    {
        distance = Mathf.Rad2Deg * Quaternions.Distance(a.rotation, b.rotation);   
    }
}
