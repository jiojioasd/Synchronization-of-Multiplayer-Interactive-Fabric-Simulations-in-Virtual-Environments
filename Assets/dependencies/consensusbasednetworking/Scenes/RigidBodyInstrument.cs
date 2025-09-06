using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;

public class RigidBodyInstrument : MonoBehaviour
{
    public string directory;
    private new Rigidbody rigidbody;

    public bool record;

    public struct Frame
    {
        public float time;
        public float deltaTime;
        public int frame;
        public Vector3 position;
        public Vector3 velocity;
        public Vector3 impulse;
        public string type;

        public override string ToString()
        {
            return string.Format(
                "{0},{1},{2},{3},{4},{5},{6},{7},{8},{9},{10},{11},{12}",
                time,
                deltaTime,
                frame,
                type,
                position.x,
                position.y,
                position.z,
                velocity.x,
                velocity.y,
                velocity.z, 
                impulse.x,
                impulse.y,
                impulse.z);
        }

        public static string Header()
        {
            return string.Format(
                 "{0},{1},{2},{3},{4},{5},{6},{7},{8},{9},{10},{11},{12}",
                "Time",
                "DeltaTime",
                "Frame",
                "Type",
                "px",
                "py",
                "pz",
                "vx",
                "vy",
                "vz", 
                "ix",
                "iy",
                "iz");
        }
    }

    private List<Frame> frames;

    private void Awake()
    {
        frames = new List<Frame>();
        rigidbody = GetComponent<Rigidbody>();
    }

    // Start is called before the first frame update
    void Start()
    {
        
    }

    private void FixedUpdate()
    {
        frames.Add(new Frame()
        {
            time = Time.fixedTime,
            deltaTime = Time.deltaTime,
            frame = Time.frameCount,
            position = rigidbody.position,
            velocity = rigidbody.linearVelocity,
            impulse = Vector3.zero,
            type = "FixedUpdate"
        });
    }

    private void Update()
    {
        frames.Add(new Frame()
        {
            time = Time.fixedTime,
            deltaTime = Time.deltaTime,
            frame = Time.frameCount,
            position = rigidbody.position,
            velocity = rigidbody.linearVelocity,
            impulse = Vector3.zero,
            type = "Update"
        });

    }

    private void OnCollisionEnter(Collision collision)
    {
        frames.Add(new Frame()
        {
            time = Time.fixedTime,
            deltaTime = Time.deltaTime,
            frame = Time.frameCount,
            position = rigidbody.position,
            velocity = rigidbody.linearVelocity,
            impulse = collision.impulse,
            type = "Collision"
        });
    }

    private void OnCollisionStay(Collision collision)
    {
        frames.Add(new Frame()
        {
            time = Time.fixedTime,
            deltaTime = Time.deltaTime,
            frame = Time.frameCount,
            position = rigidbody.position,
            velocity = rigidbody.linearVelocity,
            impulse = collision.impulse,
            type = "Collision"
        });
    }

    private void OnCollisionExit(Collision collision)
    {
        frames.Add(new Frame()
        {
            time = Time.fixedTime,
            deltaTime = Time.deltaTime,
            frame = Time.frameCount,
            position = rigidbody.position,
            velocity = rigidbody.linearVelocity,
            impulse = collision.impulse,
            type = "Collision"
        });
    }

    private void OnDestroy()
    {
        if (record)
        {
            Directory.CreateDirectory(directory);

            using (StreamWriter writer = new StreamWriter(directory + "fixed.csv"))
            {
                writer.WriteLine(Frame.Header());
                foreach (var item in frames.Where(f => f.type == "FixedUpdate"))
                {
                    writer.WriteLine(item);
                }
            }

            using (StreamWriter writer = new StreamWriter(directory + "update.csv"))
            {
                writer.WriteLine(Frame.Header());
                foreach (var item in frames.Where(f => f.type == "Update"))
                {
                    writer.WriteLine(item);
                }
            }

            using (StreamWriter writer = new StreamWriter(directory + "collision.csv"))
            {
                writer.WriteLine(Frame.Header());
                foreach (var item in frames.Where(f => f.type == "Collision"))
                {
                    writer.WriteLine(item);
                }
            }
        }
    }
}
