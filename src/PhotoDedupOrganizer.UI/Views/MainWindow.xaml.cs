using System.Windows;
using PhotoDedupOrganizer.Core.Services;
using PhotoDedupOrganizer.Data;
using PhotoDedupOrganizer.Data.Repositories;
using PhotoDedupOrganizer.UI.Configuration;
using PhotoDedupOrganizer.UI.Diagnostics;
using PhotoDedupOrganizer.UI.Services;
using PhotoDedupOrganizer.UI.ViewModels;

namespace PhotoDedupOrganizer.UI.Views;

public partial class MainWindow : Window
{
    public MainWindow()
    {
        InitializeComponent();

        try
        {
            var databaseContext = new DatabaseContext(AppPaths.DatabasePath);
            databaseContext.Initialize();

            DataContext = new MainViewModel(
                new PhotoScannerService(),
                new DuplicateFinderService(),
                new SimilarPhotoService(new ImageHashService()),
                new PhotoOrganizerService(),
                new PhotoTagRepository(databaseContext),
                new SettingsService(),
                new DeletionJournalService());
        }
        catch (Exception ex)
        {
            CrashLogger.Log(ex, nameof(MainWindow));
            System.Windows.MessageBox.Show(
                $"Ошибка инициализации: {ex.Message}\nЛог: {CrashLogger.LogFilePath}",
                "Фото Дедупликатор",
                System.Windows.MessageBoxButton.OK,
                System.Windows.MessageBoxImage.Error);
        }
    }
}

