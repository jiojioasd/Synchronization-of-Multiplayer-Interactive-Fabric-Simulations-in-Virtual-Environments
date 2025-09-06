using UnityEngine;

namespace Casms.Scenegraphbus
{
    //============================
    // Unique Identifier definition
    //============================
    // typedef long UUID;  // 64 bit 
    //============================

    //============================
    // UUID handling class
    //============================
    public class SGBUUIDGenerator
    {
        //============================
        // Constants
        //============================
        public const long INVALID_UUID = -1;
        //============================

        //============================
        // Generators
        //============================
        public static long GenerateUUID()  // Alternative name for get()
        {
            return SGBUUIDGenerator.get();
        }
        public static long get()
        {
            return (header << 48) | counter++;
        }
        //============================

        private static long counter = 0;
        private static long header = (int)(Random.value * 65535f);
    }
}
