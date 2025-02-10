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

    public void Initialize()
    {

    }
}
