using System.Windows;

namespace JollySoundFX
{
    public partial class App : System.Windows.Application
    {
        protected override void OnStartup(StartupEventArgs e)
        {
            Services.ExceptionService.Attach(this);
            Services.Logger.Info("Application started");
            base.OnStartup(e);
        }
    }
}
