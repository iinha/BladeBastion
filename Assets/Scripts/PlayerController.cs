using UnityEngine;

public class PlayerController : MonoBehaviour
{
    public float moveSpeed = 5f;
    private Animator animator;
    private SpriteRenderer spriteRenderer;
    private Rigidbody2D rb;
    private Vector2 direction;
    void Start()
    {
        animator=GetComponent<Animator>();
        spriteRenderer=GetComponent<SpriteRenderer>();
        rb=GetComponent<Rigidbody2D>();
    }
    void Update()
    {
        Move();
        Attack();
    }
    void Move()
    {
        float axis_Horizontal = Input.GetAxisRaw("Horizontal");
        float axis_Vertical = Input.GetAxisRaw("Vertical");
        direction = new Vector2(axis_Horizontal, axis_Vertical).normalized;
        if (Input.GetKey(KeyCode.W))
        {
            direction.y +=1f;
        }
        if (Input.GetKey(KeyCode.S))
        {
            direction.y -=1f;
        }
        if (Input.GetKey(KeyCode.A))
        {
            direction.x -=1f;
        }
        if (Input.GetKey(KeyCode.D))
        {
            direction.x +=1f;
        }
        /*transform.position +=direction* (moveSpeed*Time.deltaTime);*/
        if (axis_Horizontal > 0)
        {
            spriteRenderer.flipX=false;
        }
        else if (axis_Horizontal < 0)
        {
            spriteRenderer.flipX=true;
        }

        float currentSpeed = direction.magnitude;
        animator.SetFloat("Speed", currentSpeed);
    }

    void Attack()
    {
        if (Input.GetKeyDown(KeyCode.E))
        {
            /*animator.ResetTrigger("Attack");*/
            animator.SetTrigger("Attack");
        }
    }
    void FixedUpdate()
    {
        rb.linearVelocity= direction * moveSpeed; 
    }
}
