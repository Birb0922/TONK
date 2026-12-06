using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UIElements;

public class PlayerMovement : MonoBehaviour, IDamageable
{
    public int health = 100;
    public float moveSpeed = 5f;
    public float rotationSpeed = 180f;
    public float firerate;
    public float tbs;
    public float bulletspeed = 1f;

    public Rigidbody2D rb;
    public GameObject spinny;
    public GameObject bulletfab;
    public Transform firingpoint;
    public BoxCollider2D hitbox;
    private Camera mainCamera;
    public GameObject menu;

    private Vector2 moveInput;
    private Vector2 turnInput;
    private Vector2 rotateInput;
    private Vector2 direction;
    private bool isDead = false;
    private bool menuUp = false;


    void shoot()
    {
        GameObject bullet = Instantiate(bulletfab, firingpoint.position, spinny.transform.rotation);
        Rigidbody2D brb = bullet.GetComponent<Rigidbody2D>();
        brb.linearVelocity = direction.normalized * bulletspeed;
    }

    public void OnHit(int damage)
    {
        if (isDead) return;

        health -= damage;

        if (health <= 0)
        {
            GameManager.Instance.PlayerDied();

            isDead = true;

            moveInput = Vector2.zero;
            turnInput = Vector2.zero;

            rb.linearVelocity = Vector2.zero;
            rb.angularVelocity = 0f;

            rb.simulated = false;

            hitbox.enabled = false;
        }
    }

    void Start()
    {
        menu.SetActive(false);
        mainCamera = Camera.main;
    }

    void Update()
    {
        if (InputSystem.actions["Shoot"].WasPressedThisFrame() && firerate <= 0 && !isDead)
        {
            shoot();
            firerate = tbs;
        }
        if (InputSystem.actions["Cancel"].WasPressedThisFrame())
        {
            menuUp = !menuUp;

            if (menuUp){
                menu.SetActive(true);
                Time.timeScale = 0f;
            }
            else if (!menuUp)
            {
                menu.SetActive(false);
                Time.timeScale = 1f;
            }
        }

        moveInput = InputSystem.actions["Move"].ReadValue<Vector2>();
        turnInput = InputSystem.actions["Turn"].ReadValue<Vector2>();
        rotateInput = mainCamera.ScreenToWorldPoint(InputSystem.actions["Look"].ReadValue<Vector2>());

        direction = new Vector2(
            rotateInput.x - transform.position.x,
            rotateInput.y - transform.position.y
        );

        if (firerate > 0)
        {
            firerate -= Time.deltaTime;
        }
    }

    void FixedUpdate()
    {
        if (isDead) return;

        float rot = -turnInput.x * rotationSpeed * Time.fixedDeltaTime;
        rb.MoveRotation(rb.rotation + rot);

        Vector2 moveVector = transform.up * moveInput.y * moveSpeed;
        rb.MovePosition(rb.position + moveVector * Time.fixedDeltaTime);

        float angle = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg;
        spinny.transform.rotation = Quaternion.Euler(0, 0, angle - 90f);
    }
}