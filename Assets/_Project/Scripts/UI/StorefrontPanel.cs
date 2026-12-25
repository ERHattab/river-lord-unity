using UnityEngine;
using UnityEngine.UI;
using RiverLord.Core;
using RiverLord.LiveOps;
using RiverLord.Monetization;

namespace RiverLord.UI
{
    /// <summary>
    /// Studio-framed Turkish Mağaza + Nehir Pass modal using 9-slice medieval stone/bronze UI.
    /// </summary>
    public sealed class StorefrontPanel : MonoBehaviour
    {
        private GameObject _storeRoot;
        private GameObject _passRoot;
        private Transform _list;
        private Text _passBody;
        private bool _built;

        public void EnsureBuilt(Transform canvas)
        {
            if (_built || canvas == null) return;
            _built = true;
            BuildStore(canvas);
            BuildPass(canvas);
        }

        public void ToggleStore()
        {
            EnsureBuilt(transform);
            if (_storeRoot == null) return;
            bool next = !_storeRoot.activeSelf;
            CloseAll();
            _storeRoot.SetActive(next);
            if (next)
            {
                _storeRoot.transform.SetAsLastSibling();
                RebuildOffers();
            }
        }

        public void TogglePass()
        {
            EnsureBuilt(transform);
            if (_passRoot == null) return;
            bool next = !_passRoot.activeSelf;
            CloseAll();
            _passRoot.SetActive(next);
            if (next)
            {
                _passRoot.transform.SetAsLastSibling();
                RefreshPass();
            }
        }

        public void CloseAll()
        {
            if (_storeRoot != null) _storeRoot.SetActive(false);
            if (_passRoot != null) _passRoot.SetActive(false);
        }

        private void BuildStore(Transform canvas)
        {
            _storeRoot = VillageUiKit.ModalBackdrop(canvas, "StorePanel", CloseAll);
            var card = VillageUiKit.StyledPanel(_storeRoot.transform, "Card", new Vector2(0.04f, 0.11f), new Vector2(0.96f, 0.89f), "panel_stone");
            VillageUiKit.HeaderRibbon(card.transform, "Header", new Vector2(0.04f, 0.89f), new Vector2(0.78f, 0.985f));
            VillageUiKit.Icon(card.transform, "ShopIcon", "shop", new Vector2(0.05f, 0.90f), new Vector2(0.12f, 0.975f));
            VillageUiKit.Label(card.transform, "StoreTitle", "Mağaza", 22, new Vector2(0.13f, 0.90f), new Vector2(0.70f, 0.97f), TextAnchor.MiddleLeft, VillageUiKit.Parchment);
            VillageUiKit.CloseButton(card.transform, "StoreClose", new Vector2(0.84f, 0.89f), new Vector2(0.96f, 0.985f), CloseAll);
            VillageUiKit.Button(card.transform, "StoreRestore", "Geri Yükle", new Vector2(0.05f, 0.82f), new Vector2(0.48f, 0.885f), () => StoreManager.Instance?.Restore(), VillageUiKit.Slate, 14);
            VillageUiKit.Button(card.transform, "StoreMonthly", "Kart Ödülü", new Vector2(0.52f, 0.82f), new Vector2(0.95f, 0.885f), () => StoreManager.Instance?.TryClaimMonthlyCard(), VillageUiKit.Gold, 14);

            var listPanel = VillageUiKit.StyledPanel(card.transform, "OfferList", new Vector2(0.04f, 0.04f), new Vector2(0.96f, 0.80f), "panel_inset");
            _list = listPanel.transform;
            _storeRoot.SetActive(false);
        }

