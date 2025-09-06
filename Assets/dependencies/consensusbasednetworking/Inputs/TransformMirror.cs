using System.Collections;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

public class TransformMirror : MonoBehaviour
{
    public Transform mirror;
    public float k = 100;

    public float influence;

    public bool active = true;

    private Rigidbody body;

    private void Awake()
    {
        body = GetComponent<Rigidbody>();
    }

    // Start is called before the first frame update
    void Start()
    {
        
    }

    // Update is called once per frame
    void Update()
    {
        
    }

    private void FixedUpdate()
    {
        if (active)
        {
            var d = body.position - mirror.position;
            body.AddForce(d * -k);
        }
    }

    private void OnDrawGizmos()
    {
        if (active)
        {
            var body = GetComponent<Rigidbody>();
            Gizmos.color = Color.red;
            Gizmos.DrawLine(body.position, mirror.position);

            var d = body.position - mirror.position;

            Handles.BeginGUI();
            try
            {
                var mp = Vector3.Lerp(body.position, mirror.position, 0.5f);
                GUIStyle style = new GUIStyle();
                style.normal.textColor = Color.red + Color.white * 0.25f; // slightly off to show against line
                Handles.Label(mp, d.magnitude.ToString(), style);
            }
            finally
            {
                Handles.EndGUI();
            }
        }
    }
}
