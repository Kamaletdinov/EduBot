using UnityEngine;

public class Coin : MonoBehaviour
{
    void Start()
    {
        GameManager.Instance.RegisterCoin();
    }

    private void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag("Player"))
        {
            GameManager.Instance.CollectCoin();
            Destroy(gameObject);
        }
    }
}