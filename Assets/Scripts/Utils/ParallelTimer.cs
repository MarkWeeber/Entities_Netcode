using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;

public class ParallelTimer : SingletonInitializer<ParallelTimer>, IInitializer
{
    private Dictionary<object, int> _timers;

    public Dictionary<object, int> Timers
    {
        get
        {
            return _timers;
        }
        set
        {
            _timers = value;
        }
    }
    public async Task QueTimers()
    {
        foreach (var timer in Timers)
        {
            
        }
    }

    public void Initialize()
    {
        Debug.Log("ParallelTimer initialized");
#pragma warning disable CS4014
        QueTimers();
#pragma warning restore CS4014
    }
}
