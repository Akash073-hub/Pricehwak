using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

namespace PriceHawk
{
    [Serializable]
    public class Product
    {
        public string id;
        public string name;
        public string subtitle;
        public string category;
        public int original;
        public int price;
        public int lowestEver;
        public int highestEver;
        public int todayDrop;
        public int amazonPrice;
        public int flipkartPrice;
        public int cromaPrice;
        public int applePrice;
        public float rating;
        public bool watchlisted;
        public string barcode;
        public string amazonUrl;
        public string flipkartUrl;

        public Product() { }

        public Product(string id, string name, string subtitle, string category, int original, int price, int lowestEver, int highestEver, int todayDrop, float rating, bool watchlisted = false, int amazonPrice = 0, int flipkartPrice = 0, int cromaPrice = 0, int applePrice = 0, string barcode = "", string amazonUrl = "", string flipkartUrl = "")
        {
            this.id = id;
            this.name = name;
            this.subtitle = subtitle;
            this.category = category;
            this.original = original;
            this.price = price;
            this.lowestEver = lowestEver;
            this.highestEver = highestEver > 0 ? highestEver : original;
            this.todayDrop = todayDrop;
            this.rating = rating;
            this.watchlisted = watchlisted;
            this.amazonPrice = amazonPrice > 0 ? amazonPrice : price;
            this.flipkartPrice = flipkartPrice > 0 ? flipkartPrice : Mathf.RoundToInt(price * 1.018f / 100f) * 100;
            this.cromaPrice = cromaPrice > 0 ? cromaPrice : Mathf.RoundToInt(price * 1.036f / 100f) * 100;
            this.applePrice = applePrice > 0 ? applePrice : original;
            this.barcode = barcode ?? "";
            string q = Uri.EscapeDataString(name);
            this.amazonUrl = !string.IsNullOrEmpty(amazonUrl) ? amazonUrl : "https://www.amazon.in/s?k=" + q;
            this.flipkartUrl = !string.IsNullOrEmpty(flipkartUrl) ? flipkartUrl : "https://www.flipkart.com/search?q=" + q;
            SyncBestPrice();
        }

        public int DiscountPercent => original > 0 ? Mathf.RoundToInt((original - price) * 100f / original) : 0;
        public int Savings => Mathf.Max(0, original - price);

        public string BestStoreName
        {
            get
            {
                if (amazonPrice <= flipkartPrice) return "Amazon";
                return "Flipkart";
            }
        }

        public string GetAmazonUrl()
        {
            if (!string.IsNullOrEmpty(amazonUrl) && amazonUrl.StartsWith("http")) return amazonUrl;
            return "https://www.amazon.in/s?k=" + Uri.EscapeDataString(string.IsNullOrEmpty(name) ? "electronics" : name);
        }

        public string GetFlipkartUrl()
        {
            if (!string.IsNullOrEmpty(flipkartUrl) && flipkartUrl.StartsWith("http")) return flipkartUrl;
            return "https://www.flipkart.com/search?q=" + Uri.EscapeDataString(string.IsNullOrEmpty(name) ? "electronics" : name);
        }

        public void SyncBestPrice()
        {
            price = Mathf.Min(amazonPrice, flipkartPrice);
            if (price < lowestEver || lowestEver <= 0) lowestEver = price;
            if (price > highestEver) highestEver = price;
        }
    }

    [Serializable]
    public class PriceAlert
    {
        public string id;
        public string productId;
        public int target;
        public string email;
        public bool triggered;
        public string createdAt;
        public string triggeredAt;
        public int triggeredPrice;
    }

    [Serializable]
    public class AlertNotification
    {
        public string id;
        public string productId;
        public string productName;
        public string email;
        public int targetPrice;
        public int currentPrice;
        public string sentAt;
    }

    [Serializable]
    public class SpendOrder
    {
        public string id;
        public string title;
        public string store;
        public string category;
        public int amount;
        public string date;
    }

    [Serializable]
    public class SaveData
    {
        public List<Product> products = new List<Product>();
        public List<PriceAlert> alerts = new List<PriceAlert>();
        public List<AlertNotification> notifications = new List<AlertNotification>();
        public List<SpendOrder> orders = new List<SpendOrder>();
        public string userEmail = "student@campus.edu";
        public int monthlyBudget = 15000;
        public int lifetimeSaved = 6240;
        public string geminiApiKey = "";
        public string backendBaseUrl = "";
    }

    [Serializable]
    public class BarcodeScanResult
    {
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
        public string source;
        public string matchedProductId;
    }

    public static class PriceHawkEnv
    {
        static Dictionary<string, string> cache;

        public static string Get(string key, string fallback = "")
        {
            if (cache == null) Load();
            string val;
            if (cache != null && cache.TryGetValue(key, out val) && !string.IsNullOrEmpty(val))
                return val;

            string envVal = Environment.GetEnvironmentVariable(key);
            return !string.IsNullOrEmpty(envVal) ? envVal.Trim() : fallback;
        }

        static void Load()
        {
            cache = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            var asset = Resources.Load<TextAsset>("pricehawk.env");
            if (asset == null || string.IsNullOrEmpty(asset.text)) return;

            string[] lines = asset.text.Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries);
            for (int i = 0; i < lines.Length; i++)
            {
                string line = lines[i].Trim();
                if (line.Length == 0 || line.StartsWith("#")) continue;
                int eq = line.IndexOf('=');
                if (eq <= 0) continue;
                string k = line.Substring(0, eq).Trim();
                string v = line.Substring(eq + 1).Trim().Trim('"').Trim('\'');
                cache[k] = v;
            }
        }
    }

    public static class PriceHawkTheme
    {
        // Hallmark Coral — Warm Paper, Cotton Stationery & Coral Signal
        public static readonly Color Bg = Hex("F4F1EA");          // Warm Paper
        public static readonly Color Surface = Hex("FCFBF8");     // Cotton Stationery
        public static readonly Color Surface2 = Hex("ECE8DF");    // Felt Well
        public static readonly Color Surface3 = Hex("E1DCD1");    // Pressed Stone
        public static readonly Color Border = Hex("D8D2C5");      // Hairline Rule
        public static readonly Color Ink = Hex("1D1B18");         // Charcoal Ink
        public static readonly Color Cream = Hex("FCFBF8");       // Light Ink on Dark/Accent
        public static readonly Color Accent = Hex("C84B31");      // Coral Signal
        public static readonly Color AccentDim = new Color(0.784f, 0.294f, 0.192f, 0.11f);
        public static readonly Color Green = Hex("126E47");       // Deep Emerald (Savings / Drops)
        public static readonly Color GreenDim = new Color(0.071f, 0.431f, 0.278f, 0.11f);
        public static readonly Color Blue = Hex("2B2823");        // Deep Warm Slate (Secondary Signal)
        public static readonly Color BlueDim = new Color(0.169f, 0.157f, 0.137f, 0.08f);
        public static readonly Color Purple = Hex("6E5840");      // Warm Bronze
        public static readonly Color Warn = Hex("B53026");        // Deep Crimson
        public static readonly Color WarnDim = new Color(0.710f, 0.188f, 0.149f, 0.11f);
        public static readonly Color Orange = Hex("9E6618");      // Burnished Amber
        public static readonly Color OrangeDim = new Color(0.620f, 0.400f, 0.094f, 0.12f);
        public static readonly Color White = Ink;                 // Primary Ink on Paper
        public static readonly Color Muted = Hex("68635B");       // Muted Slate

        public static Color Hex(string h)
        {
            Color c;
            ColorUtility.TryParseHtmlString("#" + h, out c);
            return c;
        }

        public static string Inr(int n)
        {
            bool neg = n < 0;
            string s = Mathf.Abs(n).ToString(CultureInfo.InvariantCulture);
            if (s.Length <= 3) return (neg ? "-₹" : "₹") + s;
            string last = s.Substring(s.Length - 3);
            string rest = s.Substring(0, s.Length - 3);
            for (int i = rest.Length - 2; i > 0; i -= 2)
                rest = rest.Insert(i, ",");
            return (neg ? "-₹" : "₹") + rest + "," + last;
        }
    }

    public static class PriceHawkDefaults
    {
        public static List<Product> CreateProducts()
        {
            return new List<Product>
            {
                new Product("ip16", "Apple iPhone 16 (128 GB)", "Ultramarine • A18 Chip", "Phones", 79900, 69999, 66999, 79900, 2901, 4.7f, true, 70900, 69999, 72900, 79900, "0195949822902", "https://www.amazon.in/s?k=Apple+iPhone+16+128GB", "https://www.flipkart.com/search?q=Apple+iPhone+16+128GB"),
                new Product("ip15", "Apple iPhone 15 (128 GB)", "Black • Dynamic Island", "Phones", 69900, 58999, 54999, 69900, 2000, 4.6f, true, 59900, 58999, 61900, 69900, "0195949035968", "https://www.amazon.in/s?k=Apple+iPhone+15+128GB", "https://www.flipkart.com/search?q=Apple+iPhone+15+128GB"),
                new Product("s24u", "Samsung Galaxy S24 Ultra 5G", "12GB / 256GB • Titanium Gray", "Phones", 134999, 99999, 96999, 134999, 4000, 4.7f, true, 99999, 102999, 104999, 134999, "8806095306889", "https://www.amazon.in/s?k=Samsung+Galaxy+S24+Ultra+5G+256GB", "https://www.flipkart.com/search?q=Samsung+Galaxy+S24+Ultra+5G+256GB"),
                new Product("op13r", "OnePlus 13R 5G", "12GB / 256GB • Nebula Noir", "Phones", 44999, 42999, 39999, 44999, 1000, 4.5f, false, 42999, 43490, 43999, 44999, "6921815628026", "https://www.amazon.in/s?k=OnePlus+13R+5G+256GB", "https://www.flipkart.com/search?q=OnePlus+13R+5G+256GB"),
                new Product("mba-m3", "Apple MacBook Air M3 (13\")", "16GB / 256GB • Midnight", "Laptops", 114900, 99990, 94990, 114900, 3000, 4.8f, true, 99990, 101990, 104900, 114900, "0195949112737", "https://www.amazon.in/s?k=Apple+MacBook+Air+M3+13+inch", "https://www.flipkart.com/search?q=Apple+MacBook+Air+M3+13+inch"),
                new Product("app2", "Apple AirPods Pro (2nd Gen)", "USB-C MagSafe Case • ANC", "Audio", 24900, 18990, 17990, 24900, 1500, 4.7f, false, 18990, 19490, 20900, 24900, "0195949052484", "https://www.amazon.in/s?k=Apple+AirPods+Pro+2nd+Gen+USB-C", "https://www.flipkart.com/search?q=Apple+AirPods+Pro+2nd+Gen+USB-C"),
                new Product("xm5", "Sony WH-1000XM5 ANC", "Wireless Over-Ear • 30h Battery", "Audio", 34990, 26990, 24990, 34990, 2000, 4.6f, false, 26990, 27490, 28990, 34990, "4548736132566", "https://www.amazon.in/s?k=Sony+WH-1000XM5", "https://www.flipkart.com/search?q=Sony+WH-1000XM5"),
                new Product("ip15pm", "Apple iPhone 15 Pro Max", "256GB • Natural Titanium", "Phones", 159900, 134900, 131900, 159900, 3000, 4.8f, false, 134900, 136900, 138900, 159900, "0195949048326", "https://www.amazon.in/s?k=Apple+iPhone+15+Pro+Max+256GB", "https://www.flipkart.com/search?q=Apple+iPhone+15+Pro+Max+256GB")
            };
        }

        public static List<PriceAlert> CreateAlerts()
        {
            return new List<PriceAlert>
            {
                new PriceAlert
                {
                    id = "a-default-15",
                    productId = "ip15",
                    target = 56999,
                    email = "student@campus.edu",
                    triggered = false,
                    createdAt = DateTime.Now.ToString("MMM dd")
                }
            };
        }

        public static List<SpendOrder> CreateOrders()
        {
            return new List<SpendOrder>
            {
                new SpendOrder { id = "o1", title = "Logitech K380 Keyboard", store = "Amazon", category = "Electronics", amount = 2499, date = "Nov 16" },
                new SpendOrder { id = "o2", title = "boAt Bassheads 100 Wired", store = "Amazon", category = "Electronics", amount = 349, date = "Nov 14" },
                new SpendOrder { id = "o3", title = "Syska 9W LED Bulb (6-pack)", store = "Amazon", category = "Home", amount = 399, date = "Nov 11" },
                new SpendOrder { id = "o4", title = "Classmate Notebook (10-pack)", store = "Amazon", category = "Stationery", amount = 420, date = "Nov 08" },
                new SpendOrder { id = "o5", title = "Engineering Physics & Reference", store = "Amazon", category = "Books", amount = 680, date = "Nov 05" },
                new SpendOrder { id = "o6", title = "USB-C 65W GaN Charger", store = "Amazon", category = "Electronics", amount = 1899, date = "Nov 03" },
                new SpendOrder { id = "o7", title = "Campus Running Sneakers", store = "Amazon", category = "Clothing", amount = 2299, date = "Nov 01" }
            };
        }
    }
}
