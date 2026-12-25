using System;

namespace RiverLord.Monetization
{
    public interface IIapProvider
    {
        bool IsReady { get; }
        string ProviderNameTr { get; }
        void Initialize(Action<bool, string> onDone);
        void Purchase(string sku, Action<bool, string> onDone);
        void Restore(Action<bool, string> onDone);
        string GetLocalizedPrice(string sku);
    }
}
