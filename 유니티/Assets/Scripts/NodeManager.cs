using UnityEngine;
using UnityEngine.EventSystems;

public class NodeManager : MonoBehaviour
{
    /*void Update()
    {
        if (Input.GetMouseButtonDown(0))
        {
            if (EventSystem.current != null && EventSystem.current.IsPointerOverGameObject())
                return;

            Ray ray = Camera.main.ScreenPointToRay(Input.mousePosition);
            RaycastHit hit;

            if (Physics.Raycast(ray, out hit))
            {
                if (hit.transform.CompareTag("Node"))
                {
                    Node nodeScript = hit.transform.GetComponent<Node>();
                    if (nodeScript != null)
                    {
                        BuildManager.instance.SpawnSingleTurret(nodeScript);
                    }
                }
            }
        }
    }*/
}