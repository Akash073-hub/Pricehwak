import React, { useEffect, useRef, useState } from 'react';
import {
  ActivityIndicator,
  Alert,
  Image,
  Linking,
  Modal,
  Platform,
  ScrollView,
  StyleSheet,
  Text,
  TextInput,
  TouchableOpacity,
  View,
} from 'react-native';
import { useIsFocused } from '@react-navigation/native';
import { launchImageLibrary } from 'react-native-image-picker';
import {
  Camera,
  isScannedCode,
  useCameraDevice,
  useCameraPermission,
  useObjectOutput,
  usePhotoOutput,
  type CameraDevice,
  type CameraRef,
} from 'react-native-vision-camera';
import { useApp } from './Appcontext';
import { colors, inr } from './Theme';
import {
  analyzePhotoWithGemini,
  getStoredGeminiKey,
  lookupBarcodeRealtime,
  saveGeminiKey,
  type RealScanAnalysis,
} from './visionService';

type ScanMode = 'ar' | 'barcode';

// CameraObjectOutput is only supported on iOS in VisionCamera v5.
function IOSBarcodeCamera({
  cameraRef,
  device,
  isActive,
  torch,
  onBarcode,
}: {
  cameraRef: React.RefObject<CameraRef | null>;
  device: CameraDevice;
  isActive: boolean;
  torch: boolean;
  onBarcode: (value: string) => void;
}) {
  const objectOutput = useObjectOutput({
    types: ['ean-13', 'ean-8', 'upc-e', 'code-128', 'code-39', 'qr'],
    onObjectsScanned: (objects) => {
      if (!isActive || objects.length === 0) {
        return;
      }
      const code = objects.find(isScannedCode);
      const value = code?.value?.trim();
      if (value) {
        onBarcode(value);
      }
    },
  });

  return (
    <Camera
      ref={cameraRef}
      style={StyleSheet.absoluteFill}
      device={device}
      isActive={isActive}
      torchMode={device.hasTorch ? (torch ? 'on' : 'off') : undefined}
      outputs={[objectOutput]}
    />
  );
}

