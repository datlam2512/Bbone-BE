namespace Bbone.Application;

/// <summary>
/// Site-wide cap on model calls per UTC day, so one abusive client cannot spend the whole provider quota.
/// Fixed safety replies (red flags, greetings, refusals) never count. 0 or less means unlimited.
/// </summary>
public sealed class HealthAssistantBudget(int dailyLimit, TimeProvider clock)
{
    readonly Lock gate = new();
    DateOnly day;
    int used;

    public bool TryConsume()
    {
        if (dailyLimit <= 0) return true;
        lock (gate)
        {
            var today = DateOnly.FromDateTime(clock.GetUtcNow().UtcDateTime);
            if (today != day)
            {
                day = today;
                used = 0;
            }
            if (used >= dailyLimit) return false;
            used++;
            return true;
        }
    }
}
