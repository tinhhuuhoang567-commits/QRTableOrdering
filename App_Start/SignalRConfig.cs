using Microsoft.Owin;
using Owin;
using QRTableOrdering.Config;

[assembly: OwinStartup(typeof(QRTableOrdering.App_Start.SignalRConfig))]
namespace QRTableOrdering.App_Start
{
    public class SignalRConfig
    {
        public void Configuration(IAppBuilder app)
        {
            if(AppSettings.SignalREnabled) app.MapSignalR();
        }

    }
}
