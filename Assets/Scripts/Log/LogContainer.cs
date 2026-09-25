using UnityEngine;

public class LogContainer : Singleton<LogContainer>
{
    [SerializeField] private GameObject LogPrefab;

    protected override void Awake()
    {
        base.Awake();
    }
    public void AddLog(string desc)
    {
        Log log = Instantiate(LogPrefab,transform.position,Quaternion.identity,transform).GetComponent<Log>();
        log.Init(desc);
    }
}
