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

        public Product() { }

        public Product(string id, string name, string subtitle, string category, int original, int price, int lowestEver, int highestEver, int todayDrop, float rating, bool watchlisted = false, int amazonPrice = 0, int flipkartPrice = 0, int cromaPrice = 0, int applePrice = 0, string barcode = "")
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
        }

        public int DiscountPercent => original > 0 ? Mathf.RoundToInt((original - price) * 100f / original) : 0;
        public int Savings => Mathf.Max(0, original - price);

        public string BestStoreName
        {
            get
            {
                int min = Mathf.Min(Mathf.Min(amazonPrice, flipkartPrice), Mathf.Min(cromaPrice, applePrice));
                if (amazonPrice == min) return "Amazon";
                if (flipkartPrice == min) return "Flipkart";
                if (cromaPrice == min) return "Croma";
                return "Apple";
            }
        }

        public void SyncBestPrice()
        {
            price = Mathf.Min(Mathf.Min(amazonPrice, flipkartPrice), Mathf.Min(cromaPrice, applePrice));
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
                new Product("15pm", "iPhone 15 Pro Max", "256GB, Natural Titanium", "Phones", 159900, 134900, 131900, 159900, 3000, 4.8f, true, 134900, 136400, 138900, 159900, "0195949048326"),
                new Product("15p", "iPhone 15 Pro", "128GB, Blue Titanium", "Phones", 134900, 119900, 115900, 134900, 0, 4.7f, false, 121400, 119900, 122900, 134900, "0195949019272"),
                new Product("15pl", "iPhone 15 Plus", "128GB, Midnight", "Phones", 89900, 79900, 76900, 89900, 0, 4.6f, false, 79900, 80900, 81900, 89900, "0195949037511"),
                new Product("15", "iPhone 15", "128GB, Pink", "Phones", 79900, 69900, 65900, 79900, 2000, 4.7f, true, 69900, 70500, 71900, 79900, "0195949035968"),
                new Product("14", "iPhone 14", "128GB, Starlight", "Phones", 69900, 59900, 56900, 69900, 0, 4.5f, false, 60900, 59900, 61400, 69900, "0194253408727"),
                new Product("13", "iPhone 13", "128GB, Midnight", "Phones", 59900, 49900, 47900, 59900, 1500, 4.6f, false, 49900, 50900, 51900, 59900, "0194252705391"),
                new Product("mba", "MacBook Air M3", "13\", 8GB / 256GB", "Laptops", 114900, 99900, 96900, 114900, 0, 4.9f, true, 99900, 101900, 102900, 114900, "0195949112737"),
                new Product("app2", "AirPods Pro (2nd Gen)", "USB-C MagSafe Case", "Audio", 24900, 19900, 18490, 24900, 0, 4.8f, false, 19900, 20400, 20900, 24900, "0195949052484"),
                new Product("xm5", "Sony WH-1000XM5", "Wireless ANC Headphones", "Audio", 34990, 24990, 22990, 34990, 0, 4.7f, false, 24990, 25490, 25990, 29990, "4548736132566")
            };
        }

        public static List<PriceAlert> CreateAlerts()
        {
            return new List<PriceAlert>
            {
                new PriceAlert
                {
                    id = "a-default-15",
                    productId = "15",
                    target = 67900,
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
