using System;
using System.Threading.Tasks;
using UnityEngine;

public class ServiceRateLimiter
{
    public Action<bool> onCooldownChange;
    public readonly int CoolDownMS;
    public bool TaskQueued { get; private set; } = false;
    readonly int _serviceCallTimes;
    bool _coolingDown = false;
    int _taskCounter;

    //(If you're still getting rate limit errors, try increasing the pingBuffer)
    public ServiceRateLimiter(int callTimes, float coolDown, int pingBuffer = 100)
    {
        _serviceCallTimes = callTimes;
        _taskCounter = _serviceCallTimes;
        CoolDownMS = Mathf.CeilToInt(coolDown * 1000) + pingBuffer;
    }

    public async Task QueueUntilCooldown()
    {
        if (!_coolingDown)
        {
#pragma warning disable CS4014 // Because this call is not awaited, execution of the current method continues before the call is completed
            ParallelCooldownAsync();
#pragma warning restore CS4014 // Because this call is not awaited, execution of the current method continues before the call is completed
        }
        _taskCounter--;
        if (_taskCounter > 0)
        {
            return;
        }
        if (!TaskQueued)
        {
            TaskQueued = true;
        }
        else
        {
            return;
        }
        while (_coolingDown)
        {
            await Task.Delay(10);
        }
    }

    private async Task ParallelCooldownAsync()
    {
        IsCoolingDown = true;
        await Task.Delay(CoolDownMS);
        IsCoolingDown = false;
        TaskQueued = false;
        _taskCounter = _serviceCallTimes;
    }

    public bool IsCoolingDown
    {
        get => _coolingDown;
        private set
        {
            if (_coolingDown != value)
            {
                _coolingDown = value;
                onCooldownChange?.Invoke(_coolingDown);
            }
        }
    }
}