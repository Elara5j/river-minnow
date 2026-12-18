using UnityEngine;

/// <summary>鱼群整体巡游：围绕一个中心缓慢绕圈，鱼自身再做摆尾。</summary>
public class SchoolWander : MonoBehaviour
{
    public Vector3 center;
    public float radius = 5f;
    public float speed = 0.28f;
    public float verticalBob = 0.6f;
    float phase;

    void Start()
    {
        if (center == Vector3.zero) center = transform.position;
        phase = Random.value * 10f;
    }

    void Update()
    {
        float t = Time.time * speed + phase;
        float x = center.x + Mathf.Sin(t) * radius;
        float z = center.z + Mathf.Cos(t * 0.85f) * radius * 1.4f;
        float y = center.y + Mathf.Sin(t * 1.7f) * verticalBob;
        transform.position = new Vector3(x, y, z);
        Vector3 dir = new Vector3(Mathf.Cos(t), 0f, -Mathf.Sin(t * 0.85f) * 1.4f);
        if (dir.sqrMagnitude > 0.01f)
            transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(dir.normalized, Vector3.up), Time.deltaTime * 2f);
    }
}