        private void BuildPass(Transform canvas)
        {
            _passRoot = VillageUiKit.ModalBackdrop(canvas, "RiverPassPanel", CloseAll);
            var card = VillageUiKit.StyledPanel(_passRoot.transform, "Card", new Vector2(0.05f, 0.15f), new Vector2(0.95f, 0.85f), "panel_stone");
            VillageUiKit.HeaderRibbon(card.transform, "Header", new Vector2(0.04f, 0.87f), new Vector2(0.78f, 0.98f));
            VillageUiKit.Label(card.transform, "PassTitle", "Nehir Pass", 22, new Vector2(0.06f, 0.88f), new Vector2(0.70f, 0.96f), TextAnchor.MiddleLeft, VillageUiKit.Parchment);
            VillageUiKit.CloseButton(card.transform, "PassClose", new Vector2(0.84f, 0.87f), new Vector2(0.96f, 0.98f), CloseAll);
            _passBody = VillageUiKit.Label(card.transform, "PassBody", "", 16, new Vector2(0.06f, 0.30f), new Vector2(0.94f, 0.85f), TextAnchor.UpperLeft, VillageUiKit.Ink);
            VillageUiKit.Button(card.transform, "PassClaimFree", "Ücretsiz Ödül", new Vector2(0.06f, 0.17f), new Vector2(0.48f, 0.27f), ClaimFree, VillageUiKit.Green, 15);
            VillageUiKit.Button(card.transform, "PassClaimPremium", "Premium Ödül", new Vector2(0.52f, 0.17f), new Vector2(0.94f, 0.27f), ClaimPremium, VillageUiKit.Gold, 15);
            VillageUiKit.Button(card.transform, "PassBuy", "Nehir Pass Al", new Vector2(0.06f, 0.05f), new Vector2(0.94f, 0.15f), () => StoreManager.Instance?.Purchase(IAPCatalog.RiverPass, (_, __) => RefreshPass()), VillageUiKit.Wood, 17);
            _passRoot.SetActive(false);
        }

        private void RebuildOffers()
        {
            if (_list == null) return;
            VillageUiKit.ClearChildren(_list);

            int count = IAPCatalog.Products.Length;
            if (count == 0) return;
            for (int i = 0; i < count; i++)
            {
                var product = IAPCatalog.Products[i];
                float rowH = 1f / count;
                float yMax = 1f - i * rowH;
                float yMin = yMax - rowH + 0.012f;
                var row = VillageUiKit.StyledPanel(_list, "Offer_" + product.sku, new Vector2(0.015f, yMin), new Vector2(0.985f, yMax - 0.008f), "panel_stone");
                string extra = StoreManager.Instance != null && StoreManager.Instance.FirstDoubleAvailable(product.sku) ? "  · İlk alım 2x" : "";
                VillageUiKit.Label(row.transform, "OfferText", $"{product.titleTr}{extra}\n{product.descriptionTr}", 14, new Vector2(0.03f, 0.08f), new Vector2(0.68f, 0.92f), TextAnchor.MiddleLeft, VillageUiKit.Ink);
                string sku = product.sku;
                string price = StoreManager.Instance != null ? StoreManager.Instance.PriceLabel(sku) : $"${product.usdPrice:0.00}";
                VillageUiKit.Button(row.transform, "Buy", price, new Vector2(0.70f, 0.16f), new Vector2(0.97f, 0.84f), () =>
                {
                    StoreManager.Instance?.Purchase(sku, (_, __) => RebuildOffers());
                }, VillageUiKit.Green, 15);
            }
        }

        private void RefreshPass()
        {
            var pass = GameManager.Instance?.Pass;
            if (_passBody == null || pass == null) return;
            _passBody.text =
                $"Puan: {pass.TotalPoints}\nKademe: {pass.CurrentTier}/{NehirYoluPassManager.TotalTiers}\n" +
                $"Premium: {(pass.IsPremiumUnlocked ? "Açık" : "Kapalı")}\n\n" +
                "Ücretsiz hat herkese açık. Premium hat Nehir Pass ile açılır.\n" +
                "Ödül almak için aşağıdaki düğmelere dokun.";
        }

        private void ClaimFree()
        {
            var pass = GameManager.Instance?.Pass;
            if (pass == null) return;
            int tier = Mathf.Max(1, pass.CurrentTier);
            if (pass.TryClaimTier(tier, false)) GameEvents.RaiseToast($"Nehir Pass {tier}. ücretsiz ödül alındı.");
            else GameEvents.RaiseToast("Bu kademe henüz hazır değil veya alındı.");
            RefreshPass();
        }

        private void ClaimPremium()
        {
            var pass = GameManager.Instance?.Pass;
            if (pass == null) return;
            if (!pass.IsPremiumUnlocked)
            {
                GameEvents.RaiseToast("Premium hat için Nehir Pass gerekli.");
                return;
            }
            int tier = Mathf.Max(1, pass.CurrentTier);
            if (pass.TryClaimTier(tier, true)) GameEvents.RaiseToast($"Nehir Pass {tier}. premium ödül alındı.");
            else GameEvents.RaiseToast("Premium ödül henüz hazır değil veya alındı.");
            RefreshPass();
        }
    }
}
