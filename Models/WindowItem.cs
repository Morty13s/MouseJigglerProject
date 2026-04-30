using System.ComponentModel;

namespace MouseJiggler.Models;

public class WindowItem : INotifyPropertyChanged
{
    public IntPtr Handle { get; set; }
    public string Title { get; set; } = string.Empty;

    private bool _isSelected;
    public bool IsSelected
    {
        get => _isSelected;
        set
        {
            if (_isSelected == value) return;
            _isSelected = value;
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(IsSelected)));
        }
    }

    public event PropertyChangedEventHandler? PropertyChanged;

    public override string ToString() => Title;
}
