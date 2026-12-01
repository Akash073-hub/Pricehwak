using System;
using System.Collections;
using System.Collections.Generic;
using System.Text;
using UnityEngine;
using UnityEngine.Networking;

namespace PriceHawk
{
    /// <summary>
    /// Real-time barcode lookup and camera vision backend service for Unity.
    /// Supports local tracked catalog, optional custom backend URL, UPCitemdb API, and Gemini Vision/Pricing API.
    /// </summary>
    public static class PriceHawkBarcodeService
    {
        const string GeminiModel = "gemini-flash-lite-latest";

        [Serializable]
        class UpcItem
        {
            public string title;
            public string brand;
            public string category;
            public float lowest_recorded_price;
            public float highest_recorded_price;
        }

        [Serializable]
        class UpcResponse
        {
            public string code;
            public int total;
            public UpcItem[] items;
        }

        [Serializable]
        class GeminiPart
        {
            public string text;
        }

        [Serializable]
        class GeminiContent
        {
            public GeminiPart[] parts;
        }

        [Serializable]
        class GeminiCandidate
        {
            public GeminiContent content;
        }

        [Serializable]
        class GeminiApiResponse
        {
            public GeminiCandidate[] candidates;
        }

        [Serializable]
        class GeminiProductJson
        {
            public bool isProduct;
            public string reason;
            public string name;
            public string brand;
            public string category;
            public string barcode;
            public int currentPrice;
            public int amazonPrice;
            public int flipkartPrice;
            public int lowPrice;
            public int highPrice;
            public int launchPrice;
            public string cheapestStore;
            public string verdict;
            public bool nearLow;
            public string confidence;
        }

        public static string ResolveGeminiKey(string overrideKey = "")
        {
            if (!string.IsNullOrEmpty(overrideKey)) return overrideKey.Trim();
            return PriceHawkEnv.Get("GEMINI_API_KEY", "");
        }

        public static string ResolveBackendUrl(string overrideUrl = "")
        {
            if (!string.IsNullOrEmpty(overrideUrl)) return overrideUrl.Trim().TrimEnd('/');
            return PriceHawkEnv.Get("BACKEND_BASE_URL", "").TrimEnd('/');
        }

        public static string CleanDigits(string raw)
        {
            if (string.IsNullOrEmpty(raw)) return "";
            var sb = new StringBuilder(raw.Length);
            for (int i = 0; i < raw.Length; i++)
            {
                if (char.IsDigit(raw[i])) sb.Append(raw[i]);
            }
            return sb.ToString();
        }

        public static Product FindTrackedMatch(List<Product> products, string name, string barcode)
        {
            if (products == null) return null;

            string clean = CleanDigits(barcode);
            if (!string.IsNullOrEmpty(clean))
            {
                for (int i = 0; i < products.Count; i++)
                {
                    string pb = CleanDigits(products[i].barcode);
                    if (!string.IsNullOrEmpty(pb) && (pb == clean || pb.EndsWith(clean) || clean.EndsWith(pb)))
                        return products[i];
                }
            }

            if (!string.IsNullOrEmpty(name))
            {
                string lower = name.Trim().ToLowerInvariant();
                for (int i = 0; i < products.Count; i++)
                {
                    string pn = products[i].name.ToLowerInvariant();
                    if (pn.Contains(lower) || lower.Contains(pn))
                        return products[i];
                }
            }

            return null;
        }

        public static IEnumerator LookupBarcodeCoroutine(
            string rawCode,
            string geminiApiKey,
            string backendBaseUrl,
            List<Product> products,
            Action<BarcodeScanResult> onSuccess,
            Action<string> onError)
        {
            string clean = CleanDigits(rawCode);
            if (string.IsNullOrEmpty(clean) || clean.Length < 6)
            {
                onError?.Invoke("Enter a valid barcode (at least 6 digits, e.g. EAN-13 or UPC-A).");
                yield break;
            }

            // 1. Check local tracked catalog first
            Product tracked = FindTrackedMatch(products, null, clean);
            if (tracked != null)
            {
                onSuccess?.Invoke(FromTracked(tracked, clean, "tracked"));
                yield break;
            }

            // 2. If custom backend URL is configured in env, query it first
            string baseUrl = ResolveBackendUrl(backendBaseUrl);
            if (!string.IsNullOrEmpty(baseUrl))
            {
                string url = baseUrl + "/api/barcode/" + UnityWebRequest.EscapeURL(clean);
                using (var req = UnityWebRequest.Get(url))
                {
                    req.timeout = 12;
                    yield return req.SendWebRequest();

                    if (req.result == UnityWebRequest.Result.Success && !string.IsNullOrEmpty(req.downloadHandler.text))
                    {
                        var backendResult = TryParseJson<BarcodeScanResult>(req.downloadHandler.text);
                        if (backendResult != null && !string.IsNullOrEmpty(backendResult.name))
                        {
                            if (string.IsNullOrEmpty(backendResult.barcode)) backendResult.barcode = clean;
                            if (string.IsNullOrEmpty(backendResult.source)) backendResult.source = "backend";
                            onSuccess?.Invoke(backendResult);
                            yield break;
                        }
                    }
                }
            }

            // 3. Query public UPCitemdb database
            string itemTitle = "";
            string itemBrand = "";
            string itemCategory = "Electronics";
            float usdLow = 0f;
            float usdHigh = 0f;

            string upcUrl = "https://api.upcitemdb.com/prod/trial/lookup?upc=" + UnityWebRequest.EscapeURL(clean);
            using (var req = UnityWebRequest.Get(upcUrl))
            {
                req.timeout = 12;
                yield return req.SendWebRequest();

                if (req.result == UnityWebRequest.Result.Success && !string.IsNullOrEmpty(req.downloadHandler.text))
                {
                    var upc = TryParseJson<UpcResponse>(req.downloadHandler.text);
                    if (upc != null && upc.items != null && upc.items.Length > 0)
                    {
                        var item = upc.items[0];
                        itemTitle = item.title ?? "";
                        itemBrand = item.brand ?? "";
                        if (!string.IsNullOrEmpty(item.category)) itemCategory = item.category;
                        usdLow = item.lowest_recorded_price;
                        usdHigh = item.highest_recorded_price;
                    }
                }
            }

            // 4. Enrich with Gemini AI using env key
            string key = ResolveGeminiKey(geminiApiKey);
            if (!string.IsNullOrEmpty(key))
            {
                string prompt = !string.IsNullOrEmpty(itemTitle)
                    ? "Product from barcode/QR " + clean + ": \"" + itemTitle + "\" (brand: " + (string.IsNullOrEmpty(itemBrand) ? "unknown" : itemBrand) + "). Provide its current Indian retail price on Amazon India (amazonPrice in INR) and Flipkart (flipkartPrice in INR), 1-year low (INR), MRP/launchPrice (INR), cheapestStore (\"Amazon\" or \"Flipkart\"), and a short buy/wait verdict. Return ONLY JSON: {\"name\":string,\"brand\":string,\"category\":string,\"currentPrice\":number,\"amazonPrice\":number,\"flipkartPrice\":number,\"lowPrice\":number,\"highPrice\":number,\"launchPrice\":number,\"cheapestStore\":string,\"verdict\":string,\"nearLow\":boolean,\"confidence\":\"High\"|\"Medium\"|\"Low\"}"
                    : "Look up barcode/QR/UPC/EAN " + clean + ". Identify the product and provide its current Indian retail price on Amazon India (amazonPrice in INR) and Flipkart (flipkartPrice in INR), 1-year low (INR), MRP/launchPrice (INR), cheapestStore (\"Amazon\" or \"Flipkart\"), and a short buy/wait verdict. Return ONLY JSON: {\"name\":string,\"brand\":string,\"category\":string,\"currentPrice\":number,\"amazonPrice\":number,\"flipkartPrice\":number,\"lowPrice\":number,\"highPrice\":number,\"launchPrice\":number,\"cheapestStore\":string,\"verdict\":string,\"nearLow\":boolean,\"confidence\":\"High\"|\"Medium\"|\"Low\"}";

                BarcodeScanResult geminiResult = null;
                string geminiError = null;
                yield return CallGeminiTextCoroutine(key, prompt, clean, itemTitle, itemBrand,
                    r => geminiResult = r,
                    err => geminiError = err);

                if (geminiResult != null)
                {
                    Product maybeTracked = FindTrackedMatch(products, geminiResult.name, clean);
                    if (maybeTracked != null)
                    {
                        onSuccess?.Invoke(FromTracked(maybeTracked, clean, "tracked"));
                        yield break;
                    }

                    onSuccess?.Invoke(geminiResult);
                    yield break;
                }

                if (string.IsNullOrEmpty(itemTitle))
                {
                    onError?.Invoke(geminiError ?? "Barcode lookup failed.");
                    yield break;
                }
            }

            // 5. Return UPCitemdb match if found without Gemini key
            if (!string.IsNullOrEmpty(itemTitle))
            {
                int lowInr = usdLow > 0f ? Mathf.Max(100, Mathf.RoundToInt(usdLow * 85f / 100f) * 100) : 999;
                int highInr = usdHigh > 0f ? Mathf.Max(lowInr + 100, Mathf.RoundToInt(usdHigh * 85f / 100f) * 100) : Mathf.RoundToInt(lowInr * 1.25f);
                int curInr = Mathf.RoundToInt((lowInr + highInr) * 0.5f / 100f) * 100;

                onSuccess?.Invoke(new BarcodeScanResult
                {
                    name = itemTitle,
                    brand = string.IsNullOrEmpty(itemBrand) ? "Detected Brand" : itemBrand,
                    category = itemCategory,
                    barcode = clean,
                    currentPrice = curInr,
                    lowPrice = lowInr,
                    highPrice = highInr,
                    launchPrice = highInr,
                    cheapestStore = "Amazon",
                    verdict = "Live barcode match from UPCitemdb. Add a Gemini API key for live INR pricing.",
                    nearLow = curInr <= lowInr * 1.08f,
                    confidence = "Medium",
                    source = "upcitemdb"
                });
                yield break;
            }

            onError?.Invoke("Barcode not found in public database. Add your Gemini API key or Snap Barcode photo.");
        }

        public static IEnumerator AnalyzeImageCoroutine(
            byte[] jpegBytes,
            string mode,
            string geminiApiKey,
            string backendBaseUrl,
            List<Product> products,
            Action<BarcodeScanResult> onSuccess,
            Action<string> onError)
        {
            if (jpegBytes == null || jpegBytes.Length == 0)
            {
                onError?.Invoke("No camera frame captured.");
                yield break;
            }

            string base64 = Convert.ToBase64String(jpegBytes);
            string baseUrl = ResolveBackendUrl(backendBaseUrl);

            // Optional custom backend image scan endpoint
            if (!string.IsNullOrEmpty(baseUrl))
            {
                string payload = "{\"imageBase64\":\"" + base64 + "\",\"mimeType\":\"image/jpeg\",\"mode\":\"" + EscapeJson(mode) + "\"}";
                using (var req = new UnityWebRequest(baseUrl + "/api/scan", "POST"))
                {
                    byte[] bodyRaw = Encoding.UTF8.GetBytes(payload);
                    req.uploadHandler = new UploadHandlerRaw(bodyRaw);
                    req.downloadHandler = new DownloadHandlerBuffer();
                    req.SetRequestHeader("Content-Type", "application/json");
                    req.timeout = 18;
                    yield return req.SendWebRequest();

                    if (req.result == UnityWebRequest.Result.Success && !string.IsNullOrEmpty(req.downloadHandler.text))
                    {
                        var backendResult = TryParseJson<BarcodeScanResult>(req.downloadHandler.text);
                        if (backendResult != null && !string.IsNullOrEmpty(backendResult.name))
                        {
                            if (string.IsNullOrEmpty(backendResult.source)) backendResult.source = "backend";
                            onSuccess?.Invoke(backendResult);
                            yield break;
                        }
                    }
                }
            }

            string key = ResolveGeminiKey(geminiApiKey);
            if (string.IsNullOrEmpty(key))
            {
                onError?.Invoke("Scanner service is not configured. Missing GEMINI_API_KEY in pricehawk.env.");
                yield break;
            }

            string prompt = mode == "barcode"
                ? "Inspect this photo closely. ONLY if it clearly shows a retail product, product packaging, barcode (EAN/UPC), or product QR code, set isProduct to true and return its exact product details with real Amazon India (amazonPrice in INR) and Flipkart (flipkartPrice in INR) prices. If it shows a person, face, room, blank wall, or anything that is NOT a retail product, set isProduct to false, set all prices to 0, and explain briefly in reason. Return ONLY JSON: {\"isProduct\":boolean,\"reason\":string,\"name\":string,\"brand\":string,\"category\":string,\"barcode\":string,\"currentPrice\":number,\"amazonPrice\":number,\"flipkartPrice\":number,\"lowPrice\":number,\"highPrice\":number,\"launchPrice\":number,\"cheapestStore\":string,\"verdict\":string,\"nearLow\":boolean,\"confidence\":\"High\"|\"Medium\"|\"Low\"}"
                : "Inspect this photo closely. ONLY if it clearly shows a buyable consumer retail product, set isProduct to true and return its exact product name, brand, real Amazon India (amazonPrice in INR) and Flipkart (flipkartPrice in INR) prices, 1-year low, MRP/launchPrice, cheapestStore (\"Amazon\" or \"Flipkart\"), and short buy/wait verdict. If the photo shows a person, face, hand, empty desk, or non-product, set isProduct to false, set all prices to 0, and explain briefly in reason. Return ONLY JSON: {\"isProduct\":boolean,\"reason\":string,\"name\":string,\"brand\":string,\"category\":string,\"barcode\":string,\"currentPrice\":number,\"amazonPrice\":number,\"flipkartPrice\":number,\"lowPrice\":number,\"highPrice\":number,\"launchPrice\":number,\"cheapestStore\":string,\"verdict\":string,\"nearLow\":boolean,\"confidence\":\"High\"|\"Medium\"|\"Low\"}";

            string url = "https://generativelanguage.googleapis.com/v1beta/models/" + GeminiModel + ":generateContent?key=" + UnityWebRequest.EscapeURL(key);
            string jsonBody = "{\"contents\":[{\"parts\":[{\"text\":\"" + EscapeJson(prompt) + "\"},{\"inlineData\":{\"mimeType\":\"image/jpeg\",\"data\":\"" + base64 + "\"}}]}],\"generationConfig\":{\"temperature\":0.2,\"responseMimeType\":\"application/json\"}}";

            using (var req = new UnityWebRequest(url, "POST"))
            {
                byte[] bodyRaw = Encoding.UTF8.GetBytes(jsonBody);
                req.uploadHandler = new UploadHandlerRaw(bodyRaw);
                req.downloadHandler = new DownloadHandlerBuffer();
                req.SetRequestHeader("Content-Type", "application/json");
                req.timeout = 20;
                yield return req.SendWebRequest();

                if (req.result != UnityWebRequest.Result.Success)
                {
                    onError?.Invoke("Gemini API error (" + req.responseCode + "): " + req.error);
                    yield break;
                }

                var parsed = ParseGeminiResponse(req.downloadHandler.text);
                if (parsed == null)
                {
                    onError?.Invoke("Could not read response. Point the camera clearly at a retail product or barcode.");
                    yield break;
                }

                if (!parsed.isProduct || !HasValidProductAndPrice(parsed))
                {
                    string msg = !string.IsNullOrEmpty(parsed.reason)
                        ? parsed.reason
                        : "No retail product detected. Point the camera at a product, packaging, or barcode.";
                    onError?.Invoke(msg);
                    yield break;
                }

                Product tracked = FindTrackedMatch(products, parsed.name, parsed.barcode);
                if (tracked != null)
                {
                    onSuccess?.Invoke(FromTracked(tracked, string.IsNullOrEmpty(parsed.barcode) ? tracked.barcode : parsed.barcode, "tracked"));
                    yield break;
                }

                onSuccess?.Invoke(ToScanResult(parsed, parsed.barcode, "gemini"));
            }
        }

        static IEnumerator CallGeminiTextCoroutine(
            string key,
            string prompt,
            string cleanBarcode,
            string fallbackTitle,
            string fallbackBrand,
            Action<BarcodeScanResult> onSuccess,
            Action<string> onError)
        {
            string url = "https://generativelanguage.googleapis.com/v1beta/models/" + GeminiModel + ":generateContent?key=" + UnityWebRequest.EscapeURL(key);
            string jsonBody = "{\"contents\":[{\"parts\":[{\"text\":\"" + EscapeJson(prompt) + "\"}]}],\"generationConfig\":{\"temperature\":0.2,\"responseMimeType\":\"application/json\"}}";

            using (var req = new UnityWebRequest(url, "POST"))
            {
                byte[] bodyRaw = Encoding.UTF8.GetBytes(jsonBody);
                req.uploadHandler = new UploadHandlerRaw(bodyRaw);
                req.downloadHandler = new DownloadHandlerBuffer();
                req.SetRequestHeader("Content-Type", "application/json");
                req.timeout = 16;
                yield return req.SendWebRequest();

                if (req.result != UnityWebRequest.Result.Success)
                {
                    onError?.Invoke("Gemini API error (" + req.responseCode + "): " + req.error);
                    yield break;
                }

                var parsed = ParseGeminiResponse(req.downloadHandler.text);
                if (parsed == null)
                {
                    onError?.Invoke("Gemini returned an unreadable response.");
                    yield break;
                }

                if (string.IsNullOrEmpty(parsed.name))
                    parsed.name = !string.IsNullOrEmpty(fallbackTitle) ? fallbackTitle : "Barcode " + cleanBarcode;
                if (string.IsNullOrEmpty(parsed.brand) && !string.IsNullOrEmpty(fallbackBrand))
                    parsed.brand = fallbackBrand;

                onSuccess?.Invoke(ToScanResult(parsed, cleanBarcode, "gemini"));
            }
        }

        static BarcodeScanResult FromTracked(Product p, string barcode, string source)
        {
            return new BarcodeScanResult
            {
                name = p.name,
                brand = p.category,
                category = p.category,
                barcode = string.IsNullOrEmpty(barcode) ? p.barcode : barcode,
                currentPrice = p.price,
                amazonPrice = p.amazonPrice,
                flipkartPrice = p.flipkartPrice,
                lowPrice = p.lowestEver,
                highPrice = p.highestEver,
                launchPrice = p.original,
                cheapestStore = p.BestStoreName,
                verdict = p.price <= p.lowestEver * 1.05f ? "Near 1-year low — good time to buy." : "Tracked on Amazon & Flipkart.",
                nearLow = p.price <= p.lowestEver * 1.05f,
                confidence = "High",
                source = source,
                matchedProductId = p.id
            };
        }

        static bool HasValidProductAndPrice(GeminiProductJson parsed)
        {
            if (parsed == null || string.IsNullOrEmpty(parsed.name)) return false;
            string n = parsed.name.Trim().ToLowerInvariant();
            if (n.Contains("unknown") || n == "none" || n == "n/a" || n.Contains("person") || n.Contains("human"))
                return false;
            return parsed.amazonPrice > 0 || parsed.flipkartPrice > 0 || parsed.currentPrice > 0;
        }

        static BarcodeScanResult ToScanResult(GeminiProductJson parsed, string barcode, string source)
        {
            int amz = parsed.amazonPrice > 0 ? parsed.amazonPrice : parsed.currentPrice;
            int flp = parsed.flipkartPrice > 0 ? parsed.flipkartPrice : parsed.currentPrice;
            int cur = (amz > 0 && flp > 0) ? Mathf.Min(amz, flp) : Mathf.Max(amz, flp);
            int low = parsed.lowPrice > 0 ? parsed.lowPrice : cur;
            int high = Mathf.Max(cur, parsed.highPrice > 0 ? parsed.highPrice : cur);
            int launch = Mathf.Max(high, parsed.launchPrice > 0 ? parsed.launchPrice : high);

            return new BarcodeScanResult
            {
                name = parsed.name,
                brand = string.IsNullOrEmpty(parsed.brand) ? "Detected Brand" : parsed.brand,
                category = string.IsNullOrEmpty(parsed.category) ? "Electronics" : parsed.category,
                barcode = string.IsNullOrEmpty(barcode) ? parsed.barcode : barcode,
                currentPrice = cur,
                amazonPrice = amz,
                flipkartPrice = flp,
                lowPrice = low,
                highPrice = high,
                launchPrice = launch,
                cheapestStore = amz <= flp ? "Amazon" : "Flipkart",
                verdict = string.IsNullOrEmpty(parsed.verdict) ? "Live Amazon & Flipkart estimate." : parsed.verdict,
                nearLow = parsed.nearLow || cur <= low * 1.06f,
                confidence = string.IsNullOrEmpty(parsed.confidence) ? "Medium" : parsed.confidence,
                source = source
            };
        }

        static GeminiProductJson ParseGeminiResponse(string raw)
        {
            var resp = TryParseJson<GeminiApiResponse>(raw);
            if (resp == null || resp.candidates == null || resp.candidates.Length == 0) return null;
            var cand = resp.candidates[0];
            if (cand.content == null || cand.content.parts == null || cand.content.parts.Length == 0) return null;
            string text = cand.content.parts[0].text;
            if (string.IsNullOrEmpty(text)) return null;

            string cleaned = text.Replace("```json", "").Replace("```", "").Trim();
            int start = cleaned.IndexOf('{');
            int end = cleaned.LastIndexOf('}');
            if (start < 0 || end <= start) return null;
            string jsonSlice = cleaned.Substring(start, end - start + 1);
            return TryParseJson<GeminiProductJson>(jsonSlice);
        }

        static T TryParseJson<T>(string json) where T : class
        {
            if (string.IsNullOrEmpty(json)) return null;
            try
            {
                return JsonUtility.FromJson<T>(json);
            }
            catch
            {
                return null;
            }
        }

        static string EscapeJson(string s)
        {
            if (string.IsNullOrEmpty(s)) return "";
            return s
                .Replace("\\", "\\\\")
                .Replace("\"", "\\\"")
                .Replace("\n", "\\n")
                .Replace("\r", "\\r")
                .Replace("\t", "\\t");
        }
    }
}
