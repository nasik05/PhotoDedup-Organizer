namespace PhotoDedupOrganizer.UI.ViewModels;

public sealed class DuplicateGroupViewModel : ObservableObject
{
    public DuplicateGroupViewModel(string title, IEnumerable<PhotoItemViewModel> photos)
    {
        Title = title;
        Photos = new System.Collections.ObjectModel.ObservableCollection<PhotoItemViewModel>(photos);
    }

    public string Title { get; }
    public System.Collections.ObjectModel.ObservableCollection<PhotoItemViewModel> Photos { get; }
    public int Count => Photos.Count;
}
