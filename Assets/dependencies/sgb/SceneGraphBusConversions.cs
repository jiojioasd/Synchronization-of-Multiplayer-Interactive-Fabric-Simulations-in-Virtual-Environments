using UnityEngine;

namespace Casms.Scenegraphbus
{
    class Conversions
    {
        public static UnityEngine.Vector3 SceneGraphBus2Unity(Casms.Scenegraphbus.Vector3 src)
        {
            return new UnityEngine.Vector3((float)src.X, (float)src.Y, (float)src.Z);
        }

        public static UnityEngine.Vector3[] SceneGraphBus2Unity(Casms.Scenegraphbus.Vector3[] src)
        {
            UnityEngine.Vector3[] dest = new UnityEngine.Vector3[src.Length];
            for (int N = 0; N < src.Length; N++)
            {
                dest[N] = SceneGraphBus2Unity(src[N]);
            }
            return dest;
        }

        public static Casms.Scenegraphbus.Vector3 Unity2SceneGraphBus(UnityEngine.Vector3 src)
        {
            Casms.Scenegraphbus.Vector3 v = new Vector3();
            v.X = src.x;
            v.Y = src.y;
            v.Z = src.z;
            return v;
        }

        public static Casms.Scenegraphbus.Vector4 Unity2SceneGraphBus(UnityEngine.Quaternion src)
        {
            Casms.Scenegraphbus.Vector4 v = new Vector4();
            v.X = src.x;
            v.Y = src.y;
            v.Z = src.z;
            v.W = src.w;
            return v;
        }

        public static Casms.Scenegraphbus.Vector3[] Unity2SceneGraphBus(UnityEngine.Vector3[] src)
        {
            Casms.Scenegraphbus.Vector3[] dest = new Casms.Scenegraphbus.Vector3[src.Length];
            for (int N=0; N<src.Length; N++)
            {
                dest[N] = Unity2SceneGraphBus(src[N]);
            }
            return dest;
        }

        public static UnityEngine.Vector3 SceneGraphBus2Unity_eulerrates(Casms.Scenegraphbus.Vector3 src)
        {
            return new UnityEngine.Vector3((float)src.X, (float)src.Y, (float)src.Z);
        }

        public static UnityEngine.Quaternion SceneGraphBus2Unity(Casms.Scenegraphbus.Vector4 src)
        {
            return new UnityEngine.Quaternion((float)src.X, (float)src.Y, (float)src.Z, (float)src.W);
        }     
    }
}