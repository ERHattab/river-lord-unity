using UnityEngine;
using UnityEngine.UI;
using RiverLord.Core;
using RiverLord.LiveOps;
using RiverLord.Monetization;

namespace RiverLord.UI
{
    /// <summary>
    /// Spacious Turkish Mağaza + Nehir Pass panel. Every button performs a real action.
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
            if (next) RebuildOffers();
        }

        public void TogglePass()
        {
            EnsureBuilt(transform);
            if (_passRoot == null) return;
            bool next = !_passRoot.activeSelf;
            CloseAll();
            _passRoot.SetActive(next);
            if (next) RefreshPass();
        }

        public void CloseAll()
        {
            if (_storeRoot != null) _storeRoot.SetActive(false);
            if (_passRoot != null) _passRoot.SetActive(false);
        }

        private void BuildStore(Transform canvas)
        {
            _storeRoot = MakePanel(canvas, "StorePanel", new Vector2(0.05f, 0.14f), new Vector2(0.95f, 0.86f));
            MakeLabel(_storeRoot.transform, "StoreTitle", "Mağaza", 24, new Vector2(0.06f, 0.90f), new Vector2(0.70f, 0.98f));
            MakeButton(_storeRoot.transform, "StoreClose", "Kapat", new Vector2(0.74f, 0.90f), new Vector2(0.96f, 0.98f), CloseAll);
            MakeButton(_storeRoot.transform, "StoreRestore", "Geri Yükle", new Vector2(0.06f, 0.82f), new Vector2(0.48f, 0.89f), () => StoreManager.Instance?.Restore());
            MakeButton(_storeRoot.transform, "StoreMonthly", "Kart Ödülü", new Vector2(0.52f, 0.82f), new Vector2(0.94f, 0.89f), () => StoreManager.Instance?.TryClaimMonthlyCard());

            var listGo = new GameObject("OfferList", typeof(RectTransform));
            listGo.transform.SetParent(_storeRoot.transform, false);
            var lRect = listGo.GetComponent<RectTransform>();
            lRect.anchorMin = new Vector2(0.05f, 0.04f);
            lRect.anchorMax = new Vector2(0.95f, 0.80f);
            lRect.offsetMin = Vector2.zero;
            lRect.offsetMax = Vector2.zero;
            _list = listGo.transform;
            _storeRoot.SetActive(false);
        }

        private void BuildPass(Transform canvas)
        {
            _passRoot = MakePanel(canvas, "RiverPassPanel", new Vector2(0.06f, 0.16f), new Vector2(0.94f, 0.84f));
            MakeLabel(_passRoot.transform, "PassTitle", "Nehir Pass", 24, new Vector2(0.06f, 0.88f), new Vector2(0.70f, 0.97f));
            MakeButton(_passRoot.transform, "PassClose", "Kapat", new Vector2(0.74f, 0.88f), new Vector2(0.96f, 0.97f), CloseAll);
            _passBody = MakeLabel(_passRoot.transform, "PassBody", "", 16, new Vector2(0.08f, 0.28f), new Vector2(0.92f, 0.86f));
            MakeButton(_passRoot.transform, "PassClaimFree", "Ücretsiz Ödül", new Vector2(0.08f, 0.16f), new Vector2(0.48f, 0.26f), ClaimFree);
            MakeButton(_passRoot.transform, "PassClaimPremium", "Premium Ödül", new Vector2(0.52f, 0.16f), new Vector2(0.92f, 0.26f), ClaimPremium);
            MakeButton(_passRoot.transform, "PassBuy", "Nehir Pass Al", new Vector2(0.08f, 0.05f), new Vector2(0.92f, 0.14f), () => StoreManager.Instance?.Purchase(IAPCatalog.RiverPass, (_, __) => RefreshPass()));
            _passRoot.SetActive(false);
        }

        private void RebuildOffers()
        {
            if (_list == null) return;
            for (int i = _list.childCount - 1; i >= 0; i--) Destroy(_list.GetChild(i).gameObject);

            int count = IAPCatalog.Products.Length;
            for (int i = 0; i < count; i++)
            {
                var product = IAPCatalog.Products[i];
                float rowH = 1f / count;
                float yMax = 1f - i * rowH;
                float yMin = yMax - rowH + 0.008f;
                var row = MakePanel(_list, "Offer_" + product.sku, new Vector2(0f, yMin), new Vector2(1f, yMax - 0.006f));
                string extra = StoreManager.Instance != null && StoreManager.Instance.FirstDoubleAvailable(product.sku) ? "  · İlk alım 2x" : "";
                MakeLabel(row.transform, "OfferText", $"{product.titleTr}{extra}\n{product.descriptionTr}", 13, new Vector2(0.03f, 0.08f), new Vector2(0.68f, 0.92f));
                string sku = product.sku;
                string price = StoreManager.Instance != null ? StoreManager.Instance.PriceLabel(sku) : $"${product.usdPrice:0.00}";
                MakeButton(row.transform, "Buy", price, new Vector2(0.70f, 0.18f), new Vector2(0.97f, 0.82f), () =>
                {
                    StoreManager.Instance?.Purchase(sku, (_, __) => RebuildOffers());
                });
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

        private static GameObject MakePanel(Transform parent, string name, Vector2 min, Vector2 max)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            var rect = go.GetComponent<RectTransform>();
            rect.anchorMin = min;
            rect.anchorMax = max;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
            go.GetComponent<Image>().color = new Color(0.09f, 0.08f, 0.06f, 0.96f);
            return go;
        }

        private static Text MakeLabel(Transform parent, string name, string text, int size, Vector2 min, Vector2 max)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Text));
            go.transform.SetParent(parent, false);
            var rect = go.GetComponent<RectTransform>();
            rect.anchorMin = min;
            rect.anchorMax = max;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
            var txt = go.GetComponent<Text>();
            txt.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            txt.fontSize = size;
            txt.color = new Color(0.86f, 0.78f, 0.56f);
            txt.alignment = TextAnchor.UpperLeft;
            txt.horizontalOverflow = HorizontalWrapMode.Wrap;
            txt.text = text;
            txt.raycastTarget = false;
            return txt;
        }

        private static void MakeButton(Transform parent, string name, string label, Vector2 min, Vector2 max, UnityEngine.Events.UnityAction action)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button));
            go.transform.SetParent(parent, false);
            var rect = go.GetComponent<RectTransform>();
            rect.anchorMin = min;
            rect.anchorMax = max;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
            go.GetComponent<Image>().color = new Color(0.40f, 0.27f, 0.10f, 0.96f);
            go.GetComponent<Button>().onClick.AddListener(action);
            var txt = MakeLabel(go.transform, "Label", label, 15, Vector2.zero, Vector2.one);
            txt.alignment = TextAnchor.MiddleCenter;
        }
    }
}
