using Microsoft.AspNetCore.Components;

namespace Front04.Components;

public abstract class StockPage : ComponentBase
{
    [Inject] protected StockApi Api { get; set; } = null!;
    protected bool Busy { get; private set; }
    protected string? Error { get; private set; }
    protected string? Success { get; set; }

    protected async Task PerformAsync(Func<Task> action, bool clearNotice = true)
    {
        if (Busy)
            return;

        Busy = true;
        Error = null;
        if (clearNotice)
            Success = null;
        try
        {
            await action();
        }
        catch (StockApiException error)
        {
            Error = error.Message;
        }
        finally
        {
            Busy = false;
        }
    }
}
