using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;
#if UNITY_ANDROID
using UnityEngine.Android;
#endif

namespace PriceHawk
{
    public partial class PriceHawkApp
    {
        void RenderScan()
        {
            // Header + Mode Switcher
            var headerCard = PriceHawkUI.Card(body, "ScanHeaderCard", 20, 12);
            var titleRow = PriceHawkUI.HStack(headerCard, "ScanTitleRow", 10, TextAnchor.MiddleLeft, false);
            var titleCol = PriceHawkUI.VStack(titleRow, "ScanTitleCol", 2);
            PriceHawkUI.SetLayout(titleCol, flexW: 1);
            PriceHawkUI.Label(titleCol, "Barcode & AR Scanner", 22, PriceHawkTheme.Ink, FontStyle.Bold);
            PriceHawkUI.Label(titleCol, "Scan barcodes, snap products, and fetch live backend prices", 13, PriceHawkTheme.Muted);

            var modeRow = PriceHawkUI.HStack(headerCard, "ScanModeRow", 8, TextAnchor.MiddleLeft, true);
            bool isBarcode = scanMode == "barcode";
            PriceHawkUI.ActionButton(modeRow, "Barcode", () =>
            {
                scanMode = "barcode";
                scanErrorMsg = "";
                Render();
            }, isBarcode ? PriceHawkTheme.Accent : PriceHawkTheme.Surface2, isBarcode ? PriceHawkTheme.Cream : PriceHawkTheme.Ink, 40, 13, true);

            PriceHawkUI.ActionButton(modeRow, "AR Object", () =>
            {
                scanMode = "ar";
                scanErrorMsg = "";
                Render();
            }, !isBarcode ? PriceHawkTheme.Accent : PriceHawkTheme.Surface2, !isBarcode ? PriceHawkTheme.Cream : PriceHawkTheme.Ink, 40, 13, true);

            // Live Camera Viewfinder Card
            var camCard = PriceHawkUI.Card(body, "CameraCard", 12, 10);
            var camFrame = PriceHawkUI.Panel(camCard, "CameraFrame", PriceHawkTheme.Ink, PriceHawkUI.CardSprite);
            camFrame.gameObject.AddComponent<RectMask2D>();
            PriceHawkUI.SetLayout(camFrame, minH: 300, prefH: 300);

            var camPreviewGo = new GameObject("CameraPreview", typeof(RectTransform), typeof(RawImage));
            camPreviewGo.transform.SetParent(camFrame.transform, false);
            scanPreviewImage = camPreviewGo.GetComponent<RawImage>();
            var camRt = scanPreviewImage.rectTransform;
            Stretch(camRt, 0, 0, 0, 0);

            if (webCamTex != null && webCamTex.isPlaying)
            {
                scanPreviewImage.texture = webCamTex;
                scanPreviewImage.color = Color.white;
                UpdateScanCameraPreview();
            }
            else
            {
                scanPreviewImage.color = new Color(0.11f, 0.10f, 0.09f, 1f);
                var placeholder = PriceHawkUI.VStack(camFrame.transform, "CamPlaceholder", 6);
                var prt = placeholder;
                prt.anchorMin = new Vector2(0.1f, 0.25f);
                prt.anchorMax = new Vector2(0.9f, 0.75f);
                prt.offsetMin = Vector2.zero;
                prt.offsetMax = Vector2.zero;
                PriceHawkUI.Label(placeholder, "Camera Preview Off", 17, PriceHawkTheme.Cream, FontStyle.Bold, TextAnchor.MiddleCenter);
                PriceHawkUI.Label(placeholder, "Tap Start Camera to scan live, or enter any barcode below.", 13, new Color(0.85f, 0.82f, 0.78f, 0.9f), FontStyle.Normal, TextAnchor.MiddleCenter);
            }

            // Reticle overlay
            var reticle = PriceHawkUI.Panel(camFrame.transform, "Reticle", new Color(0.784f, 0.294f, 0.192f, 0.14f), PriceHawkUI.ButtonSprite);
            var rrt = reticle.rectTransform;
            rrt.anchorMin = new Vector2(0.5f, 0.5f);
            rrt.anchorMax = new Vector2(0.5f, 0.5f);
            rrt.pivot = new Vector2(0.5f, 0.5f);
            rrt.sizeDelta = isBarcode ? new Vector2(360, 140) : new Vector2(260, 200);
            if (isBarcode)
            {
                var scanLine = PriceHawkUI.Panel(rrt, "ScanLine", PriceHawkTheme.Accent).rectTransform;
                scanLine.anchorMin = new Vector2(0.06f, 0.5f);
                scanLine.anchorMax = new Vector2(0.94f, 0.5f);
                scanLine.sizeDelta = new Vector2(0, 3);
            }

            var camBtnRow = PriceHawkUI.HStack(camCard, "CamBtnRow", 10, TextAnchor.MiddleLeft, true);
            bool camRunning = webCamTex != null && webCamTex.isPlaying;
            PriceHawkUI.ActionButton(camBtnRow, camRunning ? "Stop Camera" : "Start Camera", () =>
            {
                if (camRunning)
                {
                    StopScanCamera();
                    Render();
                }
                else
                {
                    StartCoroutine(StartScanCameraCoroutine());
                }
            }, PriceHawkTheme.Surface2, PriceHawkTheme.Ink, 50, 14, false, PriceHawkTheme.Border);

            PriceHawkUI.ActionButton(camBtnRow, isBarcode ? "Snap Barcode" : "Snap Object", () =>
            {
                CaptureAndAnalyzeFrame();
            }, PriceHawkTheme.Accent, PriceHawkTheme.Cream, 50, 14);

            // Manual Barcode Entry Card
            var lookupCard = PriceHawkUI.Card(body, "BarcodeLookupCard", 18, 12);
            PriceHawkUI.Label(lookupCard, "Manual Barcode Lookup (EAN / UPC)", 16, PriceHawkTheme.Ink, FontStyle.Bold);
            PriceHawkUI.Label(lookupCard, "Checks your tracked catalog, custom backend (if set), UPCitemdb, and Gemini AI.", 12, PriceHawkTheme.Muted);

            var inputRow = PriceHawkUI.HStack(lookupCard, "BarcodeInputRow", 8, TextAnchor.MiddleLeft, false);
            barcodeInput = PriceHawkUI.Input(inputRow, "Barcode digits (e.g. 0195949048326)", draftBarcode, InputField.ContentType.IntegerNumber, 48);
            PriceHawkUI.SetLayout(barcodeInput.transform.parent, flexW: 1, minH: 48, prefH: 48);

            var lookupBtn = PriceHawkUI.ActionButton(inputRow, scanBusy ? "Working..." : "Lookup", () =>
            {
                if (!scanBusy) LookupBarcode();
            }, PriceHawkTheme.Ink, PriceHawkTheme.Cream, 48, 14);
            PriceHawkUI.SetLayout(lookupBtn, minW: 100, prefW: 100, minH: 48, prefH: 48, flexW: 0);

            // Quick test barcode chips
            var chipRow = PriceHawkUI.HStack(lookupCard, "SampleBarcodes", 6, TextAnchor.MiddleLeft, true);
            PriceHawkUI.ActionButton(chipRow, "15 Pro Max", () => LookupBarcode("0195949048326"), PriceHawkTheme.Surface2, PriceHawkTheme.Ink, 36, 12, true, PriceHawkTheme.Border);
            PriceHawkUI.ActionButton(chipRow, "iPhone 15", () => LookupBarcode("0195949035968"), PriceHawkTheme.Surface2, PriceHawkTheme.Ink, 36, 12, true, PriceHawkTheme.Border);
            PriceHawkUI.ActionButton(chipRow, "Sony XM5", () => LookupBarcode("4548736132566"), PriceHawkTheme.Surface2, PriceHawkTheme.Ink, 36, 12, true, PriceHawkTheme.Border);

            // Status / Error Feedback
            if (scanBusy && !string.IsNullOrEmpty(scanStatusMsg))
            {
                var busyWell = PriceHawkUI.Well(body, "ScanBusyWell", 16, 6, PriceHawkTheme.AccentDim);
                PriceHawkUI.Label(busyWell, scanStatusMsg, 14, PriceHawkTheme.Accent, FontStyle.Bold);
            }
            else if (!string.IsNullOrEmpty(scanErrorMsg))
            {
                var errWell = PriceHawkUI.Well(body, "ScanErrWell", 16, 6, PriceHawkTheme.WarnDim);
                PriceHawkUI.Label(errWell, scanErrorMsg, 13, PriceHawkTheme.Warn, FontStyle.Bold);
            }

            // Scan Result Card
            if (lastScanResult != null)
            {
                RenderScanResultCard(lastScanResult);
            }

            // Backend & AI Configuration Card
            var cfgCard = PriceHawkUI.Card(body, "BackendConfigCard", 20, 10);
            PriceHawkUI.Label(cfgCard, "Backend & AI Configuration", 16, PriceHawkTheme.Ink, FontStyle.Bold);
            PriceHawkUI.Label(cfgCard, "UPCitemdb works without a key. Add a Gemini API key for live camera barcode/object reading and INR pricing, or point to your own backend URL.", 12, PriceHawkTheme.Muted);

            geminiKeyInput = PriceHawkUI.Input(cfgCard, "Gemini API Key (optional, saved locally)", draftGeminiKey, InputField.ContentType.Password, 44);
            backendUrlInput = PriceHawkUI.Input(cfgCard, "Custom Backend URL (optional, e.g. http://localhost:3000)", draftBackendUrl, InputField.ContentType.Standard, 44);

            PriceHawkUI.ActionButton(cfgCard, "Save Backend Settings", () =>
            {
                SyncDraftInputs();
                data.geminiApiKey = (draftGeminiKey ?? "").Trim();
                data.backendBaseUrl = (draftBackendUrl ?? "").Trim();
                Save();
                ShowToast("Backend & AI settings saved", PriceHawkTheme.Green);
                Render();
            }, PriceHawkTheme.Surface2, PriceHawkTheme.Ink, 42, 13, false, PriceHawkTheme.Border);
        }

