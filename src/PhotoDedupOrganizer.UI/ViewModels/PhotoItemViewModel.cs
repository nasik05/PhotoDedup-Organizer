using System.IO;
using System.Windows.Media.Imaging;
using PhotoDedupOrganizer.Core.Models;

namespace PhotoDedupOrganizer.UI.ViewModels;

public sealed class PhotoItemViewModel : ObservableObject
{
    private bool _isMarkedForDelete;

    public PhotoItemViewModel(PhotoAsset photo)
    {
        Photo = photo;
        Thumbnail = BuildThumbnail(photo.Path);
    }

    public PhotoAsset Photo { get; }
    public string Path => Photo.Path;
    public long FileSize => Photo.FileSize;
    public DateTime CaptureDate => Photo.CaptureDate;
    public string Resolution => Photo.Width > 0 && Photo.Height > 0 ? $"{Photo.Width} x {Photo.Height}" : "-";
    public BitmapImage? Thumbnail { get; }

    public bool IsMarkedForDelete
    {
        get => _isMarkedForDelete;
        set => SetProperty(ref _isMarkedForDelete, value);
    }

    private static BitmapImage? BuildThumbnail(string path)
    {
        if (!File.Exists(path))
        {
            return null;
        }

        try
        {
            var image = new BitmapImage();
            image.BeginInit();
            image.CacheOption = BitmapCacheOption.OnLoad;
            image.DecodePixelWidth = 140;
            image.UriSource = new Uri(path);
            image.EndInit();
            image.Freeze();
            return image;
        }
        catch
        {
            return null;
        }
    }
}
