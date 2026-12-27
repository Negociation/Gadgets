using System.Collections.ObjectModel;

namespace NokiaGadgets.Core;

public static class ListingCollectionReconciler
{
    public static void Reconcile<T>(
        ObservableCollection<T> current,
        IReadOnlyList<T> desired,
        Func<T, string> key,
        Action<T, T> update)
    {
        var wanted = new HashSet<string>(desired.Select(key), StringComparer.OrdinalIgnoreCase);
        for (var index = current.Count - 1; index >= 0; index--)
        {
            if (!wanted.Contains(key(current[index])))
            {
                current.RemoveAt(index);
            }
        }

        for (var index = 0; index < desired.Count; index++)
        {
            var incoming = desired[index];
            var incomingKey = key(incoming);
            var found = -1;
            for (var candidate = index; candidate < current.Count; candidate++)
            {
                if (string.Equals(key(current[candidate]), incomingKey, StringComparison.OrdinalIgnoreCase))
                {
                    found = candidate;
                    break;
                }
            }

            if (found < 0)
            {
                current.Insert(index, incoming);
                continue;
            }

            update(current[found], incoming);
            if (found != index)
            {
                current.Move(found, index);
            }
        }

        while (current.Count > desired.Count)
        {
            current.RemoveAt(current.Count - 1);
        }
    }
}
