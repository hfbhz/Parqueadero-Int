(() => {
    const PLATE_REGEX = /^[A-Z]{3}\d{3}$/;
    const MOTION_TRIGGER = 9;
    const RECOGNITION_PASSES = 3;
    const PASS_GAP_MS = 400;
    const NEXT_PLATE_WAIT_MS = 6000;
    const SCAN_INTERVAL_MS = 40;

    const video = document.getElementById('cameraVideo');
    const canvas = document.getElementById('captureCanvas');
    const cropCanvas = document.getElementById('cropCanvas');
    const motionCanvas = document.createElement('canvas');
    const cameraWrapper = document.getElementById('cameraWrapper');
    const btnStart = document.getElementById('btnStartCamera');
    const btnStop = document.getElementById('btnStopCamera');
    const placaInput = document.getElementById('placaInput');
    const tipoCaptura = document.getElementById('tipoCaptura');
    const metodoPago = document.getElementById('metodoPago');
    const ocrStatus = document.getElementById('ocrStatus');
    const scanOverlay = document.getElementById('scanOverlay');
    const scanBadge = document.getElementById('scanBadge');
    const captureFlash = document.getElementById('captureFlash');
    const resultPanel = document.getElementById('resultPanel');
    const captureResultPanel = document.getElementById('captureResultPanel');
    const capturePhoto = document.getElementById('capturePhoto');
    const captureTime = document.getElementById('captureTime');
    const vehicleInfoPanel = document.getElementById('vehicleInfoPanel');

    const gateScene = document.getElementById('gateScene');
    const gateBarrier = document.getElementById('gateBarrier');
    const gatePlacaLetters = document.getElementById('gatePlacaLetters');
    const gatePlacaDigits = document.getElementById('gatePlacaDigits');
    const gatePlacaBox = document.getElementById('gatePlacaBox');
    const gateClienteText = document.getElementById('gateClienteText');
    const gateDetalleText = document.getElementById('gateDetalleText');
    const gateLever = document.getElementById('gateLever');
    const gateLeverArm = document.getElementById('gateLeverArm');
    const gateStatusText = document.getElementById('gateStatusText');
    const manualPlacaPanel = document.getElementById('manualPlacaPanel');
    const manualPlacaInput = document.getElementById('manualPlacaInput');
    const btnConfirmManualPlaca = document.getElementById('btnConfirmManualPlaca');
    const ocrDebugText = document.getElementById('ocrDebugText');

    let stream = null;
    let lastOcrHint = '';
    let ocrWorker = null;
    let rafId = null;
    let scanning = false;
    let processing = false;
    let recognizing = false;
    let ocrBusy = false;
    let awaitingUntil = 0;
    let capturedBlob = null;
    let prevGray = null;
    let lastTickAt = 0;
    let lastRecognizeAttemptAt = 0;
    const RECOGNIZE_RETRY_MS = 2500;
    let resetTimer = null;
    let displayedPlate = null;
    let displayedPlateAt = 0;
    /** @type {Map<string, { at: number, ok: boolean }>} */
    const recentPlates = new Map();

    const LETTER_FIX = { '0': 'O', '1': 'I', '8': 'B', '5': 'S', '2': 'Z', '6': 'G', '4': 'A' };
    const DIGIT_FIX = { 'O': '0', 'Q': '0', 'D': '0', 'I': '1', 'L': '1', 'Z': '2', 'S': '5', 'B': '8', 'G': '6', 'A': '4' };

    const sleep = ms => new Promise(r => setTimeout(r, ms));

    function fixLetter(c) { return LETTER_FIX[c] || c; }
    function fixDigit(c) { return DIGIT_FIX[c] || c; }

    function normalizePlate(raw) {
        const s = (raw || '').toUpperCase().replace(/[^A-Z0-9]/g, '');
        if (s.length !== 6) return null;
        const plate = s.slice(0, 3).split('').map(fixLetter).join('') + s.slice(3, 6).split('').map(fixDigit).join('');
        return PLATE_REGEX.test(plate) ? plate : null;
    }

    function extractPlateFromText(text) {
        if (!text) return null;
        const compact = text.toUpperCase().replace(/[^A-Z0-9]/g, '');
        for (let i = 0; i <= compact.length - 6; i++) {
            const p = normalizePlate(compact.substring(i, i + 6));
            if (p) return p;
        }
        const m = text.toUpperCase().match(/[A-Z]{3}[\s\-·.]*\d{3}/);
        return m ? normalizePlate(m[0]) : null;
    }

    function plateCropRect(w, h) {
        return {
            x: Math.floor(w * 0.04),
            y: Math.floor(h * 0.22),
            rw: Math.floor(w * 0.92),
            rh: Math.floor(h * 0.48)
        };
    }

    function showPlacaDisplay(plate) {
        gatePlacaLetters.textContent = plate.slice(0, 3);
        gatePlacaDigits.textContent = plate.slice(3, 6);
        gatePlacaBox.classList.add('lpr-placa-active');
    }

    function clearPlacaDisplay() {
        gatePlacaLetters.textContent = '— — —';
        gatePlacaDigits.textContent = '— — —';
        gatePlacaBox.classList.remove('lpr-placa-active');
    }

    function formatFecha(f) {
        if (!f) return '—';
        return new Date(f).toLocaleDateString('es-CO', { day: '2-digit', month: 'short', year: 'numeric' });
    }

    function renderVehicleInfo(data) {
        const badge = data.membresiaActiva
            ? `<span class="lpr-info-badge ok">Membresía: ${data.tipoMembresia || 'Activa'}</span>`
            : `<span class="lpr-info-badge warn">Usuario ocasional</span>`;
        vehicleInfoPanel.innerHTML = `
            <div class="lpr-info-placa"><span class="letters">${data.placa.slice(0, 3)}</span><span class="digits">${data.placa.slice(3, 6)}</span></div>
            ${badge}
            <div class="mt-3">
                <div class="lpr-info-row"><span class="lpr-info-label">Vehículo</span><span class="lpr-info-value">${data.vehiculoRegistrado ? (data.vehiculoDescripcion || 'Sí') : 'No registrado'}</span></div>
                <div class="lpr-info-row"><span class="lpr-info-label">Propietario</span><span class="lpr-info-value">${data.usuarioNombre || '—'}</span></div>
                <div class="lpr-info-row"><span class="lpr-info-label">Usuario</span><span class="lpr-info-value">${data.usuarioActivo ? '<span class="lpr-info-badge ok">Activo</span>' : '<span class="lpr-info-badge err">Inactivo</span>'}</span></div>
                <div class="lpr-info-row"><span class="lpr-info-label">Parqueo</span><span class="lpr-info-value">${data.parqueoActivo ? `Dentro (${data.espacioActual})` : 'Fuera'}</span></div>
                ${data.membresiaActiva ? `<div class="lpr-info-row"><span class="lpr-info-label">Vence</span><span class="lpr-info-value">${formatFecha(data.membresiaVencimiento)}</span></div>` : ''}
            </div>`;
    }

    function showCapturePhoto(fullCanvas) {
        capturePhoto.src = getPlateCropCanvas(fullCanvas).toDataURL('image/jpeg', 0.9);
        captureTime.textContent = `Foto: ${new Date().toLocaleString('es-CO')}`;
        captureResultPanel.classList.remove('d-none');
    }

    function hideCapturePhoto() {
        captureResultPanel.classList.add('d-none');
        capturePhoto.removeAttribute('src');
    }

    function setGateState(state, options = {}) {
        gateScene.classList.remove(
            'gate-open', 'gate-denied', 'gate-processing', 'gate-motion',
            'gate-open-member', 'gate-open-occasional'
        );
        gateBarrier.classList.remove('gate-barrier-up');
        if (gateLeverArm) gateLeverArm.classList.remove('lever-pulled');
        if (gateLever) gateLever.classList.add('d-none');

        switch (state) {
            case 'idle':
                gateStatusText.textContent = 'Barrera cerrada';
                gateClienteText.textContent = 'Esperando vehículo';
                gateDetalleText.textContent = 'Active la cámara LPR';
                break;
            case 'watching':
                gateStatusText.textContent = 'Listo';
                gateClienteText.textContent = 'Monitoreo en vivo';
                gateDetalleText.textContent = 'Enfoque la placa en la guía ABC123';
                break;
            case 'processing':
                gateScene.classList.add('gate-processing');
                gateStatusText.textContent = 'Verificando acceso...';
                gateClienteText.textContent = options.placa ? `Placa ${options.placa}` : 'Leyendo placa';
                gateDetalleText.textContent = 'Consultando membresía';
                break;
            case 'open':
                gateScene.classList.add('gate-open');
                if (options.membresiaActiva) {
                    gateScene.classList.add('gate-open-member');
                } else {
                    gateScene.classList.add('gate-open-occasional');
                }
                gateBarrier.classList.add('gate-barrier-up');
                if (gateLever) gateLever.classList.remove('d-none');
                if (gateLeverArm) gateLeverArm.classList.add('lever-pulled');
                gateStatusText.textContent = 'ACCESO PERMITIDO';
                if (options.membresiaActiva) {
                    gateClienteText.textContent = 'Membresía activa';
                    gateDetalleText.textContent = `${options.tipoMembresia || 'Membresía'} · Pase libre`;
                } else {
                    gateClienteText.textContent = 'Usuario ocasional';
                    gateDetalleText.textContent = 'Ingreso autorizado · Pago al salir';
                }
                break;
            case 'denied':
                gateScene.classList.add('gate-denied');
                gateStatusText.textContent = 'Acceso denegado';
                gateClienteText.textContent = options.titulo || 'No autorizado';
                gateDetalleText.textContent = options.detalle || 'Revise la placa o el registro';
                break;
        }
    }

    function flashCapture() {
        captureFlash.classList.remove('d-none');
        captureFlash.classList.add('capture-flash-active');
        setTimeout(() => captureFlash.classList.remove('capture-flash-active'), 180);
    }

    function showResult(ok, msg) {
        resultPanel.classList.remove('d-none', 'alert-success', 'alert-danger');
        resultPanel.classList.add(ok ? 'alert-success' : 'alert-danger');
        resultPanel.textContent = msg;
    }

    function showManualPanel(hint, rawText) {
        if (!manualPlacaPanel) return;
        manualPlacaPanel.classList.remove('d-none');
        if (manualPlacaInput) {
            manualPlacaInput.value = hint || '';
            manualPlacaInput.focus();
        }
        if (ocrDebugText) {
            ocrDebugText.textContent = rawText
                ? `OCR no seguro. Lectura: "${rawText}"`
                : 'OCR no seguro. Ingrese la placa manualmente (ABC123).';
        }
    }

    function hideManualPanel() {
        manualPlacaPanel?.classList.add('d-none');
        if (ocrDebugText) ocrDebugText.textContent = '';
    }

    function setOcrDebug(msg) {
        if (ocrDebugText && scanning) ocrDebugText.textContent = msg;
    }

    function preprocessPlate(source, mode, maxW = 960) {
        const scale = Math.min(3, maxW / Math.max(source.width, 1));
        const out = document.createElement('canvas');
        out.width = Math.max(1, Math.floor(source.width * scale));
        out.height = Math.max(1, Math.floor(source.height * scale));
        const ctx = out.getContext('2d', { willReadFrequently: true });
        ctx.drawImage(source, 0, 0, out.width, out.height);
        const img = ctx.getImageData(0, 0, out.width, out.height);
        const d = img.data;
        const gray = new Uint8Array(out.width * out.height);
        for (let i = 0, j = 0; j < gray.length; i += 4, j++) {
            gray[j] = (0.299 * d[i] + 0.587 * d[i + 1] + 0.114 * d[i + 2]) | 0;
        }
        let sum = 0;
        for (const g of gray) sum += g;
        const mean = sum / gray.length;

        for (let j = 0, i = 0; j < gray.length; j++, i += 4) {
            let g = gray[j];
            if (mode === 'sharp') {
                g = Math.max(0, Math.min(255, (g - 128) * 2.8 + 128));
            }
            let v;
            if (mode === 'invert') {
                v = (255 - g) > mean ? 255 : 0;
            } else if (mode === 'adaptive') {
                v = g > mean * 0.92 ? 255 : 0;
            } else if (mode === 'sharp') {
                v = g > 128 ? 255 : 0;
            } else {
                v = g > 115 ? 255 : 0;
            }
            d[i] = d[i + 1] = d[i + 2] = v;
        }
        ctx.putImageData(img, 0, 0);
        return out;
    }

    function splitPlateHalves(crop) {
        const split = Math.floor(crop.width * 0.52);
        const letters = document.createElement('canvas');
        letters.width = split;
        letters.height = crop.height;
        letters.getContext('2d').drawImage(crop, 0, 0, split, crop.height, 0, 0, split, crop.height);

        const digits = document.createElement('canvas');
        digits.width = crop.width - split;
        digits.height = crop.height;
        digits.getContext('2d').drawImage(crop, split, 0, digits.width, crop.height, 0, 0, digits.width, crop.height);
        return { letters, digits };
    }

    function votePlate(votes, plate, confidence) {
        if (!plate) return;
        if (!votes[plate]) votes[plate] = { count: 0, conf: 0 };
        votes[plate].count++;
        votes[plate].conf = Math.max(votes[plate].conf, confidence);
    }

    function pickBestFromVotes(votes) {
        let best = null, bestScore = -1;
        for (const [plate, info] of Object.entries(votes)) {
            const score = info.count * 100 + info.conf;
            if (score > bestScore) {
                bestScore = score;
                best = { plate, count: info.count, confidence: info.conf };
            }
        }
        return best;
    }

    async function ocrCanvas(canvasEl, whitelist) {
        await ocrWorker.setParameters({
            tessedit_char_whitelist: whitelist,
            tessedit_pageseg_mode: '7'
        });
        const { data } = await ocrWorker.recognize(canvasEl);
        return { text: data.text || '', confidence: data.confidence || 0 };
    }

    async function readPlateOnce(cropCanvas) {
        await initWorker();
        const halves = splitPlateHalves(cropCanvas);
        const lPre = preprocessPlate(halves.letters, 'bin');
        const dPre = preprocessPlate(halves.digits, 'bin');
        const letters = await ocrCanvas(lPre, 'ABCDEFGHIJKLMNOPQRSTUVWXYZ');
        const digits = await ocrCanvas(dPre, '0123456789');

        const L = letters.text.toUpperCase().replace(/[^A-Z]/g, '').slice(0, 3);
        const D = digits.text.replace(/[^0-9]/g, '').slice(0, 3);
        if (L.length === 3 && D.length === 3) {
            return {
                plate: normalizePlate(L + D),
                confidence: (letters.confidence + digits.confidence) / 2
            };
        }

        const fullPre = preprocessPlate(cropCanvas, 'adaptive');
        const full = await ocrCanvas(fullPre, 'ABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789');
        return { plate: extractPlateFromText(full.text), confidence: full.confidence };
    }

    async function recognizeThreeTimes() {
        const votes = {};
        for (let pass = 0; pass < RECOGNITION_PASSES; pass++) {
            scanBadge.textContent = `Reconocimiento ${pass + 1}/${RECOGNITION_PASSES}`;
            ocrStatus.textContent = `Lectura ${pass + 1} de ${RECOGNITION_PASSES} — sin guardar foto aún`;
            setGateState('processing', { placa: '...' });
            gateDetalleText.textContent = `Analizando imagen (${pass + 1}/${RECOGNITION_PASSES})`;

            const frame = grabFrame();
            const result = await readPlateOnce(getPlateCropCanvas(frame));
            if (result.plate) votePlate(votes, result.plate, result.confidence);

            if (pass < RECOGNITION_PASSES - 1) await sleep(PASS_GAP_MS);
        }

        const best = pickBestFromVotes(votes);
        if (!best || best.count < 2) {
            return {
                accepted: false,
                plate: best?.plate || null,
                confidence: best?.confidence || 0,
                votes: best?.count || 0
            };
        }

        return {
            accepted: true,
            plate: best.plate,
            confidence: best.confidence,
            votes: best.count
        };
    }

    function openGateAnimated(consulta) {
        setGateState('open', {
            membresiaActiva: consulta.membresiaActiva,
            tipoMembresia: consulta.tipoMembresia
        });
        gateScene.classList.add('gate-lever-animate');
        setTimeout(() => gateScene.classList.remove('gate-lever-animate'), 2200);
    }

    function getPlateCropCanvas(full) {
        const { x, y, rw, rh } = plateCropRect(full.width, full.height);
        cropCanvas.width = rw;
        cropCanvas.height = rh;
        cropCanvas.getContext('2d').drawImage(full, x, y, rw, rh, 0, 0, rw, rh);
        return cropCanvas;
    }

    function grabFrame() {
        const w = video.videoWidth || 640, h = video.videoHeight || 480;
        canvas.width = w;
        canvas.height = h;
        canvas.getContext('2d').drawImage(video, 0, 0, w, h);
        return canvas;
    }

    function measureMotion(fullCanvas) {
        const { x, y, rw, rh } = plateCropRect(fullCanvas.width, fullCanvas.height);
        motionCanvas.width = rw;
        motionCanvas.height = rh;
        const ctx = motionCanvas.getContext('2d', { willReadFrequently: true });
        ctx.drawImage(fullCanvas, x, y, rw, rh, 0, 0, rw, rh);
        const img = ctx.getImageData(0, 0, rw, rh);
        const d = img.data;
        const len = rw * rh;
        const gray = new Uint8Array(len);
        for (let i = 0, j = 0; j < len; i += 4, j++) {
            gray[j] = (0.299 * d[i] + 0.587 * d[i + 1] + 0.114 * d[i + 2]) | 0;
        }
        if (!prevGray || prevGray.length !== len) {
            prevGray = gray;
            return 0;
        }
        let diff = 0;
        const step = 8;
        for (let i = 0; i < len; i += step) {
            diff += Math.abs(gray[i] - prevGray[i]);
        }
        prevGray = gray;
        return diff / (len / step);
    }

    async function initWorker() {
        if (ocrWorker) return ocrWorker;
        ocrStatus.textContent = 'Cargando motor OCR...';
        ocrWorker = await Tesseract.createWorker('eng', 1, { logger: () => {} });
        return ocrWorker;
    }

    async function registrarEntrada(placa, blob, confianza) {
        const form = new FormData();
        form.append('tipoCaptura', '1');
        form.append('placaManual', placa);
        form.append('metodoPagoSalida', metodoPago?.value || '1');
        if (confianza != null) form.append('confianzaOcr', String(confianza));
        if (blob) form.append('imagen', blob, 'captura.jpg');
        const res = await fetch('/api/parking/plates/scan', { method: 'POST', body: form });
        return res.json();
    }

    function cleanupRecentPlates() {
        const now = Date.now();
        for (const [plate, info] of recentPlates) {
            if (now - info.at >= NEXT_PLATE_WAIT_MS) recentPlates.delete(plate);
        }
    }

    function shouldSkipPlate(plate) {
        cleanupRecentPlates();
        const info = recentPlates.get(plate);
        return info != null && Date.now() - info.at < NEXT_PLATE_WAIT_MS;
    }

    function markPlateProcessed(plate) {
        recentPlates.set(plate, { at: Date.now(), ok: true });
    }

    function isAwaitingNextPlate() {
        return Date.now() < awaitingUntil;
    }

    function startWaitForNextPlate() {
        awaitingUntil = Date.now() + NEXT_PLATE_WAIT_MS;
    }

    function canProcessPlate(plate) {
        if (processing || recognizing || isAwaitingNextPlate()) return false;
        return !shouldSkipPlate(plate);
    }

    function setDisplayedPlate(plate) {
        displayedPlate = plate;
        displayedPlateAt = Date.now();
    }

    function clearDisplayedPlate(resetGate = true) {
        displayedPlate = null;
        displayedPlateAt = 0;
        clearPlacaDisplay();
        hideCapturePhoto();
        cameraWrapper.classList.remove('plate-detected');
        resultPanel.classList.add('d-none');
        if (resetGate && scanning) {
            setGateState('watching');
            scanBadge.textContent = 'Esperando vehículo...';
        }
    }

    async function finalizeEntry(placa, confianza = 100) {
        if (!canProcessPlate(placa)) return;

        processing = true;
        markPlateProcessed(placa);
        hideManualPanel();

        setGateState('processing', { placa });
        scanBadge.textContent = `Placa ${placa} confirmada`;
        ocrStatus.textContent = `Placa ${placa} — tomando 1 foto y registrando entrada...`;

        const frame = grabFrame();
        flashCapture();
        showPlacaDisplay(placa);
        placaInput.value = placa;

        capturedBlob = await new Promise(r => frame.toBlob(r, 'image/jpeg', 0.92));
        showCapturePhoto(frame);

        try {
            const data = await registrarEntrada(placa, capturedBlob, confianza);

            if (data.consulta) {
                renderVehicleInfo(data.consulta);
            }

            if (data.exito && data.consulta) {
                openGateAnimated(data.consulta);
                cameraWrapper.classList.add('plate-detected');
                ocrStatus.textContent = data.consulta.membresiaActiva
                    ? `Entrada: ${placa} · Membresía activa · Palanca abierta`
                    : `Entrada: ${placa} · Usuario ocasional · Palanca abierta`;
            } else {
                setGateState('denied', {
                    titulo: data.consulta?.placa ? `Placa ${data.consulta.placa}` : 'Acceso denegado',
                    detalle: data.mensaje
                });
            }

            showResult(data.exito, data.mensaje);
        } catch {
            setGateState('denied', { titulo: 'Error', detalle: 'No se pudo conectar con el servidor.' });
            showResult(false, 'Error de conexión.');
        }

        setDisplayedPlate(placa);
        scanBadge.textContent = `Mostrando ${placa}`;
        startWaitForNextPlate();
        processing = false;
    }

    async function tick() {
        if (!scanning) return;
        rafId = requestAnimationFrame(tick);

        const now = Date.now();
        if (now - lastTickAt < SCAN_INTERVAL_MS) return;
        lastTickAt = now;

        if (processing || recognizing || !video.videoWidth) return;

        if (isAwaitingNextPlate()) {
            const left = Math.ceil((awaitingUntil - now) / 1000);
            scanBadge.textContent = displayedPlate
                ? `${displayedPlate} · siguiente en ${left}s`
                : `Esperando siguiente placa (${left}s)`;
            return;
        }

        const full = grabFrame();
        const motion = measureMotion(full);

        if (motion < MOTION_TRIGGER) {
            scanBadge.textContent = displayedPlate
                ? `Última placa: ${displayedPlate}`
                : 'Esperando vehículo...';
            if (!displayedPlate) cameraWrapper.classList.remove('plate-detected');
            return;
        }

        if (now - lastRecognizeAttemptAt < RECOGNIZE_RETRY_MS) return;

        ocrBusy = true;
        recognizing = true;
        cameraWrapper.classList.add('plate-detected');

        try {
            const result = await recognizeThreeTimes();
            lastOcrHint = result.plate || '';

            if (result.accepted && result.plate) {
                setOcrDebug(`Confirmado ${result.votes}/${RECOGNITION_PASSES} lecturas: ${result.plate}`);
                hideManualPanel();
                await finalizeEntry(result.plate, result.confidence);
            } else if (lastOcrHint) {
                setGateState('watching');
                setOcrDebug(`Sin consenso (${result.votes || 0}/3). Sugerencia: ${lastOcrHint}`);
                showManualPanel(lastOcrHint, lastOcrHint);
            } else {
                setGateState('watching');
                setOcrDebug('No se leyó la placa. Confirme manualmente ABC123.');
                showManualPanel('', '');
            }
        } catch { /* ignore */ }
        finally {
            lastRecognizeAttemptAt = Date.now();
            recognizing = false;
            ocrBusy = false;
        }
    }

    function startScanLoop() {
        stopScanLoop();
        prevGray = null;
        lastTickAt = 0;
        rafId = requestAnimationFrame(tick);
    }

    function stopScanLoop() {
        if (rafId) { cancelAnimationFrame(rafId); rafId = null; }
    }

    function resetLpr() {
        processing = false;
        capturedBlob = null;
        prevGray = null;
        placaInput.value = '';
        awaitingUntil = 0;
        lastRecognizeAttemptAt = 0;
        recentPlates.clear();
        if (resetTimer) { clearTimeout(resetTimer); resetTimer = null; }
        clearDisplayedPlate(false);
        hideManualPanel();
        setGateState('idle');
    }

    async function startCamera() {
        try {
            resetLpr();
            if (stream) stream.getTracks().forEach(t => t.stop());
            stream = await navigator.mediaDevices.getUserMedia({
                video: {
                    facingMode: { ideal: 'environment' },
                    width: { ideal: 1920 },
                    height: { ideal: 1080 },
                    frameRate: { ideal: 30, min: 24 }
                },
                audio: false
            });
            video.srcObject = stream;
            await video.play();
            await initWorker();
            scanning = true;
            scanOverlay.classList.remove('d-none');
            btnStart.classList.add('d-none');
            btnStop.classList.remove('d-none');
            setGateState('watching');
            ocrStatus.textContent = '3 lecturas OCR → 1 foto → palanca → espera 6 s para la siguiente placa';
            startScanLoop();
        } catch (e) {
            ocrStatus.textContent = 'Cámara: ' + e.message;
        }
    }

    function stopCamera() {
        scanning = false;
        stopScanLoop();
        if (stream) { stream.getTracks().forEach(t => t.stop()); stream = null; }
        video.srcObject = null;
        scanOverlay.classList.add('d-none');
        btnStart.classList.remove('d-none');
        btnStop.classList.add('d-none');
        resetLpr();
    }

    btnStart.addEventListener('click', startCamera);
    btnStop.addEventListener('click', stopCamera);
    btnConfirmManualPlaca?.addEventListener('click', () => {
        const p = normalizePlate(manualPlacaInput?.value || '');
        if (!p) {
            ocrStatus.textContent = 'Formato inválido. Use 3 letras + 3 números (ABC123).';
            return;
        }
        finalizeEntry(p, 100);
    });
    manualPlacaInput?.addEventListener('keydown', e => {
        if (e.key === 'Enter') btnConfirmManualPlaca?.click();
    });
    setGateState('idle');

    if (typeof Tesseract !== 'undefined') {
        initWorker().catch(() => {});
    }
})();
