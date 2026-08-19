namespace Arty.Artimation.WindowsRunner;

public sealed class WindowsRunnerPolicyException
    : Exception
{
    public WindowsRunnerPolicyException(
        string message)
        : base(message)
    {
    }

    public WindowsRunnerPolicyException(
        string message,
        Exception innerException)
        : base(
            message,
            innerException)
    {
    }
}