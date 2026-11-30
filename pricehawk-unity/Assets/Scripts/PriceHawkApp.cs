using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace PriceHawk
{
    public partial class PriceHawkApp : MonoBehaviour
    {
        const string SaveKey = "pricehawk-v3";

        SaveData data = new SaveData();
        List<Product> products => data.products;
        List<PriceAlert> alerts => data.alerts;

        Canvas canvas;
        RectTransform body;
        ScrollRect mainScroll;
        RectTransform navBar;
        Text headerStatus;
        RectTransform toastRect;
        Text toastLabel;
        Image toastBg;
        Coroutine toastRoutine;

        string tab = "Dashboard";
        string selectedId = "15pm";
        string searchQuery = "";
        string homeCategory = "All";
        string alertFilter = "All";
        string newOrderCategory = "Electronics";
        string newOrderStore = "Amazon";
        string spendStoreFilter = "Amazon";
        string lastStoreSyncTime = "Just now";
        int range = 1;

        string draftTarget = "";
        string draftEmail = "";
        string draftOrderTitle = "";
        string draftOrderAmount = "";

        InputField targetInput;
        InputField emailInput;
        InputField orderTitleInput;
        InputField orderAmountInput;

        string scanMode = "barcode";
        string draftBarcode = "";
        string draftGeminiKey = "";
        string draftBackendUrl = "";
        bool scanBusy;
        string scanStatusMsg = "";
        string scanErrorMsg = "";
        BarcodeScanResult lastScanResult;
        WebCamTexture webCamTex;
        RawImage scanPreviewImage;
        InputField barcodeInput;
        InputField geminiKeyInput;
        InputField backendUrlInput;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            if (FindSceneObject<PriceHawkApp>() == null)
                new GameObject("PriceHawkApp").AddComponent<PriceHawkApp>();
        }

        void Awake()
        {
            Load();
            Build();
        }

        static T FindSceneObject<T>() where T : UnityEngine.Object
        {
#if UNITY_2023_1_OR_NEWER
            return FindFirstObjectByType<T>();
#else
            return FindObjectOfType<T>();
#endif
        }

        Product Selected => products.Find(p => p.id == selectedId) ?? products[0];

        void Load()
        {
            data.products = PriceHawkDefaults.CreateProducts();
            data.alerts = PriceHawkDefaults.CreateAlerts();
            data.orders = PriceHawkDefaults.CreateOrders();
            data.notifications = new List<AlertNotification>();
            data.userEmail = "student@campus.edu";
            data.monthlyBudget = 15000;
            data.lifetimeSaved = 6240;

            try
            {
                string json = PlayerPrefs.GetString(SaveKey, "");
                if (string.IsNullOrEmpty(json))
                {
                    draftEmail = data.userEmail;
                    return;
                }

                var saved = JsonUtility.FromJson<SaveData>(json);
                if (saved == null)
                {
                    draftEmail = data.userEmail;
                    return;
                }

                if (saved.products != null)
                {
                    foreach (var sp in saved.products)
                    {
                        var cur = products.Find(x => x.id == sp.id);
                        if (cur != null)
                        {
                            cur.price = sp.price;
                            cur.lowestEver = Mathf.Min(cur.lowestEver, sp.lowestEver > 0 ? sp.lowestEver : sp.price);
                            cur.highestEver = Mathf.Max(cur.highestEver, sp.highestEver > 0 ? sp.highestEver : cur.original);
                            cur.todayDrop = sp.todayDrop;
                            if (sp.amazonPrice > 0) cur.amazonPrice = sp.amazonPrice;
                            if (sp.flipkartPrice > 0) cur.flipkartPrice = sp.flipkartPrice;
                            if (sp.cromaPrice > 0) cur.cromaPrice = sp.cromaPrice;
                            if (sp.applePrice > 0) cur.applePrice = sp.applePrice;
                            if (!string.IsNullOrEmpty(sp.barcode)) cur.barcode = sp.barcode;
                            cur.watchlisted = sp.watchlisted;
                        }
                        else if (!string.IsNullOrEmpty(sp.id) && !string.IsNullOrEmpty(sp.name))
                        {
                            products.Add(sp);
                        }
                    }
                }
                if (saved.alerts != null) data.alerts = saved.alerts;
                if (saved.notifications != null) data.notifications = saved.notifications;
                if (saved.orders != null && saved.orders.Count > 0) data.orders = saved.orders;
                if (!string.IsNullOrEmpty(saved.userEmail)) data.userEmail = saved.userEmail;
                if (saved.monthlyBudget > 0) data.monthlyBudget = saved.monthlyBudget;
                if (saved.lifetimeSaved > 0) data.lifetimeSaved = saved.lifetimeSaved;
                if (!string.IsNullOrEmpty(saved.geminiApiKey)) data.geminiApiKey = saved.geminiApiKey;
                if (!string.IsNullOrEmpty(saved.backendBaseUrl)) data.backendBaseUrl = saved.backendBaseUrl;
            }
            catch (Exception e)
            {
                Debug.LogWarning("PriceHawk save could not be loaded: " + e.Message);
            }

            draftEmail = data.userEmail;
            draftGeminiKey = data.geminiApiKey ?? "";
            draftBackendUrl = data.backendBaseUrl ?? "";
        }

        void Save()
        {
            PlayerPrefs.SetString(SaveKey, JsonUtility.ToJson(data));
            PlayerPrefs.Save();
        }

        RectTransform safeRoot;
        Rect lastSafeArea;
        Vector2Int lastScreenSize;

        void Build()
        {
            if (FindSceneObject<Camera>() == null)
            {
                var camObj = new GameObject("Main Camera", typeof(Camera));
                camObj.tag = "MainCamera";
                var cam = camObj.GetComponent<Camera>();
                cam.clearFlags = CameraClearFlags.SolidColor;
                cam.backgroundColor = PriceHawkTheme.Bg;
            }

            if (FindSceneObject<EventSystem>() == null)
                new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));

            var root = new GameObject("PriceHawk Canvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvas = root.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;

            var scaler = root.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(900, 1600);
            scaler.matchWidthOrHeight = 0f;

            var outerBg = PriceHawkUI.Panel(root.transform, "OuterBackground", PriceHawkTheme.Surface).rectTransform;
            Stretch(outerBg, 0, 0, 0, 0);

            var bg = PriceHawkUI.Panel(outerBg, "Background", PriceHawkTheme.Bg).rectTransform;
            safeRoot = bg;
            ApplySafeArea();

            // Top Header
            var header = PriceHawkUI.Panel(bg, "Header", PriceHawkTheme.Surface).rectTransform;
            header.anchorMin = new Vector2(0, 1);
            header.anchorMax = new Vector2(1, 1);
            header.pivot = new Vector2(0.5f, 1);
            header.sizeDelta = new Vector2(0, 84);
            header.anchoredPosition = Vector2.zero;

            var headerBorder = PriceHawkUI.Panel(header, "HeaderBorder", PriceHawkTheme.Border).rectTransform;
            headerBorder.anchorMin = new Vector2(0, 0);
            headerBorder.anchorMax = new Vector2(1, 0);
            headerBorder.pivot = new Vector2(0.5f, 0);
            headerBorder.sizeDelta = new Vector2(0, 1);

            var hRow = PriceHawkUI.HStack(header, "HeaderRow", 12, TextAnchor.MiddleLeft, false);
            Stretch(hRow, 24, 10, 24, 10);

            var brandCol = PriceHawkUI.VStack(hRow, "BrandCol", 2);
            PriceHawkUI.SetLayout(brandCol, flexW: 1);
            PriceHawkUI.Label(brandCol, "PriceHawk", 22, PriceHawkTheme.Ink, FontStyle.Bold);
            PriceHawkUI.Label(brandCol, "Price Tracking  •  Alert System  •  Spend Analytics", 11, PriceHawkTheme.Muted);

            headerStatus = PriceHawkUI.Label(hRow, products.Count + " tracked", 13, PriceHawkTheme.Muted, FontStyle.Normal, TextAnchor.MiddleRight);
            PriceHawkUI.SetLayout(headerStatus, minW: 165);

            // Scrollable Body
            var scrollGo = new GameObject("ContentScroll", typeof(RectTransform), typeof(ScrollRect), typeof(Image), typeof(RectMask2D));
            scrollGo.transform.SetParent(bg, false);
            scrollGo.GetComponent<Image>().color = PriceHawkTheme.Bg;

            mainScroll = scrollGo.GetComponent<ScrollRect>();
            mainScroll.horizontal = false;
            mainScroll.vertical = true;
            mainScroll.movementType = ScrollRect.MovementType.Clamped;
            mainScroll.scrollSensitivity = 35f;

            var scrollRt = scrollGo.GetComponent<RectTransform>();
            Stretch(scrollRt, 0, 88, 0, 84);

            body = PriceHawkUI.Rect(scrollRt, "Content");
            body.anchorMin = new Vector2(0, 1);
            body.anchorMax = new Vector2(1, 1);
            body.pivot = new Vector2(0.5f, 1);
            body.anchoredPosition = Vector2.zero;
            body.sizeDelta = Vector2.zero;

            var bodyLayout = body.gameObject.AddComponent<VerticalLayoutGroup>();
            bodyLayout.padding = new RectOffset(20, 20, 18, 28);
            bodyLayout.spacing = 14;
            bodyLayout.childControlWidth = true;
            bodyLayout.childControlHeight = true;
            bodyLayout.childForceExpandWidth = true;
            bodyLayout.childForceExpandHeight = false;

            var csf = body.gameObject.AddComponent<ContentSizeFitter>();
            csf.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;
            csf.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            mainScroll.content = body;

            // Bottom Navigation Bar
            navBar = PriceHawkUI.Panel(bg, "Navigation", PriceHawkTheme.Surface).rectTransform;
            navBar.anchorMin = new Vector2(0, 0);
            navBar.anchorMax = new Vector2(1, 0);
            navBar.pivot = new Vector2(0.5f, 0);
            navBar.sizeDelta = new Vector2(0, 88);
            navBar.anchoredPosition = Vector2.zero;

            var navBorder = PriceHawkUI.Panel(navBar, "NavBorder", PriceHawkTheme.Border).rectTransform;
            navBorder.anchorMin = new Vector2(0, 1);
            navBorder.anchorMax = new Vector2(1, 1);
            navBorder.pivot = new Vector2(0.5f, 1);
            navBorder.sizeDelta = new Vector2(0, 1);

            // Toast Banner (hidden by default)
            toastBg = PriceHawkUI.Panel(bg, "Toast", PriceHawkTheme.Ink, PriceHawkUI.ButtonSprite);
            toastRect = toastBg.rectTransform;
            toastRect.anchorMin = new Vector2(0.5f, 1);
            toastRect.anchorMax = new Vector2(0.5f, 1);
            toastRect.pivot = new Vector2(0.5f, 1);
            toastRect.sizeDelta = new Vector2(720, 48);
            toastRect.anchoredPosition = new Vector2(0, -96);
            toastLabel = PriceHawkUI.Label(toastRect, "", 14, PriceHawkTheme.Cream, FontStyle.Bold, TextAnchor.MiddleCenter);
            Stretch(toastLabel.rectTransform, 18, 4, 18, 4);
            toastRect.gameObject.SetActive(false);

            Render();
        }

        void BuildNavBar()
        {
            foreach (Transform child in navBar)
            {
                if (child.name != "NavBorder")
                    Destroy(child.gameObject);
            }

            int hitAlertCount = alerts.FindAll(a => a.triggered).Count;
            int dropsToday = TodayDropsCount();
            if (headerStatus != null)
            {
                headerStatus.text = hitAlertCount > 0
                    ? hitAlertCount + " alert" + (hitAlertCount == 1 ? "" : "s") + " triggered"
                    : (dropsToday > 0 ? dropsToday + " drops today" : products.Count + " tracked");
                headerStatus.color = hitAlertCount > 0 ? PriceHawkTheme.Accent : (dropsToday > 0 ? PriceHawkTheme.Green : PriceHawkTheme.Muted);
            }

            var row = PriceHawkUI.HStack(navBar, "NavRow", 6, TextAnchor.MiddleCenter, true);
            Stretch(row, 10, 8, 10, 8);

            string[] tabs = { "Dashboard", "Scan", "Product View", "Price Alerts", "Spend Lens" };
            string[] shortLabels = { "Home", "Scan", "Product", "Alerts", "Spend" };

            for (int i = 0; i < tabs.Length; i++)
            {
                string t = tabs[i];
                bool isActive = tab == t;
                string label = t == "Price Alerts" && hitAlertCount > 0 ? "Alerts (" + hitAlertCount + ")" : shortLabels[i];

                var btn = PriceHawkUI.ActionButton(row, label, () => Show(t),
                    isActive ? PriceHawkTheme.AccentDim : PriceHawkTheme.Surface,
                    isActive ? PriceHawkTheme.Ink : PriceHawkTheme.Muted,
                    64, 13, false);
                PriceHawkUI.SetLayout(btn, minH: 64, prefH: 64);

                if (isActive)
                {
                    var indicator = PriceHawkUI.Panel(btn.transform, "ActiveBar", PriceHawkTheme.Accent).rectTransform;
                    indicator.anchorMin = new Vector2(0.2f, 1);
                    indicator.anchorMax = new Vector2(0.8f, 1);
                    indicator.pivot = new Vector2(0.5f, 1);
                    indicator.sizeDelta = new Vector2(0, 3);
                    indicator.anchoredPosition = Vector2.zero;
                }
            }
        }

        void Update()
        {
            if (Screen.safeArea != lastSafeArea || Screen.width != lastScreenSize.x || Screen.height != lastScreenSize.y)
                ApplySafeArea();

            if (tab == "Scan")
                UpdateScanCameraPreview();
        }

        void ApplySafeArea()
        {
            if (safeRoot == null) return;
            Rect sa = Screen.safeArea;
            lastSafeArea = sa;
            lastScreenSize = new Vector2Int(Screen.width, Screen.height);

            if (Screen.width <= 0 || Screen.height <= 0)
            {
                Stretch(safeRoot, 0, 0, 0, 0);
                return;
            }

            Vector2 min = sa.position;
            Vector2 max = sa.position + sa.size;
            min.x /= Screen.width;
            min.y /= Screen.height;
            max.x /= Screen.width;
            max.y /= Screen.height;

            safeRoot.anchorMin = min;
            safeRoot.anchorMax = max;
            safeRoot.offsetMin = Vector2.zero;
            safeRoot.offsetMax = Vector2.zero;
        }

        void Show(string t)
        {
            SyncDraftInputs();
            if (tab == "Scan" && t != "Scan") StopScanCamera();
            tab = t;
            Render();
            if (mainScroll != null) mainScroll.verticalNormalizedPosition = 1f;
            if (t == "Scan" && (webCamTex == null || !webCamTex.isPlaying))
                StartCoroutine(StartScanCameraCoroutine());
        }

        void OnDestroy()
        {
            StopScanCamera();
        }

        void SyncDraftInputs()
        {
            if (targetInput != null) draftTarget = targetInput.text;
            if (emailInput != null) draftEmail = emailInput.text;
            if (orderTitleInput != null) draftOrderTitle = orderTitleInput.text;
            if (orderAmountInput != null) draftOrderAmount = orderAmountInput.text;
            if (barcodeInput != null) draftBarcode = barcodeInput.text;
            if (geminiKeyInput != null) draftGeminiKey = geminiKeyInput.text;
            if (backendUrlInput != null) draftBackendUrl = backendUrlInput.text;
        }

        void Render()
        {
            foreach (Transform child in body)
                Destroy(child.gameObject);

            targetInput = null;
            emailInput = null;
            orderTitleInput = null;
            orderAmountInput = null;
            barcodeInput = null;
            geminiKeyInput = null;
            backendUrlInput = null;

            BuildNavBar();

            switch (tab)
            {
                case "Dashboard":
                    RenderDashboard();
                    break;
                case "Scan":
                    RenderScan();
                    break;
                case "Product View":
                    RenderProduct();
                    break;
                case "Price Alerts":
                    RenderAlerts();
                    break;
                default:
                    RenderSpend();
                    break;
            }

            LayoutRebuilder.ForceRebuildLayoutImmediate(body);
        }

        List<Product> GetFilteredProducts()
        {
            var list = new List<Product>();
            string q = string.IsNullOrEmpty(searchQuery) ? "" : searchQuery.Trim().ToLowerInvariant();

            foreach (var p in products)
            {
                if (homeCategory == "Today's Drops" && p.todayDrop <= 0) continue;
                if (homeCategory == "Watchlist" && !p.watchlisted) continue;
                if (homeCategory == "Phones" && p.category != "Phones") continue;
                if (homeCategory == "Audio" && p.category != "Audio") continue;
                if (homeCategory == "Laptops" && p.category != "Laptops") continue;
                if (homeCategory == "Top Drops" && p.DiscountPercent < 15) continue;

                if (q.Length > 0 &&
                    !p.name.ToLowerInvariant().Contains(q) &&
                    !p.subtitle.ToLowerInvariant().Contains(q) &&
                    !p.category.ToLowerInvariant().Contains(q))
                    continue;

                list.Add(p);
            }

            if (homeCategory == "Top Drops")
                list.Sort((a, b) => b.DiscountPercent.CompareTo(a.DiscountPercent));
            else if (homeCategory == "Today's Drops")
                list.Sort((a, b) => b.todayDrop.CompareTo(a.todayDrop));

            return list;
        }

        int TodayDropsCount()
        {
            int count = 0;
            foreach (var p in products)
                if (p.todayDrop > 0) count++;
            return count;
        }

        int TodayMaxDrop()
        {
            int max = 0;
            foreach (var p in products)
                if (p.todayDrop > max) max = p.todayDrop;
            return max;
        }

        int TotalMonthlySpend()
        {
            int sum = 0;
            foreach (var o in data.orders) sum += o.amount;
            return sum;
        }

        int TotalAmazonSpend()
        {
            int sum = 0;
            foreach (var o in data.orders)
                if (o.store == "Amazon") sum += o.amount;
            return sum;
        }

        int[] History(Product p)
        {
            int count = new[] { 15, 24, 30, 40 }[range];
            float start = range == 0 ? 1.04f : range == 1 ? 1.09f : range == 2 ? 1.15f : (float)p.highestEver / Mathf.Max(1, p.price);
            int seed = Mathf.Abs(p.id.GetHashCode()) % 97;
            var a = new int[count];
            for (int i = 0; i < count; i++)
            {
                float t = i / (float)(count - 1);
                float baseVal = p.price * (start + (1f - start) * Mathf.Pow(t, 0.72f));
                float wave = Mathf.Sin((i + seed) * 0.65f) * p.price * 0.015f + Mathf.Cos((i + seed) * 0.35f) * p.price * 0.01f;
                int val = Mathf.RoundToInt((baseVal + wave * (1f - t * 0.7f)) / 100f) * 100;
                a[i] = Mathf.Clamp(val, p.lowestEver, Mathf.Max(p.original, p.highestEver));
            }
            a[count - 1] = p.price;
            return a;
        }

        static bool IsValidEmail(string email)
        {
            if (string.IsNullOrWhiteSpace(email)) return false;
            string trimmed = email.Trim();
            if (trimmed.Contains(" ")) return false;
            int at = trimmed.IndexOf('@');
            if (at <= 0 || at != trimmed.LastIndexOf('@')) return false;
            int dot = trimmed.IndexOf('.', at + 2);
            return dot > at + 1 && dot < trimmed.Length - 1;
        }

        void AddAlert()
        {
            int t;
            var p = Selected;
            string targetText = targetInput != null ? targetInput.text.Trim() : draftTarget.Trim();
            string emailText = emailInput != null ? emailInput.text.Trim() : draftEmail.Trim();

            if (!int.TryParse(targetText, out t) || t <= 0)
            {
                ShowToast("Enter a valid target price", PriceHawkTheme.Warn);
                return;
            }
            if (t >= p.price)
            {
                ShowToast("Pick a target below " + PriceHawkTheme.Inr(p.price), PriceHawkTheme.Orange);
                return;
            }
            if (!IsValidEmail(emailText))
            {
                ShowToast("Enter a valid email address for notifications", PriceHawkTheme.Warn);
                return;
            }

            data.userEmail = emailText;
            draftEmail = emailText;
            draftTarget = "";

            alerts.Insert(0, new PriceAlert
            {
                id = Guid.NewGuid().ToString(),
                productId = p.id,
                target = t,
                email = emailText,
                triggered = false,
                createdAt = DateTime.Now.ToString("MMM dd")
            });
            Save();
            Render();
            ShowToast("Alert set for " + p.name + " at " + PriceHawkTheme.Inr(t) + " -> " + emailText, PriceHawkTheme.Green);
        }

        void DropPrice(Product p, int amount)
        {
            int oldPrice = p.price;
            string best = p.BestStoreName;
            int newTarget = Mathf.Max(1000, p.price - amount);

            if (best == "Amazon") p.amazonPrice = newTarget;
            else if (best == "Flipkart") p.flipkartPrice = newTarget;
            else if (best == "Croma") p.cromaPrice = newTarget;
            else p.amazonPrice = newTarget;

            p.amazonPrice = Mathf.Min(p.amazonPrice, newTarget + 500);
            p.flipkartPrice = Mathf.Min(p.flipkartPrice, newTarget + 1100);
            p.cromaPrice = Mathf.Min(p.cromaPrice, newTarget + 1800);
            p.SyncBestPrice();

            int actualDrop = Mathf.Max(0, oldPrice - p.price);
            p.todayDrop += actualDrop;
            data.lifetimeSaved += Mathf.RoundToInt(actualDrop * 0.25f);

            int hits = CheckAlertsForProduct(p);
            Save();
            Render();

            if (hits > 0)
            {
                var latest = data.notifications.Count > 0 ? data.notifications[0] : null;
                string emailMsg = latest != null && !string.IsNullOrEmpty(latest.email) ? " (" + latest.email + ")" : "";
                ShowToast("EMAIL ALERT SENT" + emailMsg + ": " + p.name + " hit " + PriceHawkTheme.Inr(p.price) + "!", PriceHawkTheme.Green);
            }
            else
            {
                ShowToast(p.name + " dropped " + PriceHawkTheme.Inr(actualDrop) + " to " + PriceHawkTheme.Inr(p.price), PriceHawkTheme.Blue);
            }
        }

        void RefreshLiveStores(Product p)
        {
            int oldPrice = p.price;
            int baseP = Mathf.Max(1000, p.price);
            p.amazonPrice = Mathf.Clamp(Mathf.RoundToInt((baseP + UnityEngine.Random.Range(-2, 3) * 500) / 100f) * 100, 1000, p.applePrice);
            p.flipkartPrice = Mathf.Clamp(Mathf.RoundToInt((baseP + UnityEngine.Random.Range(-2, 3) * 500) / 100f) * 100, 1000, p.applePrice);
            p.cromaPrice = Mathf.Clamp(Mathf.RoundToInt((baseP + UnityEngine.Random.Range(-1, 4) * 500) / 100f) * 100, 1000, p.applePrice);
            p.SyncBestPrice();

            if (p.price < oldPrice)
                p.todayDrop += (oldPrice - p.price);

            lastStoreSyncTime = DateTime.Now.ToString("HH:mm:ss");
            int hits = CheckAlertsForProduct(p);
            Save();
            Render();

            if (hits > 0)
                ShowToast("Live price drop triggered " + hits + " email alert(s)!", PriceHawkTheme.Green);
            else
                ShowToast("Live store quotes refreshed (" + p.BestStoreName + " lowest at " + PriceHawkTheme.Inr(p.price) + ")", PriceHawkTheme.Blue);
        }

        void SimulateMarketTick()
        {
            int hits = 0;
            foreach (var p in products)
            {
                int oldPrice = p.price;
                p.amazonPrice = Mathf.Clamp(p.amazonPrice + UnityEngine.Random.Range(-3, 2) * 500, 1000, p.applePrice);
                p.flipkartPrice = Mathf.Clamp(p.flipkartPrice + UnityEngine.Random.Range(-3, 2) * 500, 1000, p.applePrice);
                p.cromaPrice = Mathf.Clamp(p.cromaPrice + UnityEngine.Random.Range(-2, 2) * 500, 1000, p.applePrice);
                p.SyncBestPrice();

                if (p.price < oldPrice)
                    p.todayDrop += (oldPrice - p.price);

                hits += CheckAlertsForProduct(p);
            }
            lastStoreSyncTime = DateTime.Now.ToString("HH:mm:ss");
            Save();
            Render();
            ShowToast(hits > 0 ? "Market tick: " + hits + " email alert(s) triggered!" : "Market prices updated across Amazon, Flipkart & Croma", hits > 0 ? PriceHawkTheme.Green : PriceHawkTheme.Blue);
        }

        int CheckAlertsForProduct(Product p)
        {
            int hits = 0;
            string nowTime = DateTime.Now.ToString("MMM dd, HH:mm");
            foreach (var a in alerts)
            {
                if (!a.triggered && a.productId == p.id && p.price <= a.target)
                {
                    a.triggered = true;
                    a.triggeredAt = nowTime;
                    a.triggeredPrice = p.price;
                    hits++;

                    string recipient = string.IsNullOrEmpty(a.email) ? data.userEmail : a.email;
                    data.notifications.Insert(0, new AlertNotification
                    {
                        id = Guid.NewGuid().ToString(),
                        productId = p.id,
                        productName = p.name,
                        email = recipient,
                        targetPrice = a.target,
                        currentPrice = p.price,
                        sentAt = nowTime
                    });
                    if (data.notifications.Count > 20)
                        data.notifications.RemoveRange(20, data.notifications.Count - 20);

                    Debug.Log("Price alert email sent to " + recipient + ": " + p.name + " is now " + PriceHawkTheme.Inr(p.price) + " (target " + PriceHawkTheme.Inr(a.target) + ")");
                }
            }
            return hits;
        }

        void ResetPrices()
        {
            var defaults = PriceHawkDefaults.CreateProducts();
            foreach (var p in products)
            {
                var def = defaults.Find(x => x.id == p.id);
                if (def != null)
                {
                    p.price = def.price;
                    p.lowestEver = def.lowestEver;
                    p.highestEver = def.highestEver;
                    p.todayDrop = def.todayDrop;
                    p.amazonPrice = def.amazonPrice;
                    p.flipkartPrice = def.flipkartPrice;
                    p.cromaPrice = def.cromaPrice;
                    p.applePrice = def.applePrice;
                }
            }
            foreach (var a in alerts)
            {
                a.triggered = false;
                a.triggeredAt = "";
                a.triggeredPrice = 0;
            }
            data.notifications.Clear();
            lastStoreSyncTime = "Just now";
            Save();
            Render();
            ShowToast("All prices reset to baseline", PriceHawkTheme.Orange);
        }

        void LogOrder(string title, string store, string category, int amount)
        {
            data.orders.Insert(0, new SpendOrder
            {
                id = Guid.NewGuid().ToString(),
                title = title,
                store = store,
                category = category,
                amount = amount,
                date = "Today"
            });
            Save();
            Render();
            ShowToast("Logged " + title + " (" + PriceHawkTheme.Inr(amount) + ")", PriceHawkTheme.Green);
        }

        void ShowToast(string message, Color accentColor)
        {
            Debug.Log("[PriceHawk] " + message);
            if (toastRect == null || toastLabel == null) return;

            toastLabel.text = message;
            toastLabel.color = PriceHawkTheme.Cream;
            toastBg.color = accentColor == PriceHawkTheme.Warn ? PriceHawkTheme.Warn : PriceHawkTheme.Ink;
            toastRect.gameObject.SetActive(true);

            if (toastRoutine != null) StopCoroutine(toastRoutine);
            toastRoutine = StartCoroutine(HideToastAfterDelay(2.6f));
        }

        IEnumerator HideToastAfterDelay(float seconds)
        {
            yield return new WaitForSeconds(seconds);
            if (toastRect != null) toastRect.gameObject.SetActive(false);
        }

        static int Min(int[] a) { int v = int.MaxValue; foreach (int x in a) v = Mathf.Min(v, x); return v; }
        static int Max(int[] a) { int v = int.MinValue; foreach (int x in a) v = Mathf.Max(v, x); return v; }
        static int Avg(int[] a) { long s = 0; foreach (int x in a) s += x; return a.Length > 0 ? (int)(s / a.Length) : 0; }

        static void Stretch(RectTransform r, int l, int b, int rr, int t)
        {
            r.anchorMin = Vector2.zero;
            r.anchorMax = Vector2.one;
            r.offsetMin = new Vector2(l, b);
            r.offsetMax = new Vector2(-rr, -t);
        }
    }
}
