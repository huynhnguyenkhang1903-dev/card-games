using System.Collections.Generic;
using UnityEngine;

public class ObjectPool : MonoBehaviour
{
    public static ObjectPool Instance { get; private set; }
    public GameObject Prefab;
    public int InitialSize = 20;

    private readonly Queue<GameObject> pool = new Queue<GameObject>();
    private bool prewarmed = false;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
        Prewarm();
    }

    private void OnDestroy()
    {
        pool.Clear();
        if (Instance == this)
        {
            Instance = null;
        }
    }

    public void Prewarm()
    {
        if (prewarmed || Prefab == null) return;
        prewarmed = true;

        for (int i = 0; i < InitialSize; i++)
        {
            GameObject obj = Instantiate(Prefab, transform);
            obj.SetActive(false);
            pool.Enqueue(obj);
        }
    }

    public GameObject Spawn(Vector3 position, Quaternion rotation)
    {
        return Spawn(position, rotation, transform);
    }

    public GameObject Spawn(Vector3 position, Quaternion rotation, Transform customParent)
    {
        if (Prefab != null && !prewarmed)
        {
            Prewarm();
        }

        GameObject obj = null;
        while (pool.Count > 0 && obj == null)
        {
            obj = pool.Dequeue();
        }

        if (obj == null && Prefab != null)
        {
            obj = Instantiate(Prefab, customParent != null ? customParent : transform);
        }

        if (obj != null)
        {
            if (customParent != null && obj.transform.parent != customParent)
            {
                obj.transform.SetParent(customParent, false);
            }
            obj.transform.position = position;
            obj.transform.rotation = rotation;
            obj.SetActive(true);
        }

        return obj;
    }

    public void Despawn(GameObject obj)
    {
        if (obj == null || !obj.activeSelf) return;

        obj.SetActive(false);
        if (transform != null && obj.transform.parent != transform)
        {
            obj.transform.SetParent(transform, false);
        }
        pool.Enqueue(obj);
    }
}