        void RenderScanResultCard(BarcodeScanResult res)
        {
            var card = PriceHawkUI.Card(body, "ScanResultCard", 20, 12, PriceHawkTheme.Surface, PriceHawkTheme.Accent);
            var topRow = PriceHawkUI.HStack(card, "ResultTopRow", 8, TextAnchor.MiddleLeft, false);
            var badgeRow = PriceHawkUI.HStack(topRow, "ResultBadges", 6, TextAnchor.MiddleLeft, false);
            PriceHawkUI.SetLayout(badgeRow, flexW: 1);

            string sourceTag = string.IsNullOrEmpty(res.source) ? "LIVE" : res.source.ToUpperInvariant();
            PriceHawkUI.Badge(badgeRow, sourceTag, PriceHawkTheme.Cream, PriceHawkTheme.Accent, 11);
            if (!string.IsNullOrEmpty(res.barcode))
                PriceHawkUI.Badge(badgeRow, "EAN " + res.barcode, PriceHawkTheme.Ink, PriceHawkTheme.Surface2, 11);
            if (!string.IsNullOrEmpty(res.confidence))
                PriceHawkUI.Badge(badgeRow, res.confidence + " confidence", PriceHawkTheme.Green, PriceHawkTheme.GreenDim, 11);

            PriceHawkUI.Label(card, res.name, 20, PriceHawkTheme.Ink, FontStyle.Bold);
            PriceHawkUI.Label(card, (string.IsNullOrEmpty(res.brand) ? res.category : res.brand + "  •  " + res.category), 13, PriceHawkTheme.Muted);

            var priceWell = PriceHawkUI.Well(card, "ScanPriceWell", 14, 8, PriceHawkTheme.Surface2);
            var priceRow = PriceHawkUI.HStack(priceWell, "ScanPriceRow", 12, TextAnchor.MiddleLeft, true);

            var curCol = PriceHawkUI.VStack(priceRow, "CurCol", 2);
            PriceHawkUI.Label(curCol, "CURRENT BEST", 10, PriceHawkTheme.Muted, FontStyle.Bold);
            PriceHawkUI.Label(curCol, PriceHawkTheme.Inr(res.currentPrice), 22, PriceHawkTheme.Ink, FontStyle.Bold);

            var lowCol = PriceHawkUI.VStack(priceRow, "LowCol", 2);
            PriceHawkUI.Label(lowCol, "1Y LOW", 10, PriceHawkTheme.Muted, FontStyle.Bold);
            PriceHawkUI.Label(lowCol, PriceHawkTheme.Inr(res.lowPrice), 16, PriceHawkTheme.Green, FontStyle.Bold);

            var storeCol = PriceHawkUI.VStack(priceRow, "StoreCol", 2);
            PriceHawkUI.Label(storeCol, "CHEAPEST STORE", 10, PriceHawkTheme.Muted, FontStyle.Bold);
            PriceHawkUI.Label(storeCol, string.IsNullOrEmpty(res.cheapestStore) ? "Amazon" : res.cheapestStore, 16, PriceHawkTheme.Accent, FontStyle.Bold);

            if (!string.IsNullOrEmpty(res.verdict))
                PriceHawkUI.Label(card, "Verdict: " + res.verdict, 13, res.nearLow ? PriceHawkTheme.Green : PriceHawkTheme.Ink, FontStyle.Bold);

            var actionRow = PriceHawkUI.HStack(card, "ScanActionRow", 10, TextAnchor.MiddleLeft, true);
            PriceHawkUI.ActionButton(actionRow, "Track & View Product", () =>
            {
                Product p = EnsureProductFromScan(res);
                selectedId = p.id;
                Show("Product View");
            }, PriceHawkTheme.Ink, PriceHawkTheme.Cream, 44, 14);

            PriceHawkUI.ActionButton(actionRow, "Set Price Alert", () =>
            {
                Product p = EnsureProductFromScan(res);
                selectedId = p.id;
                draftTarget = Mathf.Max(100, Mathf.RoundToInt(p.price * 0.95f / 100f) * 100).ToString();
                Show("Price Alerts");
            }, PriceHawkTheme.Accent, PriceHawkTheme.Cream, 44, 14);
        }

        Product EnsureProductFromScan(BarcodeScanResult res)
        {
            Product existing = !string.IsNullOrEmpty(res.matchedProductId)
                ? products.Find(x => x.id == res.matchedProductId)
                : PriceHawkBarcodeService.FindTrackedMatch(products, res.name, res.barcode);

            if (existing != null)
            {
                existing.watchlisted = true;
                Save();
                return existing;
            }

            string id = "scan-" + Guid.NewGuid().ToString("N").Substring(0, 8);
            int cur = Mathf.Max(100, res.currentPrice);
            int orig = Mathf.Max(cur, res.launchPrice > 0 ? res.launchPrice : res.highPrice);
            int low = Mathf.Clamp(res.lowPrice > 0 ? res.lowPrice : cur, 100, cur);
            int high = Mathf.Max(orig, res.highPrice);

            var added = new Product(
                id,
                res.name,
                string.IsNullOrEmpty(res.brand) ? "Scanned Item" : res.brand,
                string.IsNullOrEmpty(res.category) ? "Electronics" : res.category,
                orig,
                cur,
                low,
                high,
                0,
                4.6f,
                true,
                cur,
                Mathf.RoundToInt(cur * 1.02f / 100f) * 100,
                Mathf.RoundToInt(cur * 1.04f / 100f) * 100,
                orig,
                res.barcode ?? ""
            );
            products.Insert(0, added);
            Save();
            ShowToast("Added " + added.name + " to tracked products", PriceHawkTheme.Green);
            return added;
        }

        void LookupBarcode(string codeOverride = null)
        {
            SyncDraftInputs();
            string code = string.IsNullOrEmpty(codeOverride) ? draftBarcode : codeOverride;
            draftBarcode = code ?? "";

            scanBusy = true;
            scanErrorMsg = "";
            scanStatusMsg = "Looking up barcode " + PriceHawkBarcodeService.CleanDigits(code) + "...";
            Render();

            StartCoroutine(PriceHawkBarcodeService.LookupBarcodeCoroutine(
                code,
                data.geminiApiKey,
                data.backendBaseUrl,
                products,
                res =>
                {
                    scanBusy = false;
                    scanStatusMsg = "";
                    lastScanResult = res;
                    ShowToast("Found " + res.name, PriceHawkTheme.Green);
                    Render();
                },
                err =>
                {
                    scanBusy = false;
                    scanStatusMsg = "";
                    scanErrorMsg = err;
                    Render();
                }));
        }

        IEnumerator StartScanCameraCoroutine()
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            if (!Permission.HasUserAuthorizedPermission(Permission.Camera))
            {
                Permission.RequestUserPermission(Permission.Camera);
                float wait = 0f;
                while (!Permission.HasUserAuthorizedPermission(Permission.Camera) && wait < 8f)
                {
                    wait += Time.unscaledDeltaTime;
                    yield return null;
                }
            }
            if (!Permission.HasUserAuthorizedPermission(Permission.Camera))
            {
                scanErrorMsg = "Android camera permission is required. Allow Camera in app settings or use manual barcode lookup below.";
                Render();
                yield break;
            }
#else
            if (!Application.HasUserAuthorization(UserAuthorization.WebCam))
            {
                yield return Application.RequestUserAuthorization(UserAuthorization.WebCam);
            }

            if (!Application.HasUserAuthorization(UserAuthorization.WebCam))
            {
                scanErrorMsg = "Camera permission denied. Use manual barcode lookup below.";
                Render();
                yield break;
            }
#endif

            var devices = WebCamTexture.devices;
            if (devices == null || devices.Length == 0)
            {
                scanErrorMsg = "No camera detected on this device. Use manual barcode lookup below.";
                Render();
                yield break;
            }

            string chosen = devices[0].name;
            for (int i = 0; i < devices.Length; i++)
            {
                if (!devices[i].isFrontFacing)
                {
                    chosen = devices[i].name;
                    break;
                }
            }

            StopScanCamera();
            webCamTex = new WebCamTexture(chosen, 1280, 720, 30);
            webCamTex.Play();

            float initWait = 0f;
            while (webCamTex != null && webCamTex.width <= 16 && initWait < 2f)
            {
                initWait += Time.unscaledDeltaTime;
                yield return null;
            }

            scanErrorMsg = "";
            Render();
        }

        void UpdateScanCameraPreview()
        {
            if (scanPreviewImage == null || webCamTex == null || !webCamTex.isPlaying || webCamTex.width <= 16) return;
            if (scanPreviewImage.texture != webCamTex)
            {
                scanPreviewImage.texture = webCamTex;
                scanPreviewImage.color = Color.white;
            }

            var rt = scanPreviewImage.rectTransform;
            var parentRt = rt.parent as RectTransform;
            int rot = webCamTex.videoRotationAngle;
            rt.localEulerAngles = new Vector3(0f, 0f, -rot);
            scanPreviewImage.uvRect = webCamTex.videoVerticallyMirrored
                ? new Rect(0f, 1f, 1f, -1f)
                : new Rect(0f, 0f, 1f, 1f);

            if (parentRt != null && parentRt.rect.width > 10f && parentRt.rect.height > 10f)
            {
                float pw = parentRt.rect.width;
                float ph = parentRt.rect.height;
                float texAspect = (float)webCamTex.width / Mathf.Max(1, webCamTex.height);
                bool swapped = (rot == 90 || rot == 270);

                float localW, localH;
                if (swapped)
                {
                    localW = ph;
                    localH = localW / texAspect;
                    if (localH < pw) { localH = pw; localW = localH * texAspect; }
                }
                else
                {
                    localW = pw;
                    localH = localW / texAspect;
                    if (localH < ph) { localH = ph; localW = localH * texAspect; }
                }

                rt.anchorMin = new Vector2(0.5f, 0.5f);
                rt.anchorMax = new Vector2(0.5f, 0.5f);
                rt.pivot = new Vector2(0.5f, 0.5f);
                rt.anchoredPosition = Vector2.zero;
                rt.sizeDelta = new Vector2(localW, localH);
            }
        }

        void StopScanCamera()
        {
            if (webCamTex != null)
            {
                if (webCamTex.isPlaying) webCamTex.Stop();
                Destroy(webCamTex);
                webCamTex = null;
            }
        }

        void CaptureAndAnalyzeFrame()
        {
            if (scanBusy) return;
            if (webCamTex == null || !webCamTex.isPlaying || webCamTex.width <= 16)
            {
                scanErrorMsg = "Start the camera first, or enter a barcode number manually below.";
                Render();
                return;
            }

            SyncDraftInputs();
            var snap = new Texture2D(webCamTex.width, webCamTex.height, TextureFormat.RGBA32, false);
            snap.SetPixels32(webCamTex.GetPixels32());
            snap.Apply();
            byte[] jpeg = snap.EncodeToJPG(80);
            Destroy(snap);

            scanBusy = true;
            scanErrorMsg = "";
            scanStatusMsg = scanMode == "barcode" ? "Reading barcode & fetching live prices..." : "Analyzing object & fetching live prices...";
            Render();

            StartCoroutine(PriceHawkBarcodeService.AnalyzeImageCoroutine(
                jpeg,
                scanMode,
                data.geminiApiKey,
                data.backendBaseUrl,
                products,
                res =>
                {
                    scanBusy = false;
                    scanStatusMsg = "";
                    lastScanResult = res;
                    ShowToast("Identified " + res.name, PriceHawkTheme.Green);
                    Render();
                },
                err =>
                {
                    scanBusy = false;
                    scanStatusMsg = "";
                    scanErrorMsg = err;
                    Render();
                }));
        }
    }
}
