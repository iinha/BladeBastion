using UnityEngine;

[RequireComponent(typeof(WorkPoint))]
public class ResourceNode : MonoBehaviour
{
    public int totalAmount = 50;
    public float destroyDelay = 1f;
    private Animator animator;
    private WorkPoint workPoint;
    private bool isDepleted = false;
    void Awake()
    {
        animator = GetComponent<Animator>();
        workPoint = GetComponent<WorkPoint>();
        workPoint.resourceNode = this;
    }
    public int Harvest (int amountToTake)
    {
        if (isDepleted||amountToTake<=0) return 0;
        int gathered = Mathf.Min (amountToTake, totalAmount);
        totalAmount -= gathered;
        if (totalAmount<=0) DepletedResource();
        return gathered;
    }
    private void DepletedResource()
    {
        isDepleted=true;
        if (animator != null)
        {
            animator.SetTrigger("Depleted");
        }
        workPoint.ReleasePawn();
        workPoint.enabled=false;
        Destroy(gameObject, destroyDelay);
    }
}