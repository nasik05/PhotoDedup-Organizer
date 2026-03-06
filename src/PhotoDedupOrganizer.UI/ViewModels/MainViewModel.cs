using System.IO;
using System.Collections.ObjectModel;
using System.Windows.Forms;
using PhotoDedupOrganizer.Core.Models;
using PhotoDedupOrganizer.Core.Services;
using PhotoDedupOrganizer.Data.Repositories;
using PhotoDedupOrganizer.UI.Commands;
using PhotoDedupOrganizer.UI.Configuration;
using PhotoDedupOrganizer.UI.Models;
using PhotoDedupOrganizer.UI.Services;
using PhotoDedupOrganizer.UI.Theming;

namespace PhotoDedupOrganizer.UI.ViewModels;

public sealed class MainViewModel : ObservableObject
{
    private readonly IPhotoScannerService _photoScannerService;
    private readonly IDuplicateFinderService _duplicateFinderService;
    private readonly ISimilarPhotoService _similarPhotoService;
    private readonly IPhotoOrganizerService _photoOrganizerService;
    private readonly PhotoTagRepository _photoTagRepository;
    private readonly SettingsService _settingsService;
    private readonly DeletionJournalService _deletionJournalService;

    private readonly AppSettings _settings;

    private List<PhotoAsset> _scannedPhotos = [];
    private string? _selectedFolder;
    private DuplicateGroupViewModel? _selectedExactGroup;
    private DuplicateGroupViewModel? _selectedSimilarGroup;
    private PhotoItemViewModel? _selectedPhoto;
    private string _status = "Готово";
    private string _tagInput = string.Empty;
    private string _tagSearch = string.Empty;
    private int _similarThreshold = 8;
    private bool _isDarkTheme;
    private KeepRule _selectedKeepRule;
    private bool _isBusy;
    private string _currentOperation = "Ожидание";
    private CancellationTokenSource? _cts;
    private bool _isInitializing = true;

    public MainViewModel(
        IPhotoScannerService photoScannerService,
        IDuplicateFinderService duplicateFinderService,
        ISimilarPhotoService similarPhotoService,
        IPhotoOrganizerService photoOrganizerService,
        PhotoTagRepository photoTagRepository,
        SettingsService settingsService,
        DeletionJournalService deletionJournalService)
    {
        _photoScannerService = photoScannerService;
        _duplicateFinderService = duplicateFinderService;
        _similarPhotoService = similarPhotoService;
        _photoOrganizerService = photoOrganizerService;
        _photoTagRepository = photoTagRepository;
        _settingsService = settingsService;
        _deletionJournalService = deletionJournalService;

        _settings = _settingsService.Load();

        SelectedFolders = new ObservableCollection<string>(_settings.LastFolders.Distinct(StringComparer.OrdinalIgnoreCase));
        ExactDuplicateGroups = [];
        SimilarPhotoGroups = [];
        TagSearchResults = [];
        KeepRuleOptions = Enum.GetValues<KeepRule>();

        AddFolderCommand = new RelayCommand(AddFolder, () => !IsBusy);
        RemoveFolderCommand = new RelayCommand(RemoveFolder, () => !IsBusy && SelectedFolder is not null);
        ScanCommand = new AsyncRelayCommand(ScanAsync, () => !IsBusy && SelectedFolders.Count > 0, HandleUnexpected);
        FindExactDuplicatesCommand = new AsyncRelayCommand(FindExactDuplicatesAsync, () => !IsBusy && _scannedPhotos.Count > 1, HandleUnexpected);
        FindSimilarCommand = new AsyncRelayCommand(FindSimilarAsync, () => !IsBusy && _scannedPhotos.Count > 1, HandleUnexpected);
        DeleteSinglePhotoCommand = new AsyncRelayCommand<PhotoItemViewModel>(DeleteSinglePhotoAsync, p => !IsBusy && p is not null, HandleUnexpected);
        DeleteAllDuplicatesKeepOneCommand = new AsyncRelayCommand(DeleteAllDuplicatesKeepOneAsync, () => !IsBusy && ExactDuplicateGroups.Count > 0, HandleUnexpected);
        UndoLastDeleteCommand = new AsyncRelayCommand(UndoLastDeleteAsync, () => !IsBusy && _deletionJournalService.CanUndo, HandleUnexpected);
        CancelCommand = new RelayCommand(CancelCurrentOperation, () => IsBusy && _cts is not null);
        OrganizeByDateCommand = new AsyncRelayCommand(OrganizeByDateAsync, () => !IsBusy && _scannedPhotos.Count > 0, HandleUnexpected);
        AddTagCommand = new AsyncRelayCommand(AddTagAsync, () => !IsBusy && SelectedPhoto is not null && !string.IsNullOrWhiteSpace(TagInput), HandleUnexpected);
        SearchByTagCommand = new AsyncRelayCommand(SearchByTagAsync, () => !IsBusy && !string.IsNullOrWhiteSpace(TagSearch), HandleUnexpected);
        ToggleThemeCommand = new RelayCommand(ToggleTheme, () => !IsBusy);

        SimilarThreshold = _settings.SimilarThreshold;
        SelectedKeepRule = _settings.KeepRule;

        ThemeManager.ApplyTheme(_settings.IsDarkTheme);
        IsDarkTheme = ThemeManager.IsDarkTheme;

        _isInitializing = false;
        RaiseCommandStates();
    }

    public ObservableCollection<string> SelectedFolders { get; }
    public ObservableCollection<DuplicateGroupViewModel> ExactDuplicateGroups { get; }
    public ObservableCollection<DuplicateGroupViewModel> SimilarPhotoGroups { get; }
    public ObservableCollection<string> TagSearchResults { get; }

    public Array KeepRuleOptions { get; }

    public RelayCommand AddFolderCommand { get; }
    public RelayCommand RemoveFolderCommand { get; }
    public AsyncRelayCommand ScanCommand { get; }
    public AsyncRelayCommand FindExactDuplicatesCommand { get; }
    public AsyncRelayCommand FindSimilarCommand { get; }
    public AsyncRelayCommand<PhotoItemViewModel> DeleteSinglePhotoCommand { get; }
    public AsyncRelayCommand DeleteAllDuplicatesKeepOneCommand { get; }
    public AsyncRelayCommand UndoLastDeleteCommand { get; }
    public RelayCommand CancelCommand { get; }
    public AsyncRelayCommand OrganizeByDateCommand { get; }
    public AsyncRelayCommand AddTagCommand { get; }
    public AsyncRelayCommand SearchByTagCommand { get; }
    public RelayCommand ToggleThemeCommand { get; }

    public string? SelectedFolder
    {
        get => _selectedFolder;
        set
        {
            if (SetProperty(ref _selectedFolder, value))
            {
                RemoveFolderCommand.RaiseCanExecuteChanged();
            }
        }
    }

    public DuplicateGroupViewModel? SelectedExactGroup
    {
        get => _selectedExactGroup;
        set
        {
            if (SetProperty(ref _selectedExactGroup, value))
            {
                SelectedPhoto = value?.Photos.FirstOrDefault();
            }
        }
    }

    public DuplicateGroupViewModel? SelectedSimilarGroup
    {
        get => _selectedSimilarGroup;
        set
        {
            if (SetProperty(ref _selectedSimilarGroup, value))
            {
                SelectedPhoto = value?.Photos.FirstOrDefault();
            }
        }
    }

    public PhotoItemViewModel? SelectedPhoto
    {
        get => _selectedPhoto;
        set
        {
            if (SetProperty(ref _selectedPhoto, value))
            {
                AddTagCommand.RaiseCanExecuteChanged();
            }
        }
    }

    public string Status
    {
        get => _status;
        set => SetProperty(ref _status, value);
    }

    public string CurrentOperation
    {
        get => _currentOperation;
        set => SetProperty(ref _currentOperation, value);
    }

    public bool IsBusy
    {
        get => _isBusy;
        set
        {
            if (SetProperty(ref _isBusy, value))
            {
                RaisePropertyChanged(nameof(CanCancel));
                RaiseCommandStates();
            }
        }
    }

    public bool CanCancel => IsBusy && _cts is not null;

    public string TagInput
    {
        get => _tagInput;
        set
        {
            if (SetProperty(ref _tagInput, value))
            {
                AddTagCommand.RaiseCanExecuteChanged();
            }
        }
    }

    public string TagSearch
    {
        get => _tagSearch;
        set
        {
            if (SetProperty(ref _tagSearch, value))
            {
                SearchByTagCommand.RaiseCanExecuteChanged();
            }
        }
    }

    public int SimilarThreshold
    {
        get => _similarThreshold;
        set
        {
            if (SetProperty(ref _similarThreshold, Math.Clamp(value, 0, 64)))
            {
                if (!_isInitializing)
                {
                    _settings.SimilarThreshold = _similarThreshold;
                    SaveSettings();
                }
            }
        }
    }

    public KeepRule SelectedKeepRule
    {
        get => _selectedKeepRule;
        set
        {
            if (SetProperty(ref _selectedKeepRule, value))
            {
                if (!_isInitializing)
                {
                    _settings.KeepRule = value;
                    SaveSettings();
                }
            }
        }
    }

    public bool IsDarkTheme
    {
        get => _isDarkTheme;
        set
        {
            if (SetProperty(ref _isDarkTheme, value))
            {
                RaisePropertyChanged(nameof(ThemeButtonText));
            }
        }
    }

    public string ThemeButtonText => IsDarkTheme ? "Светлая тема" : "Тёмная тема";

    private void ToggleTheme()
    {
        var next = !IsDarkTheme;
        ThemeManager.ApplyTheme(next);
        IsDarkTheme = next;
        _settings.IsDarkTheme = next;
        SaveSettings();
    }

    private void AddFolder()
    {
        using var dialog = new FolderBrowserDialog
        {
            Description = "Выберите папку с фото",
            UseDescriptionForTitle = true,
            ShowNewFolderButton = false
        };

        if (dialog.ShowDialog() != DialogResult.OK)
        {
            return;
        }

        var path = dialog.SelectedPath;
        if (!SelectedFolders.Any(f => string.Equals(f, path, StringComparison.OrdinalIgnoreCase)))
        {
            SelectedFolders.Add(path);
            SelectedFolder = path;
            PersistFolders();
        }
    }

    private void RemoveFolder()
    {
        if (SelectedFolder is null)
        {
            return;
        }

        SelectedFolders.Remove(SelectedFolder);
        SelectedFolder = SelectedFolders.FirstOrDefault();
        PersistFolders();
    }

    private async Task ScanAsync()
    {
        await RunBusyAsync("Сканирование", async token =>
        {
            Status = "Сканирование...";
            _scannedPhotos = (await _photoScannerService.ScanAsync(SelectedFolders, token)).ToList();
            await _photoTagRepository.UpsertPhotosAsync(_scannedPhotos, token);
            await _photoTagRepository.EnrichHashesAsync(_scannedPhotos, token);

            ExactDuplicateGroups.Clear();
            SimilarPhotoGroups.Clear();

            Status = $"Найдено фото: {_scannedPhotos.Count}";
        });
    }

    private async Task FindExactDuplicatesAsync()
    {
        await RunBusyAsync("Поиск точных дубликатов", async token =>
        {
            Status = "Поиск точных дубликатов...";
            ExactDuplicateGroups.Clear();

            var groups = await _duplicateFinderService.FindExactDuplicatesAsync(_scannedPhotos, token);
            foreach (var group in groups)
            {
                ExactDuplicateGroups.Add(new DuplicateGroupViewModel(
                    $"Хэш SHA256: {group.Signature[..12]}... ({group.Photos.Count})",
                    group.Photos.Select(CreatePhotoItem)));
            }

            Status = $"Групп точных дубликатов: {ExactDuplicateGroups.Count}";
        });
    }

    private async Task FindSimilarAsync()
    {
        await RunBusyAsync("Поиск похожих фото", async token =>
        {
            Status = "Поиск похожих фото...";
            SimilarPhotoGroups.Clear();

            var groups = await _similarPhotoService.FindSimilarAsync(_scannedPhotos, SimilarThreshold, token);
            foreach (var group in groups)
            {
                SimilarPhotoGroups.Add(new DuplicateGroupViewModel(
                    $"Похожие #{group.GroupId} ({group.Photos.Count})",
                    group.Photos.Select(CreatePhotoItem)));
            }

            Status = $"Групп похожих фото: {SimilarPhotoGroups.Count}";
        });
    }

    private async Task DeleteSinglePhotoAsync(PhotoItemViewModel? item)
    {
        if (item is null)
        {
            return;
        }

        await RunBusyAsync("Удаление файла", async token =>
        {
            var path = item.Path;
            var photo = _scannedPhotos.FirstOrDefault(p => string.Equals(p.Path, path, StringComparison.OrdinalIgnoreCase));
            if (photo is null)
            {
                Status = "Файл уже отсутствует в индексе.";
                return;
            }

            var moved = await _photoOrganizerService.MoveToTrashAsync([photo], token);
            _deletionJournalService.Record("Удаление одного файла", moved);
            RemovePhotosByPath([path]);

            Status = $"Файл перемещен в _Trash: {path}";
        });
    }

    private async Task DeleteAllDuplicatesKeepOneAsync()
    {
        await RunBusyAsync("Массовое удаление дубликатов", async token =>
        {
            var toDelete = new List<PhotoAsset>();

            foreach (var group in ExactDuplicateGroups)
            {
                if (group.Photos.Count < 2)
                {
                    continue;
                }

                var keeper = SelectKeeper(group.Photos);
                toDelete.AddRange(group.Photos.Where(p => !ReferenceEquals(p, keeper)).Select(p => p.Photo));
            }

            var uniqueToDelete = toDelete
                .GroupBy(p => p.Path, StringComparer.OrdinalIgnoreCase)
                .Select(g => g.First())
                .ToList();

            if (uniqueToDelete.Count == 0)
            {
                Status = "Нет дубликатов для удаления.";
                return;
            }

            var moved = await _photoOrganizerService.MoveToTrashAsync(uniqueToDelete, token);
            _deletionJournalService.Record("Удаление всех дубликатов", moved);
            RemovePhotosByPath(uniqueToDelete.Select(p => p.Path));

            Status = $"Удалено дубликатов: {uniqueToDelete.Count}. В каждой группе оставлен 1 файл.";
        });
    }

    private async Task UndoLastDeleteAsync()
    {
        await RunBusyAsync("Отмена удаления", async token =>
        {
            var op = _deletionJournalService.PopLast();
            if (op is null)
            {
                Status = "Нет операций для отмены.";
                return;
            }

            await _photoOrganizerService.RestoreFromTrashAsync(op.Moves, token);

            var folders = op.Moves
                .Select(m => Path.GetDirectoryName(m.OriginalPath))
                .Where(p => !string.IsNullOrWhiteSpace(p))
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .Cast<string>()
                .ToList();

            var restored = await _photoScannerService.ScanAsync(folders, token);
            var restoredPaths = op.Moves.Select(m => m.OriginalPath).ToHashSet(StringComparer.OrdinalIgnoreCase);
            var restoredPhotos = restored.Where(p => restoredPaths.Contains(p.Path)).ToList();

            foreach (var photo in restoredPhotos)
            {
                if (_scannedPhotos.All(p => !string.Equals(p.Path, photo.Path, StringComparison.OrdinalIgnoreCase)))
                {
                    _scannedPhotos.Add(photo);
                }
            }

            await _photoTagRepository.UpsertPhotosAsync(_scannedPhotos, token);
            await _photoTagRepository.EnrichHashesAsync(_scannedPhotos, token);

            Status = $"Восстановлено файлов: {op.Moves.Count}";
        });
    }

    private PhotoItemViewModel SelectKeeper(IEnumerable<PhotoItemViewModel> photos)
        => SelectedKeepRule switch
        {
            KeepRule.HighestResolution => photos
                .OrderByDescending(p => p.Photo.Width * p.Photo.Height)
                .ThenBy(p => p.CaptureDate)
                .ThenBy(p => p.Path, StringComparer.OrdinalIgnoreCase)
                .First(),
            KeepRule.ShortestPath => photos
                .OrderBy(p => p.Path.Length)
                .ThenBy(p => p.Path, StringComparer.OrdinalIgnoreCase)
                .First(),
            _ => photos
                .OrderBy(p => p.CaptureDate)
                .ThenBy(p => p.Path, StringComparer.OrdinalIgnoreCase)
                .First()
        };

    private void RemovePhotosByPath(IEnumerable<string> paths)
    {
        var pathSet = new HashSet<string>(paths, StringComparer.OrdinalIgnoreCase);

        _scannedPhotos.RemoveAll(p => pathSet.Contains(p.Path));

        foreach (var group in ExactDuplicateGroups.ToList())
        {
            var survivors = group.Photos.Where(p => !pathSet.Contains(p.Path)).ToList();
            if (survivors.Count < 2)
            {
                ExactDuplicateGroups.Remove(group);
                continue;
            }

            group.Photos.Clear();
            foreach (var survivor in survivors)
            {
                group.Photos.Add(survivor);
            }
        }

        foreach (var group in SimilarPhotoGroups.ToList())
        {
            var survivors = group.Photos.Where(p => !pathSet.Contains(p.Path)).ToList();
            if (survivors.Count < 2)
            {
                SimilarPhotoGroups.Remove(group);
                continue;
            }

            group.Photos.Clear();
            foreach (var survivor in survivors)
            {
                group.Photos.Add(survivor);
            }
        }

        DeleteAllDuplicatesKeepOneCommand.RaiseCanExecuteChanged();
        UndoLastDeleteCommand.RaiseCanExecuteChanged();
    }

    private async Task OrganizeByDateAsync()
    {
        using var dialog = new FolderBrowserDialog
        {
            Description = "Папка назначения для YYYY/MM/DD",
            UseDescriptionForTitle = true,
            ShowNewFolderButton = true
        };

        if (dialog.ShowDialog() != DialogResult.OK)
        {
            return;
        }

        await RunBusyAsync("Организация по дате", async token =>
        {
            Status = "Организация файлов по дате...";
            await _photoOrganizerService.OrganizeByDateAsync(_scannedPhotos, dialog.SelectedPath, copyFiles: true, token);
            Status = "Готово: копирование по YYYY/MM/DD выполнено.";
        });
    }

    private async Task AddTagAsync()
    {
        if (SelectedPhoto is null || string.IsNullOrWhiteSpace(TagInput))
        {
            return;
        }

        await RunBusyAsync("Добавление тега", async token =>
        {
            await _photoTagRepository.AddTagToPhotoAsync(SelectedPhoto.Path, TagInput.Trim(), token);
            Status = $"Тег '{TagInput.Trim()}' добавлен.";
            TagInput = string.Empty;
        });
    }

    private async Task SearchByTagAsync()
    {
        await RunBusyAsync("Поиск по тегам", async token =>
        {
            TagSearchResults.Clear();
            var rows = await _photoTagRepository.SearchPhotosByTagAsync(TagSearch.Trim(), token);
            foreach (var row in rows)
            {
                TagSearchResults.Add($"{row.Path} | [{string.Join(", ", row.Tags)}]");
            }

            Status = $"По тегу найдено: {rows.Count}";
        });
    }

    private async Task RunBusyAsync(string operationName, Func<CancellationToken, Task> action)
    {
        if (IsBusy)
        {
            return;
        }

        _cts = new CancellationTokenSource();
        IsBusy = true;
        CurrentOperation = operationName;

        try
        {
            await action(_cts.Token);
        }
        catch (OperationCanceledException)
        {
            Status = "Операция отменена.";
        }
        finally
        {
            _cts.Dispose();
            _cts = null;
            IsBusy = false;
            CurrentOperation = "Ожидание";
            RaiseCommandStates();
        }
    }

    private void CancelCurrentOperation()
    {
        _cts?.Cancel();
    }

    private void PersistFolders()
    {
        _settings.LastFolders = SelectedFolders.ToList();
        SaveSettings();
    }

    private void SaveSettings()
    {
        try
        {
            _settingsService.Save(_settings);
        }
        catch (Exception ex)
        {
            HandleUnexpected(ex);
        }
    }

    private void RaiseCommandStates()
    {
        AddFolderCommand.RaiseCanExecuteChanged();
        RemoveFolderCommand.RaiseCanExecuteChanged();
        ScanCommand.RaiseCanExecuteChanged();
        FindExactDuplicatesCommand.RaiseCanExecuteChanged();
        FindSimilarCommand.RaiseCanExecuteChanged();
        DeleteSinglePhotoCommand.RaiseCanExecuteChanged();
        DeleteAllDuplicatesKeepOneCommand.RaiseCanExecuteChanged();
        UndoLastDeleteCommand.RaiseCanExecuteChanged();
        CancelCommand.RaiseCanExecuteChanged();
        OrganizeByDateCommand.RaiseCanExecuteChanged();
        AddTagCommand.RaiseCanExecuteChanged();
        SearchByTagCommand.RaiseCanExecuteChanged();
        ToggleThemeCommand.RaiseCanExecuteChanged();
    }

    private void HandleUnexpected(Exception ex)
    {
        Status = $"Необработанная ошибка: {ex.Message}. Подробности в .appdata\\logs\\crash.log";
    }

    private PhotoItemViewModel CreatePhotoItem(PhotoAsset photo)
        => new(photo);
}