export default function ARScanScreen({ navigation }: { navigation: any }) {
  const isFocused = useIsFocused();
  const { setSelectedId } = useApp();
  const { hasPermission, requestPermission } = useCameraPermission();
  const device = useCameraDevice('back');
  const cameraRef = useRef<CameraRef>(null);

  const [mode, setMode] = useState<ScanMode>('ar');
  const [torch, setTorch] = useState(false);
  const [apiKey, setApiKey] = useState('');
  const [keyInput, setKeyInput] = useState('');
  const [keyModalOpen, setKeyModalOpen] = useState(false);

  const [busyLabel, setBusyLabel] = useState<string | null>(null);
  const [previewUri, setPreviewUri] = useState<string | null>(null);
  const [manualCode, setManualCode] = useState('');
  const [result, setResult] = useState<RealScanAnalysis | null>(null);
  const [errorMsg, setErrorMsg] = useState<string | null>(null);

  const photoOutput = usePhotoOutput();

  useEffect(() => {
    getStoredGeminiKey().then((saved) => {
      setApiKey(saved);
      setKeyInput(saved);
    });
  }, []);

  const resetScan = () => {
    setResult(null);
    setPreviewUri(null);
    setErrorMsg(null);
    setBusyLabel(null);
  };

  const runPhotoAnalysis = async (
    uri: string,
    source: 'ar' | 'barcode' | 'upload',
    base64?: string,
    mimeType?: string,
  ) => {
    setPreviewUri(uri);
    setResult(null);
    setErrorMsg(null);

    if (!apiKey.trim()) {
      setErrorMsg('Add your free Gemini API key to identify real photos in real time.');
      setKeyModalOpen(true);
      return;
    }

    setBusyLabel(
      source === 'barcode' ? 'Reading barcode & fetching live prices...' : 'Analyzing object & checking prices...',
    );
    try {
      const analysis = await analyzePhotoWithGemini(uri, apiKey, source, base64, mimeType);
      setResult(analysis);
    } catch (err) {
      const msg = err instanceof Error ? err.message : 'Could not analyze photo';
      setErrorMsg(msg);
    } finally {
      setBusyLabel(null);
    }
  };

  const handleCapture = async (source: 'ar' | 'barcode' = 'ar') => {
    if (busyLabel) {
      return;
    }
    if (!device || !hasPermission) {
      Alert.alert('Camera unavailable', 'Grant camera permission or use Upload Photo from your gallery.');
      return;
    }
    setBusyLabel('Capturing photo...');
    setErrorMsg(null);
    try {
      const photo = await photoOutput.capturePhotoToFile(
        { flashMode: torch && device.hasFlash ? 'on' : 'off' },
        {},
      );
      const uri = photo.filePath.startsWith('file://') ? photo.filePath : `file://${photo.filePath}`;
      await runPhotoAnalysis(uri, source);
    } catch (err) {
      setBusyLabel(null);
      const msg = err instanceof Error ? err.message : 'Failed to take photo';
      Alert.alert('Capture failed', msg);
    }
  };

  const handleUploadPhoto = async () => {
    if (busyLabel) {
      return;
    }
    try {
      const picked = await launchImageLibrary({
        mediaType: 'photo',
        includeBase64: true,
        maxWidth: 1280,
        maxHeight: 1280,
        quality: 0.8,
        selectionLimit: 1,
      });
      if (picked.didCancel) {
        return;
      }
      if (picked.errorCode) {
        Alert.alert('Upload error', picked.errorMessage || picked.errorCode);
        return;
      }
      const asset = picked.assets?.[0];
      if (!asset?.uri) {
        return;
      }
      await runPhotoAnalysis(asset.uri, 'upload', asset.base64, asset.type);
    } catch (err) {
      const msg = err instanceof Error ? err.message : 'Could not open photo library';
      Alert.alert('Upload failed', msg);
    }
  };

  const handleBarcodeLookup = async (codeOverride?: string) => {
    const code = (codeOverride ?? manualCode).trim();
    if (!code || busyLabel) {
      return;
    }
    setBusyLabel(`Looking up barcode ${code}...`);
    setErrorMsg(null);
    setResult(null);
    try {
      const analysis = await lookupBarcodeRealtime(code, apiKey);
      setResult(analysis);
      setManualCode('');
    } catch (err) {
      const msg = err instanceof Error ? err.message : 'Barcode lookup failed';
      setErrorMsg(msg);
    } finally {
      setBusyLabel(null);
    }
  };

  const handleSaveKey = async () => {
    const cleaned = keyInput.trim();
    await saveGeminiKey(cleaned);
    setApiKey(cleaned);
    setKeyModalOpen(false);
    if (cleaned && previewUri && !result) {
      setErrorMsg(null);
      await runPhotoAnalysis(previewUri, mode === 'barcode' ? 'barcode' : 'ar');
    }
  };

  const openHistory = (productId: string) => {
    setSelectedId(productId);
    navigation.navigate('Product');
  };

  const openAlerts = (productId: string) => {
    setSelectedId(productId);
    navigation.navigate('Alerts');
  };

  const off = result
    ? Math.max(0, Math.round(((result.launchPrice - result.currentPrice) / Math.max(1, result.launchPrice)) * 100))
    : 0;
  const span = result ? Math.max(1, result.highPrice - result.lowPrice) : 1;
  const pct = result ? Math.max(0, Math.min(100, ((result.currentPrice - result.lowPrice) / span) * 100)) : 50;

  const useLiveCamera = Boolean(device) && hasPermission;
  const activePhotoUri = result?.photoUri ?? previewUri;

  return (
    <View style={styles.root}>
      {/* Background: captured/uploaded photo, live camera, or permission/no-camera view */}
      {activePhotoUri ? (
        <Image source={{ uri: activePhotoUri }} style={StyleSheet.absoluteFill} resizeMode="cover" />
      ) : useLiveCamera && device ? (
        Platform.OS === 'ios' && mode === 'barcode' ? (
          <IOSBarcodeCamera
            cameraRef={cameraRef}
            device={device}
            isActive={isFocused && !result && !previewUri}
            torch={torch}
            onBarcode={(code) => handleBarcodeLookup(code)}
          />
        ) : (
          <Camera
            ref={cameraRef}
            style={StyleSheet.absoluteFill}
            device={device}
            isActive={isFocused && !result && !previewUri}
            torchMode={device.hasTorch ? (torch ? 'on' : 'off') : undefined}
            outputs={[photoOutput]}
          />
        )
      ) : (
        <View style={styles.permissionWrap}>
          <Text style={styles.permissionEmoji}>📷</Text>
          <Text style={styles.permissionTitle}>
            {hasPermission ? 'No Back Camera Detected' : 'Enable Camera for Live AR Scan'}
          </Text>
          <Text style={styles.permissionBody}>
            {hasPermission
              ? 'Connect a physical phone via USB to use the live camera, or upload any real photo from your gallery below.'
              : 'Allow camera access to snap objects & barcodes in real time, or upload a photo from your gallery.'}
          </Text>
          {!hasPermission && (
            <>
              <TouchableOpacity style={styles.primaryBtn} onPress={requestPermission}>
                <Text style={styles.primaryBtnText}>Allow Camera Access</Text>
              </TouchableOpacity>
              <TouchableOpacity style={styles.outlineBtn} onPress={() => Linking.openSettings()}>
                <Text style={styles.outlineBtnText}>Open App Settings</Text>
              </TouchableOpacity>
            </>
          )}
        </View>
      )}

      {/* Top HUD: Mode Switcher + Torch + API Key */}
      <View style={styles.topHud}>
        <View style={styles.modePill}>
          <TouchableOpacity
            style={[styles.modeBtn, mode === 'ar' && styles.modeBtnActive]}
            onPress={() => {
              setMode('ar');
              resetScan();
            }}
          >
            <Text style={[styles.modeText, mode === 'ar' && styles.modeTextActive]}>AR Photo</Text>
          </TouchableOpacity>
          <TouchableOpacity
            style={[styles.modeBtn, mode === 'barcode' && styles.modeBtnActive]}
            onPress={() => {
              setMode('barcode');
              resetScan();
            }}
          >
            <Text style={[styles.modeText, mode === 'barcode' && styles.modeTextActive]}>Barcode</Text>
          </TouchableOpacity>
        </View>

        <View style={styles.topActions}>
          {useLiveCamera && device?.hasTorch && !activePhotoUri && (
            <TouchableOpacity
              style={[styles.hudIconBtn, torch && styles.hudIconBtnActive]}
              onPress={() => setTorch((t) => !t)}
            >
              <Text style={styles.hudIconText}>{torch ? '⚡ On' : '⚡'}</Text>
            </TouchableOpacity>
          )}
          <TouchableOpacity
            style={[styles.hudIconBtn, Boolean(apiKey) && styles.hudIconBtnActive]}
            onPress={() => setKeyModalOpen(true)}
          >
            <Text style={styles.hudIconText}>{apiKey ? '🔑 AI Ready' : '🔑 Set Key'}</Text>
          </TouchableOpacity>
        </View>
      </View>

      {/* Center Reticle when live camera is active */}
      {!result && !busyLabel && !activePhotoUri && useLiveCamera && (
        <View style={styles.reticleArea} pointerEvents="none">
          <View style={[styles.reticleBox, mode === 'barcode' && styles.reticleBarcode]}>
            <View style={[styles.corner, styles.cornerTL]} />
            <View style={[styles.corner, styles.cornerTR]} />
            <View style={[styles.corner, styles.cornerBL]} />
            <View style={[styles.corner, styles.cornerBR]} />
            {mode === 'barcode' && <View style={styles.scanLine} />}
          </View>
          <Text style={styles.reticleCaption}>
            {mode === 'ar'
              ? 'Point at any object and snap or upload a photo'
              : 'Align barcode inside the frame or snap a photo of it'}
          </Text>
        </View>
      )}

      {/* Analyzing Loader Overlay */}
      {busyLabel && (
        <View style={styles.loaderOverlay}>
          <View style={styles.loaderCard}>
            <ActivityIndicator size="large" color={colors.accent} />
            <Text style={styles.loaderText}>{busyLabel}</Text>
          </View>
        </View>
      )}

      {/* Error Banner */}
      {errorMsg && !busyLabel && !result && (
        <View style={styles.errorWrap}>
          <View style={styles.errorCard}>
            <Text style={styles.errorTitle}>Scan Notice</Text>
            <Text style={styles.errorText}>{errorMsg}</Text>
            <View style={styles.actionRow}>
              <TouchableOpacity style={styles.actionPrimary} onPress={() => setKeyModalOpen(true)}>
                <Text style={styles.primaryBtnText}>Configure API Key</Text>
              </TouchableOpacity>
              <TouchableOpacity style={styles.actionSecondary} onPress={resetScan}>
                <Text style={styles.outlineBtnText}>Try Again</Text>
              </TouchableOpacity>
            </View>
          </View>
        </View>
      )}

      {/* Real-Time AR Result Overlay Card */}
      {result && !busyLabel && (
        <View style={styles.resultOverlay}>
          <ScrollView contentContainerStyle={styles.resultScroll} showsVerticalScrollIndicator={false}>
            <View style={styles.arCard}>
              <View style={styles.arHeaderRow}>
                <View style={styles.badge}>
                  <Text style={styles.badgeText}>
                    {result.barcode
                      ? `BARCODE • ${result.barcode}`
                      : `${result.source === 'upload' ? 'UPLOADED PHOTO' : 'LIVE AR'} • ${result.confidence.toUpperCase()}`}
                  </Text>
                </View>
                <TouchableOpacity onPress={resetScan}>
                  <Text style={styles.closeText}>✕</Text>
                </TouchableOpacity>
              </View>

              <Text style={styles.productName}>{result.name}</Text>
              <Text style={styles.metaText}>
                {[result.brand, result.category].filter(Boolean).join(' • ')}
              </Text>

              <View style={styles.priceRow}>
                <Text style={styles.livePrice}>{inr(result.currentPrice)}</Text>
                {result.launchPrice > result.currentPrice && (
                  <Text style={styles.launchPrice}>{inr(result.launchPrice)}</Text>
                )}
                {off > 0 && <Text style={styles.offText}>{off}% off</Text>}
              </View>

              {/* Low / High Range Gauge */}
              <View style={styles.rangeBox}>
                <View style={styles.rangeLabels}>
                  <View>
                    <Text style={styles.rangeCap}>1Y LOW</Text>
                    <Text style={styles.lowVal}>{inr(result.lowPrice)}</Text>
                  </View>
                  <View style={styles.alignEnd}>
                    <Text style={styles.rangeCap}>1Y HIGH</Text>
                    <Text style={styles.highVal}>{inr(result.highPrice)}</Text>
                  </View>
                </View>
                <View style={styles.rangeTrack}>
                  <View style={[styles.rangeFill, { width: `${pct}%` }]} />
                  <View style={[styles.rangeDot, { left: `${pct}%` }]} />
                </View>
                <Text style={styles.cheapestText}>Best store: {result.cheapestStore}</Text>
              </View>

              {/* Verdict */}
              <View style={[styles.verdict, result.nearLow ? styles.verdictGood : styles.verdictWait]}>
                <Text style={[styles.verdictText, result.nearLow ? styles.verdictTextGood : styles.verdictTextWait]}>
                  {result.verdict}
                </Text>
              </View>

              {/* Action buttons */}
              {result.matchedProductId ? (
                <View style={styles.actionRow}>
                  <TouchableOpacity
                    style={styles.actionPrimary}
                    onPress={() => openHistory(result.matchedProductId!)}
                  >
                    <Text style={styles.primaryBtnText}>Price History</Text>
                  </TouchableOpacity>
                  <TouchableOpacity
                    style={styles.actionSecondary}
                    onPress={() => openAlerts(result.matchedProductId!)}
                  >
                    <Text style={styles.outlineBtnText}>Set Alert</Text>
                  </TouchableOpacity>
                </View>
              ) : null}

              <View style={styles.actionRow}>
                <TouchableOpacity style={styles.actionPrimary} onPress={resetScan}>
                  <Text style={styles.primaryBtnText}>📸 Snap Another</Text>
                </TouchableOpacity>
                <TouchableOpacity style={styles.actionSecondary} onPress={handleUploadPhoto}>
                  <Text style={styles.outlineBtnText}>🖼️ Upload Photo</Text>
                </TouchableOpacity>
              </View>
            </View>
          </ScrollView>
        </View>
      )}

      {/* Bottom Controls */}
      {!result && !busyLabel && (
        <View style={styles.bottomHud}>
          {mode === 'ar' ? (
            <View style={styles.shutterRow}>
              <TouchableOpacity
                style={[styles.shutterBtn, !useLiveCamera && styles.btnDisabled]}
                onPress={() => handleCapture('ar')}
                disabled={!useLiveCamera}
              >
                <Text style={styles.shutterText}>📸 Snap Photo</Text>
              </TouchableOpacity>
              <TouchableOpacity style={styles.uploadBtn} onPress={handleUploadPhoto}>
                <Text style={styles.uploadText}>🖼️ Upload</Text>
              </TouchableOpacity>
            </View>
          ) : (
            <View style={styles.barcodePanel}>
              <View style={styles.shutterRow}>
                <TouchableOpacity
                  style={[styles.barcodeSnapBtn, !useLiveCamera && styles.btnDisabled]}
                  onPress={() => handleCapture('barcode')}
                  disabled={!useLiveCamera}
                >
                  <Text style={styles.shutterText}>🔍 Snap Barcode</Text>
                </TouchableOpacity>
                <TouchableOpacity style={styles.uploadBtnSmall} onPress={handleUploadPhoto}>
                  <Text style={styles.uploadText}>🖼️ Upload</Text>
                </TouchableOpacity>
              </View>
              <View style={styles.manualRow}>
                <TextInput
                  value={manualCode}
                  onChangeText={setManualCode}
                  placeholder="Or type barcode number (EAN / UPC)"
                  placeholderTextColor={colors.muted}
                  keyboardType="number-pad"
                  style={styles.barcodeInput}
                  onSubmitEditing={() => handleBarcodeLookup()}
                />
                <TouchableOpacity style={styles.lookupBtn} onPress={() => handleBarcodeLookup()}>
                  <Text style={styles.lookupBtnText}>Lookup</Text>
                </TouchableOpacity>
              </View>
            </View>
          )}
        </View>
      )}

      {/* Gemini API Key Settings Modal */}
      <Modal visible={keyModalOpen} transparent animationType="fade" onRequestClose={() => setKeyModalOpen(false)}>
        <View style={styles.modalBackdrop}>
          <View style={styles.modalCard}>
            <Text style={styles.modalTitle}>Real-Time AI Vision Key</Text>
            <Text style={styles.modalDesc}>
              Paste your free Google AI Studio (Gemini) API key to recognize any real object or barcode photo and fetch
              INR price estimates, lows, and highs. Stored only on this device.
            </Text>
            <TextInput
              value={keyInput}
              onChangeText={setKeyInput}
              placeholder="AIza..."
              placeholderTextColor={colors.muted}
              autoCapitalize="none"
              autoCorrect={false}
              secureTextEntry
              style={styles.modalInput}
            />
            <TouchableOpacity
              style={styles.linkRow}
              onPress={() => Linking.openURL('https://aistudio.google.com/apikey')}
            >
              <Text style={styles.linkText}>Get a free key at aistudio.google.com/apikey ↗</Text>
            </TouchableOpacity>
            <View style={styles.actionRow}>
              <TouchableOpacity style={styles.actionSecondary} onPress={() => setKeyModalOpen(false)}>
                <Text style={styles.outlineBtnText}>Cancel</Text>
              </TouchableOpacity>
              <TouchableOpacity style={styles.actionPrimary} onPress={handleSaveKey}>
                <Text style={styles.primaryBtnText}>Save Key</Text>
              </TouchableOpacity>
            </View>
          </View>
        </View>
      </Modal>
    </View>
  );
}

