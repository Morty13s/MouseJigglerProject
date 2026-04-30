namespace MouseJiggler;

public partial class App : Application
{
    public App()
    {
        InitializeComponent();
    }

    protected override Window CreateWindow(IActivationState? activationState)
    {
        return new Window(new MainPage())
        {
            Title = "Mouse Jiggler",
            MinimumWidth = 560,
            MinimumHeight = 560,
            Width = 580,
            Height = 660,
        };
    }
}
