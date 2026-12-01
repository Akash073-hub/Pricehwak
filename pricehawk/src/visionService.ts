import AsyncStorage from '@react-native-async-storage/async-storage';
import { PRODUCTS, type Product } from './Data';

const GEMINI_KEY_STORAGE = 'pricehawk:gemini_api_key';
const GEMINI_MODEL = 'gemini-flash-lite-latest';

export type RealScanAnalysis = {
  name: string;
  brand?: string;
  category: string;
  currentPrice: number;
  lowPrice: number;
  highPrice: number;
  launchPrice: number;
  cheapestStore: string;
  verdict: string;
  nearLow: boolean;
  barcode?: string;
  confidence: string;
  source: 'ar' | 'barcode' | 'upload';
  photoUri?: string;
  matchedProductId?: string;
  isLiveAI: boolean;
};

export async function getStoredGeminiKey(): Promise<string> {
  try {
    return (await AsyncStorage.getItem(GEMINI_KEY_STORAGE))?.trim() ?? '';
  } catch {
    return '';
  }
}

export async function saveGeminiKey(key: string): Promise<void> {
  await AsyncStorage.setItem(GEMINI_KEY_STORAGE, key.trim());
}

async function uriToBase64(uri: string): Promise<{ base64: string; mimeType: string }> {
  const response = await fetch(uri);
  const blob = await response.blob();
  const mimeType = blob.type || 'image/jpeg';

  return new Promise((resolve, reject) => {
    const reader = new FileReader();
    reader.onloadend = () => {
      const result = typeof reader.result === 'string' ? reader.result : '';
      const comma = result.indexOf(',');
      if (comma === -1) {
        reject(new Error('Failed to encode photo to base64'));
        return;
      }
      resolve({ base64: result.slice(comma + 1), mimeType });
    };
    reader.onerror = () => reject(new Error('Could not read captured image'));
    reader.readAsDataURL(blob);
  });
}

function findTrackedMatch(name: string, barcode?: string): Product | undefined {
  if (barcode) {
    const clean = barcode.replace(/\D/g, '');
    const byCode = PRODUCTS.find((p) => p.barcode === clean || p.barcode.endsWith(clean));
    if (byCode) {
      return byCode;
    }
  }
  const lower = name.toLowerCase();
  return PRODUCTS.find((p) => lower.includes(p.name.toLowerCase()));
}

function parseNumber(value: unknown, fallback: number): number {
  const n = typeof value === 'number' ? value : Number(String(value ?? '').replace(/[^\d.]/g, ''));
  return Number.isFinite(n) && n > 0 ? Math.round(n) : fallback;
}

export async function analyzePhotoWithGemini(
  photoUri: string,
  apiKey: string,
  source: 'ar' | 'barcode' | 'upload',
  base64Override?: string,
  mimeTypeOverride?: string,
): Promise<RealScanAnalysis> {
  const key = apiKey.trim();
  if (!key) {
    throw new Error('NO_API_KEY');
  }

  const image =
    base64Override
      ? { base64: base64Override, mimeType: mimeTypeOverride || 'image/jpeg' }
      : await uriToBase64(photoUri);

  const prompt =
    source === 'barcode'
      ? [
          'Inspect this photo closely. Read any visible barcode/QR number or product packaging.',
          'Identify the exact product and estimate its current Indian retail market price (INR), 1-year lowest price (INR), 1-year highest / MRP price (INR), cheapest major Indian store (Amazon India, Flipkart, Croma, Reliance Digital, or Official Store), and a short buy-or-wait verdict.',
          'Return ONLY valid JSON with keys:',
          '{"name":string,"brand":string,"category":string,"barcode":string|null,"currentPrice":number,"lowPrice":number,"highPrice":number,"launchPrice":number,"cheapestStore":string,"verdict":string,"nearLow":boolean,"confidence":"High"|"Medium"|"Low"}',
        ].join(' ')
      : [
          'Identify the main physical object/product in this photo (read any logos, model numbers, or text).',
          'Estimate its realistic current Indian retail price in INR, typical 1-year lowest sale price in INR, typical 1-year highest / MRP price in INR, cheapest major Indian store (Amazon India, Flipkart, Croma, Reliance Digital, Myntra, or Local/Brand Store), and a short buy-or-wait verdict.',
          'If a barcode is visible, include it; otherwise set barcode to null.',
          'Return ONLY valid JSON with keys:',
          '{"name":string,"brand":string,"category":string,"barcode":string|null,"currentPrice":number,"lowPrice":number,"highPrice":number,"launchPrice":number,"cheapestStore":string,"verdict":string,"nearLow":boolean,"confidence":"High"|"Medium"|"Low"}',
        ].join(' ');

  const res = await fetch(
    `https://generativelanguage.googleapis.com/v1beta/models/${GEMINI_MODEL}:generateContent?key=${encodeURIComponent(key)}`,
    {
      method: 'POST',
      headers: { 'Content-Type': 'application/json' },
      body: JSON.stringify({
        contents: [
          {
            parts: [
              { text: prompt },
              {
                inlineData: {
                  mimeType: image.mimeType,
                  data: image.base64,
                },
              },
            ],
          },
        ],
        generationConfig: {
          responseMimeType: 'application/json',
          temperature: 0.2,
        },
      }),
    },
  );

  if (!res.ok) {
    const errText = await res.text().catch(() => '');
    throw new Error(`Gemini API error (${res.status}): ${errText.slice(0, 160)}`);
  }

  const json = await res.json();
  const rawText: string = json?.candidates?.[0]?.content?.parts?.[0]?.text ?? '';
  if (!rawText) {
    throw new Error('Empty response from Gemini Vision');
  }

  const parsed = JSON.parse(rawText);
  const name = String(parsed.name || 'Detected Product').trim();
  const barcode = parsed.barcode ? String(parsed.barcode).trim() : undefined;
  const currentPrice = parseNumber(parsed.currentPrice, 1999);
  const lowPrice = Math.min(currentPrice, parseNumber(parsed.lowPrice, Math.round(currentPrice * 0.85)));
  const highPrice = Math.max(currentPrice, parseNumber(parsed.highPrice, Math.round(currentPrice * 1.18)));
  const launchPrice = Math.max(highPrice, parseNumber(parsed.launchPrice, highPrice));
  const tracked = findTrackedMatch(name, barcode);

  return {
    name,
    brand: parsed.brand ? String(parsed.brand) : undefined,
    category: String(parsed.category || 'Product'),
    currentPrice,
    lowPrice,
    highPrice,
    launchPrice,
    cheapestStore: String(parsed.cheapestStore || 'Amazon India'),
    verdict: String(
      parsed.verdict ||
        (currentPrice <= lowPrice * 1.05
          ? 'Close to its 1-year low — good time to buy.'
          : 'Above its 1-year low — consider waiting for a sale.'),
    ),
    nearLow: Boolean(parsed.nearLow ?? currentPrice <= lowPrice * 1.05),
    barcode,
    confidence: String(parsed.confidence || 'Medium'),
    source,
    photoUri,
    matchedProductId: tracked?.id,
    isLiveAI: true,
  };
}

export async function lookupBarcodeRealtime(code: string, apiKey?: string): Promise<RealScanAnalysis> {
  const clean = code.replace(/\D/g, '');
  const tracked = PRODUCTS.find((p) => p.barcode === clean || p.barcode.endsWith(clean));
  if (tracked) {
    const yearData = [...tracked.history['1Y'], tracked.price];
    const low = Math.min(...yearData);
    const high = Math.max(...yearData, tracked.original);
    return {
      name: tracked.name,
      brand: 'Apple',
      category: 'Smartphone',
      currentPrice: tracked.price,
      lowPrice: low,
      highPrice: high,
      launchPrice: tracked.original,
      cheapestStore: 'Amazon India',
      verdict:
        tracked.price <= low * 1.03
          ? 'Near 1-year low — great time to buy.'
          : 'Above 1-year low — consider setting a price alert.',
      nearLow: tracked.price <= low * 1.03,
      barcode: clean,
      confidence: 'High',
      source: 'barcode',
      matchedProductId: tracked.id,
      isLiveAI: false,
    };
  }

  // Try free public UPCitemdb lookup first
  let itemTitle = '';
  let itemBrand = '';
  let itemCategory = 'Product';
  let usdLowest = 0;
  let usdHighest = 0;

  try {
    const res = await fetch(`https://api.upcitemdb.com/prod/trial/lookup?upc=${encodeURIComponent(clean)}`);
    if (res.ok) {
      const data = await res.json();
      const first = data?.items?.[0];
      if (first) {
        itemTitle = first.title || '';
        itemBrand = first.brand || '';
        itemCategory = first.category || 'Product';
        usdLowest = Number(first.lowest_recorded_price) || 0;
        usdHighest = Number(first.highest_recorded_price) || 0;
      }
    }
  } catch {
    // network or rate-limit fallback handled below
  }

  // If we have a Gemini API key, ask it for accurate Indian market pricing for this barcode / product
  if (apiKey?.trim()) {
    const prompt = itemTitle
      ? `Product from barcode ${clean}: "${itemTitle}" (brand: ${itemBrand || 'unknown'}). Estimate its current Indian retail price (INR), 1-year low (INR), 1-year high / MRP (INR), cheapest major Indian store, and short buy/wait verdict. Return ONLY JSON: {"name":string,"brand":string,"category":string,"currentPrice":number,"lowPrice":number,"highPrice":number,"launchPrice":number,"cheapestStore":string,"verdict":string,"nearLow":boolean,"confidence":"High"|"Medium"|"Low"}`
      : `Look up barcode/UPC/EAN ${clean}. Identify the product if known and estimate its Indian retail price (INR), 1-year low, 1-year high, cheapest Indian store, and short buy/wait verdict. Return ONLY JSON: {"name":string,"brand":string,"category":string,"currentPrice":number,"lowPrice":number,"highPrice":number,"launchPrice":number,"cheapestStore":string,"verdict":string,"nearLow":boolean,"confidence":"High"|"Medium"|"Low"}`;

    const res = await fetch(
      `https://generativelanguage.googleapis.com/v1beta/models/${GEMINI_MODEL}:generateContent?key=${encodeURIComponent(apiKey.trim())}`,
      {
        method: 'POST',
        headers: { 'Content-Type': 'application/json' },
        body: JSON.stringify({
          contents: [{ parts: [{ text: prompt }] }],
          generationConfig: { responseMimeType: 'application/json', temperature: 0.2 },
        }),
      },
    );

    if (res.ok) {
      const json = await res.json();
      const rawText: string = json?.candidates?.[0]?.content?.parts?.[0]?.text ?? '';
      if (rawText) {
        const parsed = JSON.parse(rawText);
        const currentPrice = parseNumber(parsed.currentPrice, 1499);
        const lowPrice = Math.min(currentPrice, parseNumber(parsed.lowPrice, Math.round(currentPrice * 0.85)));
        const highPrice = Math.max(currentPrice, parseNumber(parsed.highPrice, Math.round(currentPrice * 1.15)));
        return {
          name: String(parsed.name || itemTitle || `Barcode ${clean}`),
          brand: parsed.brand ? String(parsed.brand) : itemBrand || undefined,
          category: String(parsed.category || itemCategory),
          currentPrice,
          lowPrice,
          highPrice,
          launchPrice: Math.max(highPrice, parseNumber(parsed.launchPrice, highPrice)),
          cheapestStore: String(parsed.cheapestStore || 'Amazon India'),
          verdict: String(parsed.verdict || 'Compare prices before buying.'),
          nearLow: Boolean(parsed.nearLow ?? currentPrice <= lowPrice * 1.05),
          barcode: clean,
          confidence: String(parsed.confidence || (itemTitle ? 'High' : 'Low')),
          source: 'barcode',
          isLiveAI: true,
        };
      }
    }
  }

  if (itemTitle) {
    // Convert USD range to rough INR if UPCitemdb returned prices
    const rate = 84;
    const low = usdLowest > 0 ? Math.round(usdLowest * rate) : 999;
    const high = usdHighest > 0 ? Math.round(usdHighest * rate) : Math.round(low * 1.25);
    const current = Math.round((low + high) / 2);
    return {
      name: itemTitle,
      brand: itemBrand || undefined,
      category: itemCategory,
      currentPrice: current,
      lowPrice: low,
      highPrice: high,
      launchPrice: high,
      cheapestStore: 'Amazon India',
      verdict: 'Live barcode match from UPC database.',
      nearLow: current <= low * 1.05,
      barcode: clean,
      confidence: 'High',
      source: 'barcode',
      isLiveAI: true,
    };
  }

  throw new Error('Barcode not found in public database. Add your Gemini API key or snap a photo of the product.');
}
