namespace NokiaGadgets.Core;

public interface ILocalSettings
{
    bool Contains(string key);

    object? Get(string key);

    void Set(string key, object value);
}
