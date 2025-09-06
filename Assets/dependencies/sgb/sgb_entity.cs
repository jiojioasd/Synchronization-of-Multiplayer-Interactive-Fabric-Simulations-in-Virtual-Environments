

namespace Casms.Scenegraphbus
{
    public interface IUpdateMessageHandler
    {
        /// <summary>
        /// Processes the Update Message. 
        /// The object can assume that the message is correctly addressed to it, and infer from that what sub-type the message is, but no more.
        /// </summary>
        void ProcessMessage(UpdateEntity msg, long from, long msg_id);
      
    }
    public interface IClothMessageHandler
    {
        void ProcessMessage(ClothStateUpdate msg, long from, long msg_id);
    }


    /// <summary>
    /// Interface for an entity on the scene graph bus. An entity is an object that can receive messages based on its ID.
    /// </summary>
    public interface ISGBEntity : IUpdateMessageHandler,IClothMessageHandler
    {
        /// <summary>
        /// The globally-unique ID that identifies the object on the SGB
        /// </summary>
        long ID { get; set; }
    }
}
