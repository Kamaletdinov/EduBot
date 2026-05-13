using UnityEngine;

public class DoorOpen : MonoBehaviour
{
    public int coinsRequired = 3;

    private Animator animator;
    private RobotController robot;

    void Start()
    {
        animator = GetComponent<Animator>();
        if (animator == null)
            Debug.LogError("[DoorOpen] Animator не найден на объекте!");
        else
            animator.SetBool("IsOpen", false);

        robot = FindObjectOfType<RobotController>();
        if (robot == null)
            Debug.LogError("[DoorOpen] RobotController не найден на сцене!");
        else
            robot.OnCoinCollected += OnCoinCollected;

        Debug.Log($"[DoorOpen] Старт. coinsRequired={coinsRequired}");
    }

    void OnDestroy()
    {
        if (robot != null)
            robot.OnCoinCollected -= OnCoinCollected;
    }

    private void OnCoinCollected(int count)
    {
        Debug.Log($"[DoorOpen] Монета собрана: {count}/{coinsRequired}");
        if (count >= coinsRequired)
            Open();
    }

    public void Open()
    {
        Debug.Log("[DoorOpen] Открываю дверь!");
        if (animator != null)
            animator.SetBool("IsOpen", true);
        else
            Debug.LogError("[DoorOpen] Animator null, дверь не открыть!");
    }
}
