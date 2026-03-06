using System.Windows.Input;
using PhotoDedupOrganizer.UI.Diagnostics;

namespace PhotoDedupOrganizer.UI.Commands;

public sealed class AsyncRelayCommand<T>(
    Func<T?, Task> executeAsync,
    Func<T?, bool>? canExecute = null,
    Action<Exception>? onException = null) : ICommand
{
    private bool _isExecuting;

    public event EventHandler? CanExecuteChanged;

    public bool CanExecute(object? parameter)
    {
        if (_isExecuting)
        {
            return false;
        }

        if (canExecute is null)
        {
            return true;
        }

        return canExecute((T?)parameter);
    }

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
            await executeAsync((T?)parameter);
        }
        catch (Exception ex)
        {
            CrashLogger.Log(ex, nameof(AsyncRelayCommand<T>));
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
