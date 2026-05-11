using UnityEngine;
using UnityEngine.InputSystem; // Подключаем новую систему
using System.Collections.Generic;

public class CameraWaypointController : MonoBehaviour
{
    [Header("Точки обзора (Waypoints)")]
    [Tooltip("Перетащите сюда 4 пустых объекта или любых объектов, обозначающих позиции камеры")]
    public List<Transform> waypoints = new List<Transform>();

    [Header("Настройки")]
    public float moveSpeed = 5f; 
    public float rotationSpeed = 10f; 
    
    [Tooltip("Цель, на которую должна смотреть камера (например, центр платформы)")]
    public Transform lookAtTarget; 

    private int currentIndex = 0;

    // Действия для новой системы ввода
    private InputAction leftAction;
    private InputAction rightAction;

    void Start()
    {
        if (waypoints == null || waypoints.Count < 2)
        {
            Debug.LogWarning("Добавьте минимум 2 точки обзора в список Waypoints в инспекторе!");
            return;
        }

        TeleportToWaypoint(0);

        // --- НАСТРОЙКА НОВОГО ВВОДА ---
        // Создаем действия для функциональных клавиш
        leftAction = new InputAction();
        leftAction.AddBinding("<Keyboard>/f1");

        rightAction = new InputAction();
        rightAction.AddBinding("<Keyboard>/f2");

        // Подписываемся на событие нажатия
        leftAction.performed += ctx => PreviousWaypoint();
        rightAction.performed += ctx => NextWaypoint();

        // Включаем действия
        leftAction.Enable();
        rightAction.Enable();
    }

    // Update больше не нужен для проверки ввода в этом варианте
    void Update()
    {
        // Здесь можно оставить другую логику, если нужна, но ввод обрабатывается через события
    }

    void NextWaypoint()
    {
        if (waypoints.Count == 0) return;
        currentIndex++;
        if (currentIndex >= waypoints.Count) currentIndex = 0;
        MoveToCurrentWaypoint();
    }

    void PreviousWaypoint()
    {
        if (waypoints.Count == 0) return;
        currentIndex--;
        if (currentIndex < 0) currentIndex = waypoints.Count - 1;
        MoveToCurrentWaypoint();
    }

    void MoveToCurrentWaypoint()
    {
        if (currentIndex >= waypoints.Count) return;
        StartCoroutine(SmoothMoveAndLook(waypoints[currentIndex]));
    }

    void TeleportToWaypoint(int index)
    {
        if (index < 0 || index >= waypoints.Count) return;
        
        transform.position = waypoints[index].position;
        if (lookAtTarget != null)
        {
            transform.LookAt(lookAtTarget);
        }
        else
        {
            transform.rotation = waypoints[index].rotation;
        }
    }

    System.Collections.IEnumerator SmoothMoveAndLook(Transform targetPoint)
    {
        Vector3 startPos = transform.position;
        Quaternion startRot = transform.rotation;
        float duration = 0.5f; 
        float elapsed = 0f;

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / duration);
            
            transform.position = Vector3.Lerp(startPos, targetPoint.position, t);
            
            if (lookAtTarget != null)
            {
                Quaternion targetRotation = Quaternion.LookRotation(lookAtTarget.position - transform.position);
                transform.rotation = Quaternion.Slerp(startRot, targetRotation, t);
            }
            else
            {
                transform.rotation = Quaternion.Slerp(startRot, targetPoint.rotation, t);
            }

            yield return null;
        }

        transform.position = targetPoint.position;
        if (lookAtTarget != null)
        {
            transform.LookAt(lookAtTarget);
        }
        else
        {
            transform.rotation = targetPoint.rotation;
        }
    }

    void OnDestroy()
    {
        if (leftAction != null)
        {
            leftAction.performed -= ctx => PreviousWaypoint();
            leftAction.Disable();
            leftAction.Dispose();
        }
        if (rightAction != null)
        {
            rightAction.performed -= ctx => NextWaypoint();
            rightAction.Disable();
            rightAction.Dispose();
        }
    }
}
