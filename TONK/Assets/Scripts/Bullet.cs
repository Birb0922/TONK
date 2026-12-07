using UnityEngine;

public class Bullet : MonoBehaviour
{
    public float lifeTime = 5f;
    public int damage = 10;

    public int team;

    private void OnCollisionEnter2D(Collision2D collision)
    {
        IDamageable damageable = collision.collider.GetComponent<IDamageable>();

        if (damageable != null)
        {
            AgentMovement agent = collision.collider.GetComponent<AgentMovement>();
            if (agent != null && team != 0 && agent.team != team)
            {
                damageable.OnHit(damage);
            }
            else
            {
                return; // Dont break a bullet if it hits a teammate
            }
        }

        Destroy(gameObject);
    }

    private void OnTriggerEnter2D(Collider2D collision)
    {
        IDamageable damageable = collision.gameObject.GetComponent<IDamageable>();

        if (damageable != null)
        {
            AgentMovement agent = collision.gameObject.GetComponent<AgentMovement>();
            if (agent != null && agent.team != team)
            {
                damageable.OnHit(damage);
            }
            else
            {
                return; // Dont break a bullet if it hits a teammate
            }
        }

        Destroy(gameObject);
    }
    // Update is called once per frame
    void Update()
    {
        lifeTime -= Time.deltaTime;

        if (lifeTime <= 0)
        {
            Destroy(gameObject);
        }
    }
}
