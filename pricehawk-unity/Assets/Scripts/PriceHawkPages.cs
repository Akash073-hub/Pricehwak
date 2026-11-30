using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace PriceHawk
{
    public partial class PriceHawkApp
    {
        void RenderDashboard()
        {
            int activeAlerts = alerts.FindAll(a => !a.triggered).Count;
            int hitAlerts = alerts.Count - activeAlerts;
            int amazonSpend = TotalAmazonSpend();
            int dropsToday = TodayDropsCount();
            int maxDropToday = TodayMaxDrop();

            // Overview Card (Total savings, active alerts, today's price drops, monthly Amazon spend)
            var summary = PriceHawkUI.Card(body, "SummaryCard", 20, 14);
            var sumHead = PriceHawkUI.HStack(summary, "SumHead", 10, TextAnchor.MiddleLeft, false);
            var sumTitle = PriceHawkUI.Label(sumHead, "Dashboard overview", 16, PriceHawkTheme.Ink, FontStyle.Bold);
            PriceHawkUI.SetLayout(sumTitle, flexW: 1);
            PriceHawkUI.Badge(sumHead, hitAlerts > 0 ? hitAlerts + " alert hit" : (dropsToday > 0 ? dropsToday + " drops today" : "Live tracking"),
                hitAlerts > 0 ? PriceHawkTheme.Accent : PriceHawkTheme.Green,
                hitAlerts > 0 ? PriceHawkTheme.AccentDim : PriceHawkTheme.GreenDim, 12);

            PriceHawkUI.Divider(summary);

            var row1 = PriceHawkUI.HStack(summary, "KpiRow1", 16, TextAnchor.UpperLeft, false);
            StatCell(row1, "Total savings", PriceHawkTheme.Inr(data.lifetimeSaved), "Across deals & alerts", PriceHawkTheme.Green);
            PriceHawkUI.HairlineV(row1);
            StatCell(row1, "Active alerts", activeAlerts + " watching", hitAlerts + " target" + (hitAlerts == 1 ? "" : "s") + " reached", activeAlerts > 0 ? PriceHawkTheme.Ink : PriceHawkTheme.Muted);

            PriceHawkUI.Divider(summary);

            var row2 = PriceHawkUI.HStack(summary, "KpiRow2", 16, TextAnchor.UpperLeft, false);
            StatCell(row2, "Today's price drops", dropsToday + (dropsToday == 1 ? " drop" : " drops"),
                maxDropToday > 0 ? "Up to -" + PriceHawkTheme.Inr(maxDropToday) + " today" : "No drops yet today",
                dropsToday > 0 ? PriceHawkTheme.Green : PriceHawkTheme.Muted);
            PriceHawkUI.HairlineV(row2);
            Color spendColor = amazonSpend > data.monthlyBudget ? PriceHawkTheme.Warn : (amazonSpend > data.monthlyBudget * 0.8f ? PriceHawkTheme.Orange : PriceHawkTheme.Green);
            StatCell(row2, "Monthly Amazon spend", PriceHawkTheme.Inr(amazonSpend), "of " + PriceHawkTheme.Inr(data.monthlyBudget) + " student limit", spendColor);

            // Today's Price Drops Highlight Card
            var droppedToday = products.FindAll(p => p.todayDrop > 0);
            if (droppedToday.Count > 0)
            {
                droppedToday.Sort((a, b) => b.todayDrop.CompareTo(a.todayDrop));
                var dropsCard = PriceHawkUI.Card(body, "TodaysDropsCard", 18, 10);
                var dHead = PriceHawkUI.HStack(dropsCard, "DropsHead", 8, TextAnchor.MiddleLeft, false);
                var dTitle = PriceHawkUI.Label(dHead, "Today's price drops", 15, PriceHawkTheme.Ink, FontStyle.Bold);
                PriceHawkUI.SetLayout(dTitle, flexW: 1);
                PriceHawkUI.Badge(dHead, droppedToday.Count + " live", PriceHawkTheme.Green, PriceHawkTheme.GreenDim, 11);

                int showCount = Mathf.Min(3, droppedToday.Count);
                for (int i = 0; i < showCount; i++)
                {
                    var dp = droppedToday[i];
                    PriceHawkUI.Divider(dropsCard);
                    var dRow = PriceHawkUI.HStack(dropsCard, "DropRow_" + dp.id, 10, TextAnchor.MiddleLeft, false);
                    var dInfo = PriceHawkUI.VStack(dRow, "DInfo", 2);
                    PriceHawkUI.SetLayout(dInfo, flexW: 1);
                    PriceHawkUI.Label(dInfo, dp.name, 14, PriceHawkTheme.Ink, FontStyle.Bold);
                    PriceHawkUI.Label(dInfo, "Now " + PriceHawkTheme.Inr(dp.price) + " on " + dp.BestStoreName, 12, PriceHawkTheme.Muted);

                    PriceHawkUI.Badge(dRow, "-" + PriceHawkTheme.Inr(dp.todayDrop) + " today", PriceHawkTheme.Green, PriceHawkTheme.GreenDim, 11);
                    var viewBtn = PriceHawkUI.ActionButton(dRow, "View", () => { selectedId = dp.id; Show("Product View"); },
                        PriceHawkTheme.Surface, PriceHawkTheme.Ink, 30, 12, false, PriceHawkTheme.Border);
                    PriceHawkUI.SetLayout(viewBtn, minW: 64, prefW: 64, flexW: 0);
                }
            }

            // Search & Filter Well
            var filterWell = PriceHawkUI.Well(body, "FilterWell", 14, 10);
            var searchRow = PriceHawkUI.HStack(filterWell, "SearchRow", 8, TextAnchor.MiddleLeft, false);
            var searchField = PriceHawkUI.Input(searchRow, "Search iPhones, MacBook, Sony...", searchQuery, InputField.ContentType.Standard, 42);
            PriceHawkUI.SetLayout(searchField, flexW: 1);
            searchField.onEndEdit.AddListener(val =>
            {
                if (searchQuery != val)
                {
                    searchQuery = val;
                    Render();
                }
            });
            if (!string.IsNullOrEmpty(searchQuery))
            {
                var clearBtn = PriceHawkUI.ActionButton(searchRow, "Clear", () => { searchQuery = ""; Render(); },
                    PriceHawkTheme.Surface, PriceHawkTheme.Ink, 42, 13, false, PriceHawkTheme.Border);
                PriceHawkUI.SetLayout(clearBtn, minW: 68, prefW: 68, flexW: 0);
            }

            string[] cats = { "All", "Today's Drops", "Watchlist", "Phones", "Audio", "Laptops", "Top Drops" };
            var chipScroll = CreateHorizontalChips(filterWell, cats, homeCategory, c => { homeCategory = c; Render(); });
            PriceHawkUI.SetLayout(chipScroll, minH: 38, prefH: 38);

            // Filtered Products Header
            var filtered = GetFilteredProducts();
            var listHead = PriceHawkUI.HStack(body, "DealsHeader", 10, TextAnchor.MiddleLeft, false);
            var listTitle = PriceHawkUI.Label(listHead, "Tracked products (" + filtered.Count + ")", 16, PriceHawkTheme.Ink, FontStyle.Bold);
            PriceHawkUI.SetLayout(listTitle, flexW: 1);
            var simBtn = PriceHawkUI.ActionButton(listHead, "Simulate tick", SimulateMarketTick,
                PriceHawkTheme.Surface, PriceHawkTheme.Ink, 34, 13, false, PriceHawkTheme.Border);
            PriceHawkUI.SetLayout(simBtn, minW: 112, prefW: 112, flexW: 0);

            if (filtered.Count == 0)
            {
                var empty = PriceHawkUI.Card(body, "EmptyDeals", 24, 12);
                PriceHawkUI.Label(empty, "No products match your current filter.", 15, PriceHawkTheme.Muted, FontStyle.Normal, TextAnchor.MiddleCenter);
                var resetFilter = PriceHawkUI.ActionButton(empty, "Reset filters", () => { searchQuery = ""; homeCategory = "All"; Render(); },
                    PriceHawkTheme.Surface, PriceHawkTheme.Ink, 40, 14, false, PriceHawkTheme.Border);
                PriceHawkUI.SetLayout(resetFilter, minW: 150);
                return;
            }

            foreach (var p in filtered)
            {
                var item = p;
                var card = PriceHawkUI.Card(body, "Product_" + item.id, 18, 10);

                var topRow = PriceHawkUI.HStack(card, "TopRow", 10, TextAnchor.MiddleLeft, false);
                var titleCol = PriceHawkUI.VStack(topRow, "TitleCol", 3);
                PriceHawkUI.SetLayout(titleCol, flexW: 1);
                PriceHawkUI.Label(titleCol, item.name, 18, PriceHawkTheme.Ink, FontStyle.Bold);
                PriceHawkUI.Label(titleCol, item.subtitle + "  —  ★ " + item.rating.ToString("0.0") + "  •  Best on " + item.BestStoreName, 13, PriceHawkTheme.Muted);

                if (item.todayDrop > 0)
                    PriceHawkUI.Badge(topRow, "-" + PriceHawkTheme.Inr(item.todayDrop) + " today", PriceHawkTheme.Green, PriceHawkTheme.GreenDim, 11);
                else
                    PriceHawkUI.Badge(topRow, item.DiscountPercent + "% off", PriceHawkTheme.Green, PriceHawkTheme.GreenDim, 12);

                var starBtn = PriceHawkUI.ActionButton(topRow, item.watchlisted ? "★" : "☆", () =>
                {
                    item.watchlisted = !item.watchlisted;
                    Save();
                    Render();
                    ShowToast(item.watchlisted ? item.name + " added to watchlist" : item.name + " removed from watchlist", PriceHawkTheme.Blue);
                }, item.watchlisted ? PriceHawkTheme.OrangeDim : PriceHawkTheme.Surface,
                   item.watchlisted ? PriceHawkTheme.Orange : PriceHawkTheme.Muted,
                   34, 16, false, item.watchlisted ? (Color?)null : PriceHawkTheme.Border);
                PriceHawkUI.SetLayout(starBtn, minW: 40, prefW: 40, flexW: 0);

                var priceRow = PriceHawkUI.HStack(card, "PriceRow", 12, TextAnchor.MiddleLeft, false);
                PriceHawkUI.Label(priceRow, PriceHawkTheme.Inr(item.price), 24, PriceHawkTheme.Ink, FontStyle.Bold);
                PriceHawkUI.Label(priceRow, "MRP " + PriceHawkTheme.Inr(item.original), 13, PriceHawkTheme.Muted);
                if (item.price <= item.lowestEver)
                    PriceHawkUI.Badge(priceRow, "All-time low", PriceHawkTheme.Accent, PriceHawkTheme.AccentDim, 11);

                var btnRow = PriceHawkUI.HStack(card, "BtnRow", 8, TextAnchor.MiddleLeft, true);
                PriceHawkUI.ActionButton(btnRow, "Product View", () => { selectedId = item.id; Show("Product View"); },
                    PriceHawkTheme.Surface, PriceHawkTheme.Ink, 38, 13, false, PriceHawkTheme.Border);
                PriceHawkUI.ActionButton(btnRow, "Price Alert", () => { selectedId = item.id; Show("Price Alerts"); },
                    PriceHawkTheme.Surface, PriceHawkTheme.Ink, 38, 13, false, PriceHawkTheme.Border);
                PriceHawkUI.ActionButton(btnRow, "Drop ₹2,000", () => DropPrice(item, 2000),
                    PriceHawkTheme.GreenDim, PriceHawkTheme.Green, 38, 13);
            }
        }

        void RenderProduct()
        {
            var p = Selected;

            string[] prodNames = new string[products.Count];
            for (int i = 0; i < products.Count; i++)
                prodNames[i] = products[i].name;

            var selector = CreateHorizontalChips(body, prodNames, p.name, name =>
            {
                var found = products.Find(x => x.name == name);
                if (found != null) { selectedId = found.id; Render(); }
            });
            PriceHawkUI.SetLayout(selector, minH: 40, prefH: 40);

            // Hero Product Card
            var hero = PriceHawkUI.Card(body, "ProductHero", 20, 12);
            var hTop = PriceHawkUI.HStack(hero, "HTop", 10, TextAnchor.MiddleLeft, false);
            var hTitle = PriceHawkUI.VStack(hTop, "HTitle", 4);
            PriceHawkUI.SetLayout(hTitle, flexW: 1);
            PriceHawkUI.Label(hTitle, p.name, 22, PriceHawkTheme.Ink, FontStyle.Bold);
            PriceHawkUI.Label(hTitle, p.subtitle + ", " + p.category + "  —  ★ " + p.rating.ToString("0.0"), 14, PriceHawkTheme.Muted);

            var watchBtn = PriceHawkUI.ActionButton(hTop, p.watchlisted ? "★ Saved" : "☆ Watch", () =>
            {
                p.watchlisted = !p.watchlisted;
                Save();
                Render();
            }, p.watchlisted ? PriceHawkTheme.OrangeDim : PriceHawkTheme.Surface,
               p.watchlisted ? PriceHawkTheme.Orange : PriceHawkTheme.Ink,
               36, 13, false, p.watchlisted ? (Color?)null : PriceHawkTheme.Border);
            PriceHawkUI.SetLayout(watchBtn, minW: 88, prefW: 88, flexW: 0);

            var pRow = PriceHawkUI.HStack(hero, "PRow", 10, TextAnchor.MiddleLeft, false);
            PriceHawkUI.Label(pRow, PriceHawkTheme.Inr(p.price), 32, PriceHawkTheme.Ink, FontStyle.Bold);
            PriceHawkUI.Label(pRow, "MRP " + PriceHawkTheme.Inr(p.original), 14, PriceHawkTheme.Muted);
            PriceHawkUI.Badge(pRow, "Save " + p.DiscountPercent + "%", PriceHawkTheme.Green, PriceHawkTheme.GreenDim, 12);
            if (p.todayDrop > 0)
                PriceHawkUI.Badge(pRow, "-" + PriceHawkTheme.Inr(p.todayDrop) + " today", PriceHawkTheme.Accent, PriceHawkTheme.AccentDim, 11);

            string dealAdvice = p.price <= p.lowestEver
                ? "All-time lowest price recorded (" + PriceHawkTheme.Inr(p.lowestEver) + "). Ideal time to buy on " + p.BestStoreName + "."
                : PriceHawkTheme.Inr(p.price - p.lowestEver) + " above all-time low (" + PriceHawkTheme.Inr(p.lowestEver) + ")  •  All-time high " + PriceHawkTheme.Inr(p.highestEver);
            PriceHawkUI.Label(hero, dealAdvice, 13, p.price <= p.lowestEver ? PriceHawkTheme.Green : PriceHawkTheme.Muted);

            var hActions = PriceHawkUI.HStack(hero, "HActions", 10, TextAnchor.MiddleLeft, true);
            PriceHawkUI.ActionButton(hActions, "Set price alert", () => Show("Price Alerts"), PriceHawkTheme.Ink, PriceHawkTheme.Cream, 44, 14);
            PriceHawkUI.ActionButton(hActions, "Simulate ₹2,000 drop", () => DropPrice(p, 2000),
                PriceHawkTheme.Surface, PriceHawkTheme.Green, 44, 14, false, PriceHawkTheme.Border);

            // Price History Chart Card (1M / 3M / 6M / 1Y + All-Time Low/High stats)
            string[] rangeLabels = { "1M", "3M", "6M", "1Y" };
            var chartCard = PriceHawkUI.Card(body, "ChartCard", 20, 14);
            var cHead = PriceHawkUI.HStack(chartCard, "CHead", 6, TextAnchor.MiddleLeft, false);
            var cTitle = PriceHawkUI.Label(cHead, "Price history (" + rangeLabels[range] + ")", 15, PriceHawkTheme.Ink, FontStyle.Bold);
            PriceHawkUI.SetLayout(cTitle, flexW: 1);

            for (int i = 0; i < rangeLabels.Length; i++)
            {
                int idx = i;
                bool active = range == idx;
                var rb = PriceHawkUI.ActionButton(cHead, rangeLabels[idx], () => { range = idx; Render(); },
                    active ? PriceHawkTheme.Accent : PriceHawkTheme.Surface2,
                    active ? PriceHawkTheme.Cream : PriceHawkTheme.Ink, 32, 12);
                PriceHawkUI.SetLayout(rb, minW: 44, prefW: 44, flexW: 0);
            }

            int[] history = History(p);
            int minH = Min(history), maxH = Max(history), avgH = Avg(history);

            var allTimeRow = PriceHawkUI.HStack(chartCard, "AllTimeStats", 12, TextAnchor.MiddleLeft, false);
            StatCell(allTimeRow, "All-time low", PriceHawkTheme.Inr(p.lowestEver), "Lowest recorded", PriceHawkTheme.Green);
            PriceHawkUI.HairlineV(allTimeRow);
            StatCell(allTimeRow, "All-time high", PriceHawkTheme.Inr(p.highestEver), "Peak retail", PriceHawkTheme.Warn);
            PriceHawkUI.HairlineV(allTimeRow);
            StatCell(allTimeRow, rangeLabels[range] + " average", PriceHawkTheme.Inr(avgH), "Low " + PriceHawkTheme.Inr(minH) + " / High " + PriceHawkTheme.Inr(maxH), PriceHawkTheme.Ink);

            var alertForProduct = alerts.Find(a => a.productId == p.id && !a.triggered);
            DrawModernChart(chartCard, history, alertForProduct != null ? alertForProduct.target : -1, rangeLabels[range]);

            // Live Store Comparison Card across Amazon, Flipkart, Croma & Apple
            var storeCard = PriceHawkUI.Card(body, "StoreCard", 20, 10);
            var scHead = PriceHawkUI.HStack(storeCard, "StoreHead", 8, TextAnchor.MiddleLeft, false);
            var scTitle = PriceHawkUI.Label(scHead, "Live store comparison", 15, PriceHawkTheme.Ink, FontStyle.Bold);
            PriceHawkUI.SetLayout(scTitle, flexW: 1);
            PriceHawkUI.Badge(scHead, "● Live  " + lastStoreSyncTime, PriceHawkTheme.Green, PriceHawkTheme.GreenDim, 11);
            var refreshBtn = PriceHawkUI.ActionButton(scHead, "Refresh", () => RefreshLiveStores(p),
                PriceHawkTheme.Surface, PriceHawkTheme.Ink, 30, 12, false, PriceHawkTheme.Border);
            PriceHawkUI.SetLayout(refreshBtn, minW: 76, prefW: 76, flexW: 0);

            string[] stores = { "Amazon", "Flipkart", "Croma", "Apple" };
            int[] storePrices = { p.amazonPrice, p.flipkartPrice, p.cromaPrice, p.applePrice };
            string[] storeNotes = { "In stock • Free delivery", "In stock • Bank offer", "In stock • Store pickup", "Official store MRP" };
            int minStorePrice = Mathf.Min(Mathf.Min(storePrices[0], storePrices[1]), Mathf.Min(storePrices[2], storePrices[3]));
            int maxStorePrice = Mathf.Max(Mathf.Max(storePrices[0], storePrices[1]), Mathf.Max(storePrices[2], storePrices[3]));

            for (int i = 0; i < stores.Length; i++)
            {
                PriceHawkUI.Divider(storeCard);
                int storePrice = storePrices[i];
                bool isBest = storePrice == minStorePrice;
                string storeName = stores[i];

                var sRow = PriceHawkUI.HStack(storeCard, "Store_" + i, 8, TextAnchor.MiddleLeft, false);
                var sCol = PriceHawkUI.VStack(sRow, "StoreCol", 2);
                PriceHawkUI.SetLayout(sCol, minW: 112, prefW: 112, flexW: 0);
                PriceHawkUI.Label(sCol, storeName, 14, isBest ? PriceHawkTheme.Ink : PriceHawkTheme.Muted, isBest ? FontStyle.Bold : FontStyle.Normal);
                PriceHawkUI.Label(sCol, storeNotes[i], 10, PriceHawkTheme.Muted);

                var barWrap = PriceHawkUI.VStack(sRow, "BarWrap", 0);
                PriceHawkUI.SetLayout(barWrap, flexW: 1);
                PriceHawkUI.ProgressBar(barWrap, Mathf.Min(1f, storePrice / (float)Mathf.Max(1, maxStorePrice)), isBest ? PriceHawkTheme.Green : PriceHawkTheme.Muted, 8);

                var sPrice = PriceHawkUI.Label(sRow, PriceHawkTheme.Inr(storePrice), 13, isBest ? PriceHawkTheme.Green : PriceHawkTheme.Ink, FontStyle.Bold, TextAnchor.MiddleRight);
                PriceHawkUI.SetLayout(sPrice, minW: 78, prefW: 78, flexW: 0);

                var buyBtn = PriceHawkUI.ActionButton(sRow, isBest ? "Best" : "Log", () =>
                {
                    LogOrder(p.name, storeName, "Electronics", storePrice);
                }, isBest ? PriceHawkTheme.GreenDim : PriceHawkTheme.Surface,
                   isBest ? PriceHawkTheme.Green : PriceHawkTheme.Ink,
                   34, 12, false, isBest ? (Color?)null : PriceHawkTheme.Border);
                PriceHawkUI.SetLayout(buyBtn, minW: 64, prefW: 64, flexW: 0);
            }
        }

        void RenderAlerts()
        {
            var p = Selected;

            string[] prodNames = new string[products.Count];
            for (int i = 0; i < products.Count; i++) prodNames[i] = products[i].name;
            var selector = CreateHorizontalChips(body, prodNames, p.name, name =>
            {
                var found = products.Find(x => x.name == name);
                if (found != null) { selectedId = found.id; draftTarget = ""; Render(); }
            });
            PriceHawkUI.SetLayout(selector, minH: 40, prefH: 40);

            // Triggered Email Notification Feed (when price drops hit target)
            if (data.notifications.Count > 0)
            {
                var notifCard = PriceHawkUI.Card(body, "NotifCard", 18, 10, null, PriceHawkTheme.Green);
                var nHead = PriceHawkUI.HStack(notifCard, "NHead", 8, TextAnchor.MiddleLeft, false);
                var nTitle = PriceHawkUI.Label(nHead, "Email alerts sent (" + data.notifications.Count + ")", 15, PriceHawkTheme.Green, FontStyle.Bold);
                PriceHawkUI.SetLayout(nTitle, flexW: 1);
                var clearNotifs = PriceHawkUI.ActionButton(nHead, "Clear", () =>
                {
                    data.notifications.Clear();
                    Save();
                    Render();
                }, PriceHawkTheme.Surface, PriceHawkTheme.Muted, 28, 12, false, PriceHawkTheme.Border);
                PriceHawkUI.SetLayout(clearNotifs, minW: 64, prefW: 64, flexW: 0);

                int maxNotifs = Mathf.Min(3, data.notifications.Count);
                for (int i = 0; i < maxNotifs; i++)
                {
                    var n = data.notifications[i];
                    PriceHawkUI.Divider(notifCard);
                    var nRow = PriceHawkUI.HStack(notifCard, "Notif_" + i, 10, TextAnchor.MiddleLeft, false);
                    var nInfo = PriceHawkUI.VStack(nRow, "NInfo", 2);
                    PriceHawkUI.SetLayout(nInfo, flexW: 1);
                    PriceHawkUI.Label(nInfo, n.productName + " dropped to " + PriceHawkTheme.Inr(n.currentPrice) + " (target " + PriceHawkTheme.Inr(n.targetPrice) + ")", 13, PriceHawkTheme.Ink, FontStyle.Bold);
                    PriceHawkUI.Label(nInfo, "Sent to " + n.email + "  •  " + n.sentAt, 12, PriceHawkTheme.Muted);
                    PriceHawkUI.Badge(nRow, "Sent", PriceHawkTheme.Green, PriceHawkTheme.GreenDim, 11);
                }
            }

            // Alert Creator Card
            var createCard = PriceHawkUI.Card(body, "AlertCreator", 20, 12);
            var cHead = PriceHawkUI.HStack(createCard, "CHead", 10, TextAnchor.MiddleLeft, false);
            var titleLbl = PriceHawkUI.Label(cHead, p.name, 18, PriceHawkTheme.Ink, FontStyle.Bold);
            PriceHawkUI.SetLayout(titleLbl, flexW: 1);
            PriceHawkUI.Badge(cHead, "Now " + PriceHawkTheme.Inr(p.price), PriceHawkTheme.Green, PriceHawkTheme.GreenDim, 12);

            PriceHawkUI.Label(createCard, "Target price (INR)  •  All-time low: " + PriceHawkTheme.Inr(p.lowestEver), 13, PriceHawkTheme.Muted, FontStyle.Bold);
            targetInput = PriceHawkUI.Input(createCard, "e.g. " + (Mathf.RoundToInt(p.price * 0.9f / 100f) * 100), draftTarget, InputField.ContentType.IntegerNumber, 44);
            targetInput.onValueChanged.AddListener(val => draftTarget = val);

            var presets = PriceHawkUI.HStack(createCard, "Presets", 8, TextAnchor.MiddleLeft, true);
            int[] pcts = { 5, 10, 15, 20 };
            foreach (int pct in pcts)
            {
                int val = Mathf.Max(1000, Mathf.RoundToInt(p.price * (1f - pct / 100f) / 100f) * 100);
                PriceHawkUI.ActionButton(presets, "-" + pct + "% (" + PriceHawkTheme.Inr(val) + ")", () =>
                {
                    draftTarget = val.ToString();
                    if (targetInput != null) targetInput.text = draftTarget;
                }, PriceHawkTheme.Surface, PriceHawkTheme.Ink, 34, 12, false, PriceHawkTheme.Border);
            }

            PriceHawkUI.Label(createCard, "Notification email", 13, PriceHawkTheme.Muted, FontStyle.Bold);
            emailInput = PriceHawkUI.Input(createCard, "Enter email (e.g. student@campus.edu)", draftEmail, InputField.ContentType.EmailAddress, 44);
            emailInput.onValueChanged.AddListener(val => draftEmail = val);

            PriceHawkUI.Label(createCard, "We notify this email the moment the price drops to or below your target.", 12, PriceHawkTheme.Muted);
            PriceHawkUI.ActionButton(createCard, "Create price alert", AddAlert, PriceHawkTheme.Ink, PriceHawkTheme.Cream, 44, 15);

            // Simulator Well
            var simWell = PriceHawkUI.Well(body, "AlertSim", 16, 10);
            PriceHawkUI.Label(simWell, "Test instant alert notification", 14, PriceHawkTheme.Ink, FontStyle.Bold);
            var simRow = PriceHawkUI.HStack(simWell, "SimRow", 8, TextAnchor.MiddleLeft, true);
            PriceHawkUI.ActionButton(simRow, "Drop " + p.name.Split(' ')[0] + " ₹5,000", () => DropPrice(p, 5000),
                PriceHawkTheme.Surface, PriceHawkTheme.Green, 38, 13, false, PriceHawkTheme.Border);
            PriceHawkUI.ActionButton(simRow, "Market tick", SimulateMarketTick,
                PriceHawkTheme.Surface, PriceHawkTheme.Ink, 38, 13, false, PriceHawkTheme.Border);
            PriceHawkUI.ActionButton(simRow, "Reset prices", ResetPrices,
                PriceHawkTheme.Surface, PriceHawkTheme.Orange, 38, 13, false, PriceHawkTheme.Border);

            // Alerts List
            var listCard = PriceHawkUI.Card(body, "AlertsList", 20, 10);
            var listHead = PriceHawkUI.HStack(listCard, "AlertsHead", 6, TextAnchor.MiddleLeft, false);
            var alTitle = PriceHawkUI.Label(listHead, "Your alerts (" + alerts.Count + ")", 15, PriceHawkTheme.Ink, FontStyle.Bold);
            PriceHawkUI.SetLayout(alTitle, flexW: 1);

            string[] alertFilters = { "All", "Watching", "Reached" };
            foreach (var f in alertFilters)
            {
                string filter = f;
                bool active = alertFilter == filter;
                var fb = PriceHawkUI.ActionButton(listHead, filter, () => { alertFilter = filter; Render(); },
                    active ? PriceHawkTheme.Accent : PriceHawkTheme.Surface2,
                    active ? PriceHawkTheme.Cream : PriceHawkTheme.Ink, 30, 12);
                PriceHawkUI.SetLayout(fb, minW: 72, prefW: 72, flexW: 0);
            }

            var visibleAlerts = alerts.FindAll(a =>
                alertFilter == "All" ||
                (alertFilter == "Watching" && !a.triggered) ||
                (alertFilter == "Reached" && a.triggered));

            if (visibleAlerts.Count == 0)
            {
                PriceHawkUI.Divider(listCard);
                PriceHawkUI.Label(listCard, "No alerts in this view. Set a target price and email above to start watching.", 14, PriceHawkTheme.Muted);
                return;
            }

            foreach (var a in visibleAlerts)
            {
                var alert = a;
                var prod = products.Find(x => x.id == alert.productId);
                if (prod == null) continue;

                PriceHawkUI.Divider(listCard);
                var row = PriceHawkUI.HStack(listCard, "Alert_" + alert.id, 10, TextAnchor.MiddleLeft, false);
                var info = PriceHawkUI.VStack(row, "Info", 3);
                PriceHawkUI.SetLayout(info, flexW: 1);
                PriceHawkUI.Label(info, prod.name, 15, PriceHawkTheme.Ink, FontStyle.Bold);
                string notifyEmail = string.IsNullOrEmpty(alert.email) ? data.userEmail : alert.email;
                PriceHawkUI.Label(info, "Target " + PriceHawkTheme.Inr(alert.target) + "  •  Current " + PriceHawkTheme.Inr(prod.price) + "  •  " + notifyEmail, 12, PriceHawkTheme.Muted);

                PriceHawkUI.Badge(row, alert.triggered ? "Notified" : "Watching",
                    alert.triggered ? PriceHawkTheme.Green : PriceHawkTheme.Accent,
                    alert.triggered ? PriceHawkTheme.GreenDim : PriceHawkTheme.AccentDim, 11);

                var delBtn = PriceHawkUI.ActionButton(row, "Delete", () =>
                {
                    alerts.Remove(alert);
                    Save();
                    Render();
                    ShowToast("Alert removed", PriceHawkTheme.Muted);
                }, PriceHawkTheme.WarnDim, PriceHawkTheme.Warn, 32, 12);
                PriceHawkUI.SetLayout(delBtn, minW: 68, prefW: 68, flexW: 0);

                float progress = alert.triggered ? 1f : Mathf.Clamp01((float)alert.target / Mathf.Max(1, prod.price));
                PriceHawkUI.ProgressBar(listCard, progress, alert.triggered ? PriceHawkTheme.Green : PriceHawkTheme.Accent, 5);
            }
        }

        void RenderSpend()
        {
            List<SpendOrder> scopedOrders = spendStoreFilter == "Amazon"
                ? data.orders.FindAll(o => o.store == "Amazon")
                : new List<SpendOrder>(data.orders);

            int totalSpend = 0;
            foreach (var o in scopedOrders) totalSpend += o.amount;

            int remaining = data.monthlyBudget - totalSpend;
            float ratio = data.monthlyBudget > 0 ? totalSpend / (float)data.monthlyBudget : 1f;
            Color budgetColor = ratio > 1f ? PriceHawkTheme.Warn : (ratio > 0.8f ? PriceHawkTheme.Orange : PriceHawkTheme.Green);
            string currentMonthName = DateTime.Now.ToString("MMMM");

            // Student Budget Hero Card (₹15k limit)
            var budgetCard = PriceHawkUI.Card(body, "BudgetCard", 20, 12);
            var bHead = PriceHawkUI.HStack(budgetCard, "BHead", 8, TextAnchor.MiddleLeft, false);
            var bTitle = PriceHawkUI.Label(bHead, "Spend Lens — " + currentMonthName + " (" + spendStoreFilter + ")", 15, PriceHawkTheme.Ink, FontStyle.Bold);
            PriceHawkUI.SetLayout(bTitle, flexW: 1);

            string[] scopes = { "Amazon", "All Stores" };
            foreach (var sc in scopes)
            {
                string scope = sc;
                bool active = spendStoreFilter == scope;
                var sb = PriceHawkUI.ActionButton(bHead, scope, () => { spendStoreFilter = scope; Render(); },
                    active ? PriceHawkTheme.Accent : PriceHawkTheme.Surface2,
                    active ? PriceHawkTheme.Cream : PriceHawkTheme.Ink, 28, 11);
                PriceHawkUI.SetLayout(sb, minW: 78, prefW: 78);
            }

            var bRow = PriceHawkUI.HStack(budgetCard, "BRow", 12, TextAnchor.MiddleLeft, false);
            PriceHawkUI.Label(bRow, PriceHawkTheme.Inr(totalSpend), 30, PriceHawkTheme.Ink, FontStyle.Bold);
            var bSub = PriceHawkUI.Label(bRow, "of " + PriceHawkTheme.Inr(data.monthlyBudget) + " student limit  —  " + (remaining >= 0 ? PriceHawkTheme.Inr(remaining) + " left" : PriceHawkTheme.Inr(-remaining) + " over"), 13, budgetColor);
            PriceHawkUI.SetLayout(bSub, flexW: 1);
            PriceHawkUI.Badge(bRow, Mathf.RoundToInt(ratio * 100) + "% used", budgetColor,
                ratio > 1f ? PriceHawkTheme.WarnDim : (ratio > 0.8f ? PriceHawkTheme.OrangeDim : PriceHawkTheme.GreenDim), 12);

            PriceHawkUI.ProgressBar(budgetCard, ratio, budgetColor, 10);

            var adjRow = PriceHawkUI.HStack(budgetCard, "AdjRow", 8, TextAnchor.MiddleLeft, true);
            PriceHawkUI.ActionButton(adjRow, "- ₹1,000", () => { data.monthlyBudget = Mathf.Max(2000, data.monthlyBudget - 1000); Save(); Render(); },
                PriceHawkTheme.Surface, PriceHawkTheme.Ink, 36, 13, false, PriceHawkTheme.Border);
            PriceHawkUI.ActionButton(adjRow, "Reset ₹15k", () => { data.monthlyBudget = 15000; Save(); Render(); ShowToast("Student budget reset to ₹15,000", PriceHawkTheme.Blue); },
                PriceHawkTheme.Surface, PriceHawkTheme.Muted, 36, 13, false, PriceHawkTheme.Border);
            PriceHawkUI.ActionButton(adjRow, "+ ₹1,000", () => { data.monthlyBudget += 1000; Save(); Render(); },
                PriceHawkTheme.Surface, PriceHawkTheme.Green, 36, 13, false, PriceHawkTheme.Border);

            // Quick Add Order Card
            var addCard = PriceHawkUI.Card(body, "AddOrderCard", 20, 12);
            PriceHawkUI.Label(addCard, "Log new order", 15, PriceHawkTheme.Ink, FontStyle.Bold);
            var inputRow = PriceHawkUI.HStack(addCard, "InputRow", 10, TextAnchor.MiddleLeft, false);
            orderTitleInput = PriceHawkUI.Input(inputRow, "Item name (e.g. USB Hub)", draftOrderTitle, InputField.ContentType.Standard, 44);
            orderTitleInput.onValueChanged.AddListener(val => draftOrderTitle = val);
            PriceHawkUI.SetLayout(orderTitleInput, flexW: 2);
            orderAmountInput = PriceHawkUI.Input(inputRow, "Amount (₹)", draftOrderAmount, InputField.ContentType.IntegerNumber, 44);
            orderAmountInput.onValueChanged.AddListener(val => draftOrderAmount = val);
            PriceHawkUI.SetLayout(orderAmountInput, flexW: 1);

            string[] orderCats = { "Electronics", "Books", "Clothing", "Stationery", "Home" };
            var catChips = CreateHorizontalChips(addCard, orderCats, newOrderCategory, c => { newOrderCategory = c; Render(); });
            PriceHawkUI.SetLayout(catChips, minH: 36, prefH: 36);

            string[] orderStores = { "Amazon", "Flipkart", "Croma", "Apple" };
            var storeChips = CreateHorizontalChips(addCard, orderStores, newOrderStore, s => { newOrderStore = s; Render(); });
            PriceHawkUI.SetLayout(storeChips, minH: 36, prefH: 36);

            PriceHawkUI.ActionButton(addCard, "Add to " + newOrderStore + " spend", () =>
            {
                int amt;
                string title = orderTitleInput != null ? orderTitleInput.text.Trim() : draftOrderTitle.Trim();
                string amtText = orderAmountInput != null ? orderAmountInput.text.Trim() : draftOrderAmount.Trim();
                if (string.IsNullOrEmpty(title) || !int.TryParse(amtText, out amt) || amt <= 0)
                {
                    ShowToast("Enter a valid item name and amount", PriceHawkTheme.Warn);
                    return;
                }
                draftOrderTitle = "";
                draftOrderAmount = "";
                LogOrder(title, newOrderStore, newOrderCategory, amt);
            }, PriceHawkTheme.Ink, PriceHawkTheme.Cream, 44, 14);

            // Category Breakdown
            var catCard = PriceHawkUI.Card(body, "CatCard", 20, 10);
            PriceHawkUI.Label(catCard, spendStoreFilter + " spending by category", 15, PriceHawkTheme.Ink, FontStyle.Bold);
            Color[] catColors = { PriceHawkTheme.Accent, PriceHawkTheme.Ink, PriceHawkTheme.Green, PriceHawkTheme.Purple, PriceHawkTheme.Muted };
            int denom = Mathf.Max(1, totalSpend);

            for (int i = 0; i < orderCats.Length; i++)
            {
                string cat = orderCats[i];
                int catSum = 0;
                foreach (var o in scopedOrders)
                    if (o.category == cat) catSum += o.amount;

                var cRow = PriceHawkUI.HStack(catCard, "Cat_" + cat, 10, TextAnchor.MiddleLeft, false);
                var cLbl = PriceHawkUI.Label(cRow, cat, 13, PriceHawkTheme.Ink);
                PriceHawkUI.SetLayout(cLbl, minW: 88, prefW: 88, flexW: 0);

                var bWrap = PriceHawkUI.VStack(cRow, "BWrap", 0);
                PriceHawkUI.SetLayout(bWrap, flexW: 1);
                PriceHawkUI.ProgressBar(bWrap, catSum / (float)denom, catColors[i % catColors.Length], 8);

                var vLbl = PriceHawkUI.Label(cRow, PriceHawkTheme.Inr(catSum), 13, PriceHawkTheme.Muted, FontStyle.Bold, TextAnchor.MiddleRight);
                PriceHawkUI.SetLayout(vLbl, minW: 72, prefW: 72, flexW: 0);
            }

            // 6-Month Spend Chart Card
            var trendCard = PriceHawkUI.Card(body, "TrendCard", 20, 12);
            var tHead = PriceHawkUI.HStack(trendCard, "TrendHead", 8, TextAnchor.MiddleLeft, false);
            var tTitle = PriceHawkUI.Label(tHead, "6-month spend chart", 15, PriceHawkTheme.Ink, FontStyle.Bold);
            PriceHawkUI.SetLayout(tTitle, flexW: 1);
            PriceHawkUI.Badge(tHead, "Limit " + PriceHawkTheme.Inr(data.monthlyBudget), PriceHawkTheme.Muted, PriceHawkTheme.Surface2, 11);

            int[] months = { 7200, 9400, 6800, 11200, 9600, totalSpend };
            string[] mNames = new string[6];
            for (int i = 0; i < 6; i++)
                mNames[i] = DateTime.Now.AddMonths(i - 5).ToString("MMM");

            int maxM = Mathf.Max(1, Mathf.Max(Max(months), data.monthlyBudget));

            var barsRow = PriceHawkUI.HStack(trendCard, "BarsRow", 10, TextAnchor.LowerCenter, true);
            PriceHawkUI.SetLayout(barsRow, minH: 165, prefH: 165);
            for (int i = 0; i < 6; i++)
            {
                var col = PriceHawkUI.VStack(barsRow, "M_" + mNames[i], 6);
                col.gameObject.GetComponent<VerticalLayoutGroup>().childAlignment = TextAnchor.LowerCenter;
                bool over = months[i] > data.monthlyBudget;
                Color barColor = i == 5 ? (over ? PriceHawkTheme.Warn : PriceHawkTheme.Accent) : PriceHawkTheme.Surface3;

                PriceHawkUI.Label(col, PriceHawkTheme.Inr(months[i]), 11, i == 5 ? barColor : PriceHawkTheme.Muted, FontStyle.Bold, TextAnchor.MiddleCenter);

                float h = Mathf.Max(12f, months[i] / (float)maxM * 105f);
                var bar = PriceHawkUI.Panel(col, "Bar", barColor, PriceHawkUI.ButtonSprite);
                PriceHawkUI.SetLayout(bar, minH: h, prefH: h, minW: 32, prefW: 32);

                PriceHawkUI.Label(col, mNames[i], 13, i == 5 ? PriceHawkTheme.Ink : PriceHawkTheme.Muted, i == 5 ? FontStyle.Bold : FontStyle.Normal, TextAnchor.MiddleCenter);
            }

            // Recent Orders Card
            var ordersCard = PriceHawkUI.Card(body, "OrdersCard", 20, 10);
            PriceHawkUI.Label(ordersCard, "Recent orders (" + scopedOrders.Count + ")", 15, PriceHawkTheme.Ink, FontStyle.Bold);

            if (scopedOrders.Count == 0)
            {
                PriceHawkUI.Divider(ordersCard);
                PriceHawkUI.Label(ordersCard, "No orders logged in this view yet.", 14, PriceHawkTheme.Muted);
                return;
            }

            foreach (var ord in scopedOrders)
            {
                var o = ord;
                PriceHawkUI.Divider(ordersCard);
                var oRow = PriceHawkUI.HStack(ordersCard, "Order_" + o.id, 10, TextAnchor.MiddleLeft, false);
                var oInfo = PriceHawkUI.VStack(oRow, "OInfo", 2);
                PriceHawkUI.SetLayout(oInfo, flexW: 1);
                PriceHawkUI.Label(oInfo, o.title, 15, PriceHawkTheme.Ink, FontStyle.Bold);
                PriceHawkUI.Label(oInfo, o.store + "  •  " + o.category + "  •  " + o.date, 12, PriceHawkTheme.Muted);

                var amtLbl = PriceHawkUI.Label(oRow, PriceHawkTheme.Inr(o.amount), 14, PriceHawkTheme.Ink, FontStyle.Bold, TextAnchor.MiddleRight);
                PriceHawkUI.SetLayout(amtLbl, minW: 72, prefW: 72, flexW: 0);

                var rmBtn = PriceHawkUI.ActionButton(oRow, "×", () =>
                {
                    data.orders.Remove(o);
                    Save();
                    Render();
                }, PriceHawkTheme.Surface, PriceHawkTheme.Muted, 32, 15, false, PriceHawkTheme.Border);
                PriceHawkUI.SetLayout(rmBtn, minW: 34, prefW: 34, flexW: 0);
            }
        }

        void StatCell(Transform parent, string label, string value, string sub, Color valueColor)
        {
            var cell = PriceHawkUI.VStack(parent, "Stat_" + label, 3);
            PriceHawkUI.SetLayout(cell, flexW: 1);
            PriceHawkUI.Label(cell, label, 12, PriceHawkTheme.Muted, FontStyle.Bold);
            PriceHawkUI.Label(cell, value, 19, valueColor, FontStyle.Bold);
            if (!string.IsNullOrEmpty(sub))
                PriceHawkUI.Label(cell, sub, 12, PriceHawkTheme.Muted);
        }

        RectTransform CreateHorizontalChips(Transform parent, string[] items, string activeItem, Action<string> onSelect)
        {
            var scrollGo = new GameObject("ChipScroll", typeof(RectTransform), typeof(ScrollRect), typeof(RectMask2D));
            scrollGo.transform.SetParent(parent, false);
            var sr = scrollGo.GetComponent<ScrollRect>();
            sr.horizontal = true;
            sr.vertical = false;
            sr.movementType = ScrollRect.MovementType.Elastic;

            var content = PriceHawkUI.HStack(scrollGo.transform, "ChipContent", 8, TextAnchor.MiddleLeft, false);
            content.anchorMin = new Vector2(0, 0);
            content.anchorMax = new Vector2(0, 1);
            content.pivot = new Vector2(0, 0.5f);
            var csf = content.gameObject.AddComponent<ContentSizeFitter>();
            csf.horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
            csf.verticalFit = ContentSizeFitter.FitMode.Unconstrained;
            sr.content = content;

            foreach (var item in items)
            {
                string val = item;
                bool active = val == activeItem;
                var btn = PriceHawkUI.ActionButton(content, val, () => onSelect(val),
                    active ? PriceHawkTheme.Accent : PriceHawkTheme.Surface,
                    active ? PriceHawkTheme.Cream : PriceHawkTheme.Ink,
                    34, 13, false, active ? (Color?)null : PriceHawkTheme.Border);
                var txt = btn.GetComponentInChildren<Text>();
                float w = Mathf.Max(70f, txt.preferredWidth + 28f);
                PriceHawkUI.SetLayout(btn, minW: w, prefW: w);
            }

            return scrollGo.GetComponent<RectTransform>();
        }

        void DrawModernChart(Transform parent, int[] values, int targetLinePrice, string rangeLabel)
        {
            var box = PriceHawkUI.Panel(parent, "ChartBox", PriceHawkTheme.Surface2, PriceHawkUI.ButtonSprite);
            PriceHawkUI.SetLayout(box, minH: 204, prefH: 204);
            var brt = box.rectTransform;

            int minV = Min(values);
            int maxV = Max(values);
            if (targetLinePrice > 0)
            {
                minV = Mathf.Min(minV, targetLinePrice);
                maxV = Mathf.Max(maxV, targetLinePrice);
            }
            int span = Mathf.Max(1, maxV - minV);

            const float chartW = 730f;
            const float chartH = 132f;
            const float leftPad = 32f;
            const float bottomPad = 34f;

            // Subtle horizontal gridlines + Y-axis labels
            for (int g = 0; g <= 2; g++)
            {
                float gy = bottomPad + g * (chartH * 0.5f);
                var grid = PriceHawkUI.Panel(brt, "Grid", new Color(0.11f, 0.10f, 0.09f, 0.08f));
                var grt = grid.rectTransform;
                grt.anchorMin = new Vector2(0, 0);
                grt.anchorMax = new Vector2(1, 0);
                grt.pivot = new Vector2(0.5f, 0.5f);
                grt.anchoredPosition = new Vector2(0, gy);
                grt.sizeDelta = new Vector2(-32, 1);

                if (g == 0 || g == 2)
                {
                    int val = g == 0 ? minV : maxV;
                    var yLbl = PriceHawkUI.Label(brt, PriceHawkTheme.Inr(val), 11, PriceHawkTheme.Muted, FontStyle.Normal, TextAnchor.MiddleRight);
                    var yrt = yLbl.rectTransform;
                    yrt.anchorMin = new Vector2(1, 0);
                    yrt.anchorMax = new Vector2(1, 0);
                    yrt.pivot = new Vector2(1, 0.5f);
                    yrt.sizeDelta = new Vector2(120, 18);
                    yrt.anchoredPosition = new Vector2(-18, gy + (g == 2 ? 10 : -12));
                }
            }

            // Target alert threshold line
            if (targetLinePrice > 0)
            {
                float ty = bottomPad + ((targetLinePrice - minV) / (float)span) * chartH;
                var tLine = PriceHawkUI.Panel(brt, "TargetLine", new Color(PriceHawkTheme.Accent.r, PriceHawkTheme.Accent.g, PriceHawkTheme.Accent.b, 0.75f));
                var trt = tLine.rectTransform;
                trt.anchorMin = new Vector2(0, 0);
                trt.anchorMax = new Vector2(1, 0);
                trt.pivot = new Vector2(0.5f, 0.5f);
                trt.anchoredPosition = new Vector2(0, ty);
                trt.sizeDelta = new Vector2(-32, 2);

                var tLbl = PriceHawkUI.Label(brt, "Target " + PriceHawkTheme.Inr(targetLinePrice), 11, PriceHawkTheme.Accent, FontStyle.Bold, TextAnchor.MiddleLeft);
                var tlrt = tLbl.rectTransform;
                tlrt.anchorMin = new Vector2(0, 0);
                tlrt.anchorMax = new Vector2(0, 0);
                tlrt.pivot = new Vector2(0, 0);
                tlrt.sizeDelta = new Vector2(180, 18);
                tlrt.anchoredPosition = new Vector2(leftPad, ty + 4);
            }

            int n = values.Length;
            Vector2 prevPos = Vector2.zero;
            for (int i = 0; i < n; i++)
            {
                float t = n > 1 ? i / (float)(n - 1) : 0f;
                float norm = (values[i] - minV) / (float)span;
                Vector2 pos = new Vector2(leftPad + t * chartW, bottomPad + norm * chartH);

                // Subtle area column under curve
                float colW = n > 1 ? Mathf.Max(4f, chartW / n - 2f) : 8f;
                var area = PriceHawkUI.Panel(brt, "Area", new Color(PriceHawkTheme.Green.r, PriceHawkTheme.Green.g, PriceHawkTheme.Green.b, 0.07f));
                var art = area.rectTransform;
                art.anchorMin = Vector2.zero;
                art.anchorMax = Vector2.zero;
                art.pivot = new Vector2(0.5f, 0);
                art.sizeDelta = new Vector2(colW, Mathf.Max(2f, pos.y - bottomPad));
                art.anchoredPosition = new Vector2(pos.x, bottomPad);

                if (i > 0)
                {
                    Vector2 diff = pos - prevPos;
                    var seg = PriceHawkUI.Panel(brt, "Seg", new Color(PriceHawkTheme.Green.r, PriceHawkTheme.Green.g, PriceHawkTheme.Green.b, 0.85f));
                    var srt = seg.rectTransform;
                    srt.anchorMin = Vector2.zero;
                    srt.anchorMax = Vector2.zero;
                    srt.pivot = new Vector2(0.5f, 0.5f);
                    srt.sizeDelta = new Vector2(diff.magnitude, 3f);
                    srt.anchoredPosition = (prevPos + pos) * 0.5f;
                    srt.localRotation = Quaternion.Euler(0, 0, Mathf.Atan2(diff.y, diff.x) * Mathf.Rad2Deg);
                }

                bool isLast = i == n - 1;
                if (isLast)
                {
                    var halo = PriceHawkUI.Panel(brt, "DotHalo", PriceHawkTheme.GreenDim, PriceHawkUI.CircleSprite, false);
                    var hrt = halo.rectTransform;
                    hrt.anchorMin = Vector2.zero;
                    hrt.anchorMax = Vector2.zero;
                    hrt.pivot = new Vector2(0.5f, 0.5f);
                    hrt.sizeDelta = new Vector2(20, 20);
                    hrt.anchoredPosition = pos;
                }

                var dot = PriceHawkUI.Panel(brt, "Dot", isLast ? PriceHawkTheme.Green : PriceHawkTheme.Ink, PriceHawkUI.CircleSprite, false);
                var drt = dot.rectTransform;
                drt.anchorMin = Vector2.zero;
                drt.anchorMax = Vector2.zero;
                drt.pivot = new Vector2(0.5f, 0.5f);
                drt.sizeDelta = isLast ? new Vector2(10, 10) : new Vector2(5, 5);
                drt.anchoredPosition = pos;

                prevPos = pos;
            }

            // X-axis timeline labels
            string startLbl = rangeLabel + " ago";
            var xStart = PriceHawkUI.Label(brt, startLbl, 11, PriceHawkTheme.Muted, FontStyle.Normal, TextAnchor.MiddleLeft);
            var xsrt = xStart.rectTransform;
            xsrt.anchorMin = Vector2.zero;
            xsrt.anchorMax = Vector2.zero;
            xsrt.pivot = new Vector2(0, 0.5f);
            xsrt.sizeDelta = new Vector2(100, 18);
            xsrt.anchoredPosition = new Vector2(leftPad, 14);

            var xEnd = PriceHawkUI.Label(brt, "Today", 11, PriceHawkTheme.Ink, FontStyle.Bold, TextAnchor.MiddleRight);
            var xert = xEnd.rectTransform;
            xert.anchorMin = new Vector2(1, 0);
            xert.anchorMax = new Vector2(1, 0);
            xert.pivot = new Vector2(1, 0.5f);
            xert.sizeDelta = new Vector2(80, 18);
            xert.anchoredPosition = new Vector2(-18, 14);
        }
    }
}
