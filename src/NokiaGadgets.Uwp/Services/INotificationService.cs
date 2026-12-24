namespace NokiaGadgets.Uwp.Services
{
    public interface INotificationService
    {
        void Initialize();

        void ShowToast(
            string title,
            string body,
            string iconUri,
            string launchArguments,
            bool silent = false,
            string? audioUri = null);
    }
}
