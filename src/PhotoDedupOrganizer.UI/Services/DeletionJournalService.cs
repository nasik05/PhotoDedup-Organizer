using System.IO;
using System.Text.Json;
using PhotoDedupOrganizer.Core.Models;
using PhotoDedupOrganizer.UI.Configuration;
using PhotoDedupOrganizer.UI.Models;

namespace PhotoDedupOrganizer.UI.Services;

public sealed class DeletionJournalService
{
    private readonly Stack<DeleteOperation> _undoStack = new();
    private readonly object _sync = new();

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = false
    };

    public DeletionJournalService()
    {
        LoadTail();
    }

    public bool CanUndo => _undoStack.Count > 0;

    public void Record(string reason, IReadOnlyList<TrashMoveResult> moves)
    {
        if (moves.Count == 0)
        {
            return;
        }

        var operation = new DeleteOperation
        {
            TimestampUtc = DateTime.UtcNow,
            Reason = reason,
            Moves = moves.ToList()
        };

        lock (_sync)
        {
            _undoStack.Push(operation);

            var line = JsonSerializer.Serialize(operation, JsonOptions);
            File.AppendAllLines(AppPaths.OperationLogPath, [line]);
        }
    }

    public DeleteOperation? PopLast()
    {
        lock (_sync)
        {
            return _undoStack.Count == 0 ? null : _undoStack.Pop();
        }
    }

    private void LoadTail()
    {
        try
        {
            if (!File.Exists(AppPaths.OperationLogPath))
            {
                return;
            }

            var lines = File.ReadLines(AppPaths.OperationLogPath).Where(l => !string.IsNullOrWhiteSpace(l)).ToList();
            foreach (var line in lines.TakeLast(20))
            {
                var op = JsonSerializer.Deserialize<DeleteOperation>(line, JsonOptions);
                if (op is not null)
                {
                    _undoStack.Push(op);
                }
            }
        }
        catch
        {
            // Ignore malformed history.
        }
    }
}


