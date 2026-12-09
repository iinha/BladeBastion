using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class AttackButton : MonoBehaviour, IPointerDownHandler
{
    [SerializeField] PlayerController player;
    [SerializeField] Image cooldown;

    public void OnPointerDown(PointerEventData data) => player.TryAttack();

    void Update()
    {
        cooldown.fillAmount = player.CooldownLeft;
    }
}