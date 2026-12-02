
using UnityEngine;

public class IdleFloat : MonoBehaviour
{
    public float floatSpeed = 1f;
    public float floatAmount = 0.15f;
    public float swayAmount = 0.05f;

    Vector3 startPosition;

    void Start()
    {
        startPosition = transform.position;
    }

    void Update()
    {
        float y = Mathf.Sin(Time.time * floatSpeed) * floatAmount;
        float x = Mathf.Cos(Time.time * floatSpeed * 0.5f) * swayAmount;

        transform.position = startPosition + new Vector3(x, y, 0f);
    }
}
