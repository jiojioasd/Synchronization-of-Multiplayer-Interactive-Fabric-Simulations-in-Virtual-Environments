using UnityEngine;


[RequireComponent(typeof(UnityEngine.XR.Interaction.Toolkit.Interactables.XRGrabInteractable))]
public class AnchorCubeUpdater : MonoBehaviour
{
    [Tooltip("将场景中的布料对象拖拽到这里")]
    public fabrics clothSimulation;

    [Tooltip("这个锚点在 fabrics 脚本的 anchorPoints 数组中的索引 (0-8)")]
    public int anchorIndex;

    private int vertexIndexToTrack = -1;
    private UnityEngine.XR.Interaction.Toolkit.Interactables.XRGrabInteractable grabInteractable;
    private Transform myTransform;
    private bool wasGrabbedLastFrame = false;

    void Start()
    {
        grabInteractable = GetComponent<UnityEngine.XR.Interaction.Toolkit.Interactables.XRGrabInteractable>();
        myTransform = transform;


        if (clothSimulation == null)
        {
            //Debug.LogError("请为 " + gameObject.name + " 指定布料（fabrics）对象！");
            return;
        }
        
        vertexIndexToTrack = clothSimulation.GetAnchorVertexIndex(anchorIndex);
        
 
        //Debug.Log(gameObject.name + " | Step 2: The Vertex Index I received from fabrics.cs is: " + vertexIndexToTrack);
        
        if (vertexIndexToTrack == -1)
        {
            //Debug.LogError("为 " + gameObject.name + " 获取顶点索引失败！请检查 anchorIndex 设置是否正确。");
        }
    }
    
    void Update()
    {
        if (grabInteractable.isSelected != wasGrabbedLastFrame)
        {
            clothSimulation.SetAnchorGrabState(anchorIndex, grabInteractable.isSelected);
            wasGrabbedLastFrame = grabInteractable.isSelected;
        }
    }

    void LateUpdate()
    {
        if (clothSimulation == null || vertexIndexToTrack == -1) return;

        if (!grabInteractable.isSelected)
        {
            Vector3 targetPosition = clothSimulation.GetVertexPosition(vertexIndexToTrack);
            myTransform.position = targetPosition;

       
        }
    }
}