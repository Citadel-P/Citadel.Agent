
namespace SDK.Helpers;

internal static class Extensions
{
    public static CancellationTokenSource WithTimeout(this CancellationToken cancellationToken, int timeout = 30)
    {
        using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(timeout));
        return CancellationTokenSource.CreateLinkedTokenSource(cts.Token, cancellationToken);
    }
}