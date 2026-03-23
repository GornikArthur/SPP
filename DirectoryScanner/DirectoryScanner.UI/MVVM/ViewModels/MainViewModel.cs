using System.Windows;
using DirectoryScanner.UI.Core;

namespace DirectoryScanner.UI.MVVM.ViewModels;

public class MainViewModel : ObservableObject
{
    public DirectoryScannerViewModel DirectoryScannerVm { get; set; }

    public RelayCommand MinimizeWindowCommand { get; set; }
    public RelayCommand CloseWindowCommand { get; set; }

    private object _currentView;
    public object CurrentView
    {
        get => _currentView;
        set
        {
            _currentView = value;
            OnPropertyChanged();
        }
    }

    public MainViewModel()
    {
        DirectoryScannerVm = new DirectoryScannerViewModel();

        CurrentView = DirectoryScannerVm;

        MinimizeWindowCommand = new RelayCommand(MinimizeWindow);
        CloseWindowCommand = new RelayCommand(CloseWindow);
    }
    
    void MinimizeWindow(object parameter)
    {
        if (parameter is Window window)
        {
            window.WindowState = WindowState.Minimized;
        }
    }

    void CloseWindow(object parameter)
    {
        if (parameter is Window window)
        {
            window.Close();
        }
    }
}