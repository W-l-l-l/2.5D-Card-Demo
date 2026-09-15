using System.Collections.Generic;
using UnityEngine;

public class CharacterStatus : MonoBehaviour
{
    public List<StatusRuntime> statusRuntimes = new List<StatusRuntime>();

    public void AddStatus(StatusId id,int stacks)
    {
        StatusRuntime statusRuntime = new StatusRuntime();
        statusRuntime.Id = id;
        for (int i=0;i<statusRuntimes.Count; i++)
        {
            if (statusRuntimes[i].Id == id)
            {
                statusRuntimes[i].Stacks += stacks;
                return;
            }
            
        }
        statusRuntimes.Add(statusRuntime);
    }
}
