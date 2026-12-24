using System;
using NokiaGadgets.Domain;

namespace NokiaGadgets.Uwp.ViewModels
{
    public sealed class MappedUuidViewModel
    {
        public MappedUuidViewModel(MappedUuid mapped)
        {
            Role = mapped.Role;
            Uuid = mapped.Uuid.ToString("D").ToUpperInvariant();
        }

        public string Role { get; }

        public string Uuid { get; }
    }
}
