using System;
using Microsoft.Extensions.DependencyInjection;
using NokiaGadgets.Core;
using NokiaGadgets.Domain;
using NokiaGadgets.Uwp.Runtime.Services;

namespace NokiaGadgets.Uwp.Services
{
    public static class MonitoringCompositionRoot
    {
        public static void Register(IServiceCollection services, WinRtMonitoringComposition composition)
        {
            services.AddSingleton(composition);
            services.AddSingleton(composition.Context);
            services.AddSingleton<IBluetoothScanSource>(composition.ScanSource);
            services.AddSingleton<IBluetoothScanner>(provider =>
                composition.CreateScanner(provider.GetRequiredService<IGattAccessoryClient>()));
            services.AddSingleton<IAccessoryBatteryReader>(provider =>
                composition.CreateBatteryReader(provider.GetRequiredService<IGattAccessoryClient>()));

            switch (composition.Context.Platform)
            {
                case MonitoringPlatform.Desktop:
                    services.AddSingleton<IAccessoryConnectionRadio, DesktopAccessoryConnectionRadio>();
                    services.AddSingleton<IAccessoryMonitorLifecycle>(_ =>
                        new DesktopAccessoryMonitorLifecycle(composition));
                    break;
                case MonitoringPlatform.MobileModern:
                    services.AddSingleton<IAccessoryConnectionRadio, ModernMobileAccessoryConnectionRadio>();
                    services.AddSingleton<IAccessoryMonitorLifecycle>(_ =>
                        new ModernMobileAccessoryMonitorLifecycle(composition));
                    break;
                case MonitoringPlatform.MobileLegacy:
                    services.AddSingleton<IAccessoryConnectionRadio, MobileAccessoryConnectionRadio>();
                    services.AddSingleton<IAccessoryMonitorLifecycle>(_ =>
                        new LegacyMobileAccessoryMonitorLifecycle(composition));
                    break;
                default:
                    throw new ArgumentOutOfRangeException(nameof(composition));
            }

            services.AddSingleton<IBluetoothConnectionController, WinRtBluetoothConnectionController>();
        }

        public static IAccessoryMonitorLifecycle CreateLifecycle(WinRtMonitoringComposition composition)
        {
            switch (composition.Context.Platform)
            {
                case MonitoringPlatform.Desktop:
                    return new DesktopAccessoryMonitorLifecycle(composition);
                case MonitoringPlatform.MobileModern:
                    return new ModernMobileAccessoryMonitorLifecycle(composition);
                case MonitoringPlatform.MobileLegacy:
                    return new LegacyMobileAccessoryMonitorLifecycle(composition);
                default:
                    throw new ArgumentOutOfRangeException(nameof(composition));
            }
        }
    }
}
