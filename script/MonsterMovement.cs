using UnityEngine;

public class MonsterMovement : MonoBehaviour
{
    public Transform[] waypoints;
    public float speed = 5f;
    private int wavePointIndex = 0;
  
    // Update is called once per frame
    void Update()
    {
        Vector3 dir = waypoints[wavePointIndex].position - transform.position;
        transform.Translate(dir.normalized * speed * Time.deltaTime, Space.World);

        if (Vector3.Distance(transform.position, waypoints[wavePointIndex].position)<=0.2f)
        {
            getNextWaypoint();
        }
    }

    void getNextWaypoint()
    {
        if(wavePointIndex>=waypoints.Length-1)
        {
            Destroy(gameObject);//목적지 도착삭제
            return;
        }
        wavePointIndex++;
    }
}
