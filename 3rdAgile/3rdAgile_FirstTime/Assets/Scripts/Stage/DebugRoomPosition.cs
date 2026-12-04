using UnityEngine;

public class DebugRoomPosition : MonoBehaviour
{
    private void Start()
    {
        Debug.Log($"Room Position : {transform.position}");
    }
}
