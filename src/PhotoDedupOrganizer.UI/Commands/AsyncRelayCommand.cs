using System.Windows.Input;
using PhotoDedupOrganizer.UI.Diagnostics;

namespace PhotoDedupOrganizer.UI.Commands;

public sealed class AsyncRelayCommand(
    Func<Task> executeAsync,
    Func<bool>? canExecute = null,
    Action<Exception>? onException = null) : ICommand
{
    private bool _isExecuting;

    public event EventHandler? CanExecuteChanged;

    public bool CanExecute(object? parameter) => !_isExecuting && (canExecute?.Invoke() ?? true);

    public async void Execute(object? parameter)
    {
        if (!CanExecute(parameter))
        {
            return;
        }

        _isExecuting = true;
        RaiseCanExecuteChanged();

        try
        {
            await executeAsync();
        }
        catch (Exception ex)
        {
            CrashLogger.Log(ex, nameof(AsyncRelayCommand));
            onException?.Invoke(ex);
        }
        finally
        {
            _isExecuting = false;
            RaiseCanExecuteChanged();
        }
    }

    public void RaiseCanExecuteChanged() => CanExecuteChanged?.Invoke(this, EventArgs.Empty);
}