const styles = StyleSheet.create({
  root: { flex: 1, backgroundColor: colors.bg },
  permissionWrap: {
    flex: 1,
    backgroundColor: colors.bg,
    justifyContent: 'center',
    alignItems: 'center',
    padding: 24,
    paddingBottom: 110,
  },
  permissionEmoji: { fontSize: 48, marginBottom: 14 },
  permissionTitle: { color: colors.text, fontSize: 18, fontWeight: '800', textAlign: 'center', marginBottom: 8 },
  permissionBody: { color: colors.muted, fontSize: 14, textAlign: 'center', marginBottom: 22, lineHeight: 20 },
  primaryBtn: {
    width: '100%',
    backgroundColor: colors.accent,
    borderRadius: 12,
    paddingVertical: 14,
    alignItems: 'center',
    marginBottom: 10,
  },
  primaryBtnText: { color: '#000', fontWeight: '800', fontSize: 14 },
  outlineBtn: {
    width: '100%',
    borderColor: colors.border,
    borderWidth: 1,
    borderRadius: 12,
    paddingVertical: 13,
    alignItems: 'center',
  },
  outlineBtnText: { color: colors.text, fontWeight: '700', fontSize: 13 },

  topHud: {
    position: 'absolute',
    top: 14,
    left: 16,
    right: 16,
    flexDirection: 'row',
    justifyContent: 'space-between',
    alignItems: 'center',
    zIndex: 10,
  },
  modePill: {
    flexDirection: 'row',
    backgroundColor: 'rgba(22, 27, 36, 0.92)',
    borderRadius: 24,
    borderWidth: 1,
    borderColor: colors.border,
    padding: 3,
  },
  modeBtn: { paddingHorizontal: 14, paddingVertical: 7, borderRadius: 20 },
  modeBtnActive: { backgroundColor: colors.accent },
  modeText: { color: colors.muted, fontSize: 12, fontWeight: '700' },
  modeTextActive: { color: '#000' },
  topActions: { flexDirection: 'row', gap: 8 },
  hudIconBtn: {
    backgroundColor: 'rgba(22, 27, 36, 0.92)',
    borderColor: colors.border,
    borderWidth: 1,
    borderRadius: 20,
    paddingHorizontal: 12,
    paddingVertical: 7,
  },
  hudIconBtnActive: { borderColor: colors.accent },
  hudIconText: { color: colors.text, fontSize: 12, fontWeight: '700' },

  reticleArea: {
    position: 'absolute',
    top: 0,
    right: 0,
    bottom: 0,
    left: 0,
    justifyContent: 'center',
    alignItems: 'center',
    paddingBottom: 60,
  },
  reticleBox: { width: 240, height: 240, position: 'relative', justifyContent: 'center' },
  reticleBarcode: { width: 280, height: 150 },
  corner: { position: 'absolute', width: 26, height: 26, borderColor: colors.accent },
  cornerTL: { top: 0, left: 0, borderTopWidth: 3, borderLeftWidth: 3, borderTopLeftRadius: 8 },
  cornerTR: { top: 0, right: 0, borderTopWidth: 3, borderRightWidth: 3, borderTopRightRadius: 8 },
  cornerBL: { bottom: 0, left: 0, borderBottomWidth: 3, borderLeftWidth: 3, borderBottomLeftRadius: 8 },
  cornerBR: { bottom: 0, right: 0, borderBottomWidth: 3, borderRightWidth: 3, borderBottomRightRadius: 8 },
  scanLine: { height: 2, backgroundColor: colors.accent, marginHorizontal: 12, opacity: 0.85 },
  reticleCaption: {
    marginTop: 18,
    color: colors.text,
    fontSize: 12,
    fontWeight: '600',
    backgroundColor: 'rgba(13, 15, 20, 0.78)',
    paddingHorizontal: 12,
    paddingVertical: 6,
    borderRadius: 12,
    overflow: 'hidden',
  },

  loaderOverlay: {
    position: 'absolute',
    top: 0,
    right: 0,
    bottom: 0,
    left: 0,
    backgroundColor: 'rgba(13, 15, 20, 0.7)',
    justifyContent: 'center',
    alignItems: 'center',
    padding: 24,
  },
  loaderCard: {
    backgroundColor: colors.surface,
    borderColor: colors.accent,
    borderWidth: 1,
    borderRadius: 18,
    padding: 22,
    alignItems: 'center',
    gap: 12,
    minWidth: 240,
  },
  loaderText: { color: colors.text, fontSize: 13, fontWeight: '700', textAlign: 'center' },

  errorWrap: {
    position: 'absolute',
    left: 16,
    right: 16,
    bottom: 96,
  },
  errorCard: {
    backgroundColor: 'rgba(22, 27, 36, 0.96)',
    borderColor: colors.warn,
    borderWidth: 1.5,
    borderRadius: 16,
    padding: 16,
  },
  errorTitle: { color: colors.warn, fontSize: 14, fontWeight: '800', marginBottom: 6 },
  errorText: { color: colors.text, fontSize: 13, lineHeight: 18 },

  bottomHud: {
    position: 'absolute',
    left: 16,
    right: 16,
    bottom: 20,
  },
  shutterRow: { flexDirection: 'row', gap: 10 },
  shutterBtn: {
    flex: 1.4,
    backgroundColor: colors.accent,
    borderRadius: 16,
    paddingVertical: 15,
    alignItems: 'center',
  },
  btnDisabled: { opacity: 0.45 },
  shutterText: { color: '#000', fontWeight: '800', fontSize: 15 },
  uploadBtn: {
    flex: 1,
    backgroundColor: 'rgba(22, 27, 36, 0.94)',
    borderColor: colors.accent,
    borderWidth: 1.5,
    borderRadius: 16,
    paddingVertical: 15,
    alignItems: 'center',
  },
  uploadBtnSmall: {
    flex: 0.85,
    backgroundColor: colors.surface2,
    borderColor: colors.border,
    borderWidth: 1,
    borderRadius: 12,
    paddingVertical: 12,
    alignItems: 'center',
  },
  uploadText: { color: colors.text, fontWeight: '800', fontSize: 14 },

  barcodePanel: {
    backgroundColor: 'rgba(22, 27, 36, 0.94)',
    borderColor: colors.border,
    borderWidth: 1,
    borderRadius: 16,
    padding: 12,
    gap: 10,
  },
  barcodeSnapBtn: {
    flex: 1.3,
    backgroundColor: colors.accent,
    borderRadius: 12,
    paddingVertical: 12,
    alignItems: 'center',
  },
  manualRow: { flexDirection: 'row', gap: 8 },
  barcodeInput: {
    flex: 1,
    backgroundColor: colors.surface2,
    borderColor: colors.border,
    borderWidth: 1,
    borderRadius: 10,
    paddingHorizontal: 12,
    paddingVertical: 10,
    color: colors.text,
    fontSize: 13,
  },
  lookupBtn: {
    backgroundColor: colors.accent,
    borderRadius: 10,
    paddingHorizontal: 16,
    justifyContent: 'center',
  },
  lookupBtnText: { color: '#000', fontWeight: '800', fontSize: 13 },

  resultOverlay: {
    position: 'absolute',
    top: 0,
    right: 0,
    bottom: 0,
    left: 0,
    backgroundColor: 'rgba(13, 15, 20, 0.55)',
    justifyContent: 'flex-end',
    paddingTop: 68,
  },
  resultScroll: { padding: 16, flexGrow: 1, justifyContent: 'flex-end' },
  arCard: {
    backgroundColor: 'rgba(22, 27, 36, 0.96)',
    borderColor: colors.accent,
    borderWidth: 1.5,
    borderRadius: 20,
    padding: 18,
  },
  arHeaderRow: { flexDirection: 'row', justifyContent: 'space-between', alignItems: 'center', marginBottom: 8 },
  badge: {
    backgroundColor: 'rgba(0, 229, 160, 0.14)',
    borderRadius: 8,
    paddingHorizontal: 10,
    paddingVertical: 4,
  },
  badgeText: { color: colors.accent, fontSize: 11, fontWeight: '800', letterSpacing: 0.5 },
  closeText: { color: colors.muted, fontSize: 18, fontWeight: '700', paddingHorizontal: 6 },
  productName: { color: colors.text, fontSize: 20, fontWeight: '800' },
  metaText: { color: colors.muted, fontSize: 12, marginTop: 2 },
  priceRow: { flexDirection: 'row', alignItems: 'baseline', flexWrap: 'wrap', marginTop: 8, gap: 10 },
  livePrice: { color: colors.accent, fontSize: 30, fontWeight: '800' },
  launchPrice: { color: colors.muted, fontSize: 15, textDecorationLine: 'line-through' },
  offText: { color: colors.accent, fontSize: 13, fontWeight: '700' },

  rangeBox: {
    marginTop: 14,
    backgroundColor: colors.surface2,
    borderColor: colors.border,
    borderWidth: 1,
    borderRadius: 14,
    padding: 12,
  },
  rangeLabels: { flexDirection: 'row', justifyContent: 'space-between', marginBottom: 8 },
  alignEnd: { alignItems: 'flex-end' },
  rangeCap: { color: colors.muted, fontSize: 10, fontWeight: '700', letterSpacing: 0.6 },
  lowVal: { color: colors.accent, fontSize: 15, fontWeight: '800', marginTop: 2 },
  highVal: { color: colors.warn, fontSize: 15, fontWeight: '800', marginTop: 2 },
  rangeTrack: {
    height: 8,
    backgroundColor: colors.border,
    borderRadius: 8,
    position: 'relative',
    justifyContent: 'center',
  },
  rangeFill: { height: 8, backgroundColor: colors.accent, borderRadius: 8 },
  rangeDot: {
    position: 'absolute',
    width: 14,
    height: 14,
    borderRadius: 7,
    backgroundColor: colors.text,
    borderWidth: 2,
    borderColor: colors.accent,
    marginLeft: -7,
  },
  cheapestText: { color: colors.muted, fontSize: 12, marginTop: 10 },

  verdict: { marginTop: 12, borderRadius: 10, padding: 10 },
  verdictGood: { backgroundColor: 'rgba(0, 229, 160, 0.12)' },
  verdictWait: { backgroundColor: 'rgba(255, 107, 53, 0.12)' },
  verdictText: { fontSize: 12, fontWeight: '700' },
  verdictTextGood: { color: colors.accent },
  verdictTextWait: { color: colors.warn },

  actionRow: { flexDirection: 'row', gap: 8, marginTop: 12 },
  actionPrimary: {
    flex: 1,
    backgroundColor: colors.accent,
    borderRadius: 12,
    paddingVertical: 12,
    alignItems: 'center',
  },
  actionSecondary: {
    flex: 1,
    borderColor: colors.border,
    borderWidth: 1,
    borderRadius: 12,
    paddingVertical: 12,
    alignItems: 'center',
  },

  modalBackdrop: {
    flex: 1,
    backgroundColor: 'rgba(0, 0, 0, 0.72)',
    justifyContent: 'center',
    padding: 20,
  },
  modalCard: {
    backgroundColor: colors.surface,
    borderColor: colors.border,
    borderWidth: 1,
    borderRadius: 20,
    padding: 20,
  },
  modalTitle: { color: colors.text, fontSize: 18, fontWeight: '800', marginBottom: 8 },
  modalDesc: { color: colors.muted, fontSize: 13, lineHeight: 19, marginBottom: 14 },
  modalInput: {
    backgroundColor: colors.surface2,
    borderColor: colors.border,
    borderWidth: 1,
    borderRadius: 12,
    paddingHorizontal: 14,
    paddingVertical: 12,
    color: colors.text,
    fontSize: 14,
  },
  linkRow: { marginTop: 10, marginBottom: 6 },
  linkText: { color: colors.accent, fontSize: 12, fontWeight: '700' },
});
