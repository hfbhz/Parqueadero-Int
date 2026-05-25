(() => {
    const PLATE_CAR = /^[A-Z]{3}\d{3}$/;
    const PLATE_MOTO = /^[A-Z]{3}\d{2}[A-Z]$/;
    const MOTION_TRIGGER = 9;
    const RECOGNITION_PASSES = 3;
    const PASS_GAP_MS = 400;
    const NEXT_PLATE_WAIT_MS = 6000;
    const SCAN_INTERVAL_MS = 40;
    const RECOGNIZE_RETRY_MS = 2500;

    const video = document.getElementById('cameraVideo');
    const canvas = document.getElementById('captureCanvas');
    const cropCanvas = document.getElementById('cropCanvas');
    const motionCanvas = document.createElement('canvas');
    const cameraWrapper = document.getElementById('cameraWrapper');
    const btnStart = document.getElementById('btnStartCamera');
    const btnStop = document.getElementById('btnStopCamera');
    const cameraIdInput = document.getElementById('cameraId');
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
    const motorStatus = document.getElementById('motorStatus');
    const paymentPanel = document.getElementById('paymentPanel');
    const paymentAmount = document.getElementById('paymentAmount');
    const paymentMethod = document.getElementById('paymentMethod');
    const btnConfirmPayment = document.getElementById('btnConfirmPayment');
    let pendingPaymentPlaca = null;
    let pendingPaymentConfianza = 100;

    let stream = null, ocrWorker = null, rafId = null, scanning = false, processing = false;
    let recognizing = false, awaitingUntil = 0, prevGray = null, lastTickAt = 0;
    let lastRecognizeAttemptAt = 0, displayedPlate = null;
    const recentPlates = new Map();
    const LETTER_FIX = { '0': 'O', '1': 'I', '8': 'B', '5': 'S', '2': 'Z', '6': 'G', '4': 'A' };
    const DIGIT_FIX = { 'O': '0', 'Q': '0', 'D': '0', 'I': '1', 'L': '1', 'Z': '2', 'S': '5', 'B': '8', 'G': '6' };

    const sleep = ms => new Promise(r => setTimeout(r, ms));
    const fixLetter = c => LETTER_FIX[c] || c;
    const fixDigit = c => DIGIT_FIX[c] || c;

    function normalizePlate(raw) {
        const s = (raw || '').toUpperCase().replace(/[^A-Z0-9]/g, '');
        if (s.length !== 6) return null;
        const car = s.slice(0, 3).split('').map(fixLetter).join('') + s.slice(3, 6).split('').map(fixDigit).join('');
        if (PLATE_CAR.test(car)) return car;
        const moto = s.slice(0, 3).split('').map(fixLetter).join('') + s.slice(3, 5).split('').map(fixDigit).join('') + fixLetter(s[5]);
        return PLATE_MOTO.test(moto) ? moto : null;
    }

    function extractPlateFromText(text) {
        if (!text) return null;
        const compact = text.toUpperCase().replace(/[^A-Z0-9]/g, '');
        for (let i = 0; i <= compact.length - 6; i++) {
            const p = normalizePlate(compact.substring(i, i + 6));
            if (p) return p;
        }
        return null;
    }

    function plateCropRect(w, h) {
        return { x: Math.floor(w * 0.04), y: Math.floor(h * 0.22), rw: Math.floor(w * 0.92), rh: Math.floor(h * 0.48) };
    }

    function showPlacaDisplay(plate) {
        gatePlacaLetters.textContent = plate.slice(0, 3);
        gatePlacaDigits.textContent = PLATE_MOTO.test(plate) ? plate.slice(3) : plate.slice(3, 6);
        gatePlacaBox?.classList.add('lpr-placa-active');
    }

    function renderVehicleInfo(data) {
        if (!data || !vehicleInfoPanel) return;
        const badge = data.membresiaActiva
            ? `<span class="lpr-info-badge ok">Membresía: ${data.tipoMembresia || 'Activa'}</span>`
            : `<span class="lpr-info-badge warn">Usuario ocasional — pago al salir</span>`;
        const montoRow = data.montoPendienteSalida != null
            ? `<div class="lpr-info-row"><span class="lpr-info-label">A pagar</span><span class="lpr-info-value text-warning fw-bold">$${Number(data.montoPendienteSalida).toLocaleString('es-CO')}</span></div>`
            : '';
        vehicleInfoPanel.innerHTML = `
            <div class="lpr-info-placa"><span class="letters">${data.placa.slice(0, 3)}</span><span class="digits">${data.placa.slice(3)}</span></div>
            ${badge}
            <div class="mt-3">
                <div class="lpr-info-row"><span class="lpr-info-label">Vehículo</span><span class="lpr-info-value">${data.vehiculoDescripcion || (data.vehiculoRegistrado ? 'Registrado' : 'No registrado')}</span></div>
                <div class="lpr-info-row"><span class="lpr-info-label">Propietario</span><span class="lpr-info-value">${data.usuarioNombre || '—'}</span></div>
                <div class="lpr-info-row"><span class="lpr-info-label">Parqueo</span><span class="lpr-info-value">${data.parqueoActivo ? `Dentro (${data.espacioActual})` : 'Fuera'}</span></div>
                ${montoRow}
            </div>`;
    }

    function setGateState(state, options = {}) {
        gateScene?.classList.remove('gate-open', 'gate-denied', 'gate-processing', 'gate-open-member', 'gate-open-occasional');
        gateBarrier?.classList.remove('gate-barrier-up');
        gateLeverArm?.classList.remove('lever-pulled');
        gateLever?.classList.add('d-none');
        if (state === 'open') {
            gateScene?.classList.add('gate-open', options.membresiaActiva ? 'gate-open-member' : 'gate-open-occasional');
            gateBarrier?.classList.add('gate-barrier-up');
            gateLever?.classList.remove('d-none');
            gateLeverArm?.classList.add('lever-pulled');
            gateStatusText.textContent = 'ACCESO PERMITIDO';
            gateClienteText.textContent = options.membresiaActiva ? 'Membresía activa' : 'Usuario ocasional';
        } else if (state === 'denied') {
            gateScene?.classList.add('gate-denied');
            gateStatusText.textContent = 'Acceso denegado';
            gateDetalleText.textContent = options.detalle || '';
        } else if (state === 'processing') {
            gateScene?.classList.add('gate-processing');
            gateStatusText.textContent = 'Verificando...';
        } else if (state === 'watching') {
            gateStatusText.textContent = 'Listo';
            gateDetalleText.textContent = 'Formatos: ABC123 o XYZ12A';
        } else {
            gateStatusText.textContent = 'Barrera cerrada';
            gateDetalleText.textContent = 'Active la cámara LPR';
        }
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

    function describeCameraError(err) {
        const name = err?.name || '';
        const msg = err?.message || String(err);
        if (name === 'NotAllowedError' || name === 'PermissionDeniedError')
            return 'Permiso denegado. En el candado de la barra de direcciones permita Cámara y recargue.';
        if (name === 'NotFoundError' || name === 'DevicesNotFoundError')
            return 'No hay cámara conectada o está en uso por otra aplicación (Teams, Zoom, etc.).';
        if (name === 'NotReadableError' || name === 'TrackStartError')
            return 'La cámara no responde. Cierre otras apps que la usen e intente de nuevo.';
        if (name === 'OverconstrainedError')
            return 'Cámara no compatible con la configuración. Elija otra en el selector e intente de nuevo.';
        if (name === 'SecurityError' || !window.isSecureContext)
            return 'Use https://localhost:7001 (HTTPS). En HTTP el navegador bloquea la cámara.';
        if (msg.includes('mediaDevices'))
            return 'Navegador sin soporte. Use Chrome o Edge actualizado.';
        return `Cámara: ${msg}`;
    }

    async function openCameraStream(preferredDeviceId) {
        const attempts = [];
        if (preferredDeviceId) {
            attempts.push({ video: { deviceId: { exact: preferredDeviceId } }, audio: false });
            attempts.push({ video: { deviceId: preferredDeviceId }, audio: false });
        }
        attempts.push(
            { video: { facingMode: { ideal: 'environment' }, width: { ideal: 1280 }, height: { ideal: 720 } }, audio: false },
            { video: { facingMode: 'user', width: { ideal: 1280 }, height: { ideal: 720 } }, audio: false },
            { video: { width: { ideal: 1280 }, height: { ideal: 720 } }, audio: false },
            { video: true, audio: false }
        );
        let last;
        for (const constraints of attempts) {
            try {
                return await navigator.mediaDevices.getUserMedia(constraints);
            } catch (e) {
                last = e;
                if (e.name === 'NotAllowedError' || e.name === 'SecurityError') throw e;
            }
        }
        throw last || new Error('No se pudo abrir la cámara');
    }

    async function fillVideoDeviceList() {
        const sel = document.getElementById('videoDeviceId');
        if (!sel || !navigator.mediaDevices?.enumerateDevices) return;
        const devices = await navigator.mediaDevices.enumerateDevices();
        const videos = devices.filter(d => d.kind === 'videoinput');
        const current = sel.value;
        sel.innerHTML = '<option value="">Cámara predeterminada</option>';
        videos.forEach((d, i) => {
            const opt = document.createElement('option');
            opt.value = d.deviceId;
            opt.textContent = d.label || `Cámara ${i + 1}`;
            sel.appendChild(opt);
        });
        if (current && [...sel.options].some(o => o.value === current)) sel.value = current;
    }

    async function initWorker() {
        if (ocrWorker || typeof Tesseract === 'undefined') return ocrWorker;
        ocrStatus.textContent = 'Cargando OCR local (Tesseract.js)...';
        ocrWorker = await Tesseract.createWorker('eng', 1, { logger: () => {} });
        return ocrWorker;
    }

    async function readPlateOnce(crop) {
        await initWorker();
        if (!ocrWorker) return { plate: null, confidence: 0 };
        await ocrWorker.setParameters({ tessedit_char_whitelist: 'ABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789', tessedit_pageseg_mode: '7' });
        const { data } = await ocrWorker.recognize(crop);
        return { plate: extractPlateFromText(data.text), confidence: data.confidence || 0 };
    }

    async function recognizeThreeTimes() {
        const votes = {};
        for (let pass = 0; pass < RECOGNITION_PASSES; pass++) {
            scanBadge.textContent = `OCR ${pass + 1}/${RECOGNITION_PASSES}`;
            const frame = grabFrame();
            const result = await readPlateOnce(getPlateCropCanvas(frame));
            if (result.plate) {
                votes[result.plate] = votes[result.plate] || { count: 0, conf: 0 };
                votes[result.plate].count++;
                votes[result.plate].conf = Math.max(votes[result.plate].conf, result.confidence);
            }
            if (pass < RECOGNITION_PASSES - 1) await sleep(PASS_GAP_MS);
        }
        let best = null, bestScore = -1;
        for (const [plate, info] of Object.entries(votes)) {
            const score = info.count * 100 + info.conf;
            if (score > bestScore) { bestScore = score; best = { plate, count: info.count, confidence: info.conf }; }
        }
        return best && best.count >= 2
            ? { accepted: true, plate: best.plate, confidence: best.confidence, votes: best.count }
            : { accepted: false, plate: best?.plate || null, votes: best?.count || 0 };
    }

    async function registrarScan(placa, blob, cropBlob, confianza, confirmarPago = false) {
        const form = new FormData();
        form.append('cameraId', cameraIdInput?.value || '0');
        form.append('tipoOperacion', tipoCaptura?.value || '1');
        form.append('placaManual', placa);
        form.append('metodoPagoSalida', paymentMethod?.value || metodoPago?.value || '1');
        form.append('confirmarPago', confirmarPago ? 'true' : 'false');
        if (confianza != null) form.append('confianzaOcr', String(confianza));
        if (blob) form.append('imagen', blob, 'captura.jpg');
        if (cropBlob) form.append('recorte', cropBlob, 'recorte.jpg');
        const res = await fetch('/api/lpr/scan', { method: 'POST', body: form });
        return res.json();
    }

    function showPaymentPanel(placa, monto, confianza) {
        pendingPaymentPlaca = placa;
        pendingPaymentConfianza = confianza;
        if (paymentAmount) paymentAmount.textContent = `$${Number(monto).toLocaleString('es-CO')}`;
        paymentPanel?.classList.remove('d-none');
        manualPlacaPanel?.classList.add('d-none');
        setGateState('denied', { detalle: `Debe cancelar $${Number(monto).toLocaleString('es-CO')} para salir.` });
    }

    function hidePaymentPanel() {
        paymentPanel?.classList.add('d-none');
        pendingPaymentPlaca = null;
    }

    async function finalizeEntry(placa, confianza = 100, confirmarPago = false) {
        if (processing || (!confirmarPago && Date.now() < awaitingUntil)) return;
        processing = true;
        if (!confirmarPago) recentPlates.set(placa, { at: Date.now() });
        if (!confirmarPago) manualPlacaPanel?.classList.add('d-none');
        setGateState('processing', { placa });
        const frame = grabFrame();
        const crop = getPlateCropCanvas(frame);
        showPlacaDisplay(placa);
        capturePhoto.src = crop.toDataURL('image/jpeg', 0.9);
        captureTime.textContent = new Date().toLocaleString('es-CO');
        captureResultPanel?.classList.remove('d-none');
        captureFlash?.classList.remove('d-none');
        setTimeout(() => captureFlash?.classList.add('d-none'), 180);

        const blob = await new Promise(r => frame.toBlob(r, 'image/jpeg', 0.92));
        const cropBlob = await new Promise(r => crop.toBlob(r, 'image/jpeg', 0.9));

        try {
            const data = await registrarScan(placa, blob, cropBlob, confianza, confirmarPago);
            const info = data.vehiculoInfo || data.consulta;
            if (info) renderVehicleInfo(info);

            if (data.requiereConfirmacionPago && !confirmarPago) {
                showPaymentPanel(placa, data.montoPendiente ?? info?.montoPendienteSalida ?? 0, confianza);
                resultPanel.classList.remove('d-none', 'alert-success');
                resultPanel.classList.add('alert-warning');
                resultPanel.textContent = data.mensaje;
                processing = false;
                return;
            }

            hidePaymentPanel();
            if (data.exito) {
                setGateState('open', { membresiaActiva: info?.membresiaActiva, tipoMembresia: info?.tipoMembresia });
                ocrStatus.textContent = data.mensaje;
            } else {
                setGateState('denied', { detalle: data.mensaje });
            }
            resultPanel.classList.remove('d-none', 'alert-success', 'alert-danger', 'alert-warning');
            resultPanel.classList.add(data.exito ? 'alert-success' : 'alert-danger');
            resultPanel.textContent = data.mensaje;
            displayedPlate = placa;
        } catch {
            setGateState('denied', { detalle: 'Error de conexión' });
        }
        awaitingUntil = Date.now() + NEXT_PLATE_WAIT_MS;
        processing = false;
    }

    async function tick() {
        if (!scanning) return;
        rafId = requestAnimationFrame(tick);
        const now = Date.now();
        if (now - lastTickAt < SCAN_INTERVAL_MS || processing || recognizing) return;
        lastTickAt = now;
        if (now < awaitingUntil) {
            scanBadge.textContent = displayedPlate ? `${displayedPlate} · espera ${Math.ceil((awaitingUntil - now) / 1000)}s` : 'Esperando...';
            return;
        }
        const full = grabFrame();
        const { x, y, rw, rh } = plateCropRect(full.width, full.height);
        motionCanvas.width = rw; motionCanvas.height = rh;
        const ctx = motionCanvas.getContext('2d');
        ctx.drawImage(full, x, y, rw, rh, 0, 0, rw, rh);
        const d = ctx.getImageData(0, 0, rw, rh).data;
        const len = rw * rh;
        const gray = new Uint8Array(len);
        for (let i = 0, j = 0; j < len; i += 4, j++) gray[j] = (0.299 * d[i] + 0.587 * d[i + 1] + 0.114 * d[i + 2]) | 0;
        if (!prevGray) { prevGray = gray; return; }
        let diff = 0;
        for (let i = 0; i < len; i += 8) diff += Math.abs(gray[i] - prevGray[i]);
        prevGray = gray;
        if (diff / (len / 8) < MOTION_TRIGGER || now - lastRecognizeAttemptAt < RECOGNIZE_RETRY_MS) return;

        recognizing = true;
        try {
            const result = await recognizeThreeTimes();
            if (result.accepted && result.plate) await finalizeEntry(result.plate, result.confidence);
            else if (result.plate) {
                manualPlacaPanel?.classList.remove('d-none');
                manualPlacaInput.value = result.plate;
                if (ocrDebugText) ocrDebugText.textContent = `Sin consenso. Sugerencia: ${result.plate}`;
            }
        } finally {
            lastRecognizeAttemptAt = Date.now();
            recognizing = false;
        }
    }

    async function checkMotor() {
        try {
            const res = await fetch('/api/lpr/health');
            const data = await res.json();
            if (motorStatus) {
                motorStatus.textContent = data.disponible ? `Motor OCR: ${data.mensaje}` : 'Motor Python offline — OCR local activo';
                motorStatus.className = data.disponible ? 'small text-success' : 'small text-warning';
            }
        } catch {
            if (motorStatus) motorStatus.textContent = 'Motor Python offline — OCR local activo';
        }
    }

    async function startCamera() {
        if (!video) return;
        if (!window.isSecureContext) {
            ocrStatus.textContent = describeCameraError({ name: 'SecurityError' });
            ocrStatus.className = 'small text-danger';
            return;
        }
        if (!navigator.mediaDevices?.getUserMedia) {
            ocrStatus.textContent = describeCameraError(new Error('navigator.mediaDevices no disponible'));
            ocrStatus.className = 'small text-danger';
            return;
        }
        ocrStatus.textContent = 'Solicitando permiso de cámara…';
        ocrStatus.className = 'small text-muted';
        try {
            if (stream) stream.getTracks().forEach(t => t.stop());
            const deviceId = document.getElementById('videoDeviceId')?.value || '';
            stream = await openCameraStream(deviceId || undefined);
            video.srcObject = stream;
            video.muted = true;
            video.playsInline = true;
            await new Promise((resolve, reject) => {
                if (video.readyState >= 1) return resolve();
                video.onloadedmetadata = () => resolve();
                video.onerror = () => reject(new Error('No se pudo reproducir el video'));
                setTimeout(() => resolve(), 3000);
            });
            await video.play();
            await fillVideoDeviceList();
            scanning = true;
            prevGray = null;
            scanOverlay?.classList.remove('d-none');
            btnStart?.classList.add('d-none');
            btnStop?.classList.remove('d-none');
            setGateState('watching');
            ocrStatus.textContent = 'Cámara activa · 3 lecturas OCR → foto → palanca';
            ocrStatus.className = 'small text-success';
            requestAnimationFrame(tick);
            initWorker().catch(e => {
                ocrStatus.textContent = `Cámara OK. OCR local no cargó: ${e.message}`;
                ocrStatus.className = 'small text-warning';
            });
        } catch (e) {
            ocrStatus.textContent = describeCameraError(e);
            ocrStatus.className = 'small text-danger';
        }
    }

    btnStart?.addEventListener('click', startCamera);

    document.getElementById('videoDeviceId')?.addEventListener('change', () => {
        if (scanning) startCamera();
    });

    btnStop?.addEventListener('click', () => {
        scanning = false;
        if (rafId) cancelAnimationFrame(rafId);
        stream?.getTracks().forEach(t => t.stop());
        video.srcObject = null;
        btnStart?.classList.remove('d-none');
        btnStop?.classList.add('d-none');
        scanOverlay?.classList.add('d-none');
        setGateState('idle');
    });

    btnConfirmPayment?.addEventListener('click', () => {
        if (pendingPaymentPlaca) finalizeEntry(pendingPaymentPlaca, pendingPaymentConfianza, true);
    });

    btnConfirmManualPlaca?.addEventListener('click', () => {
        const p = normalizePlate(manualPlacaInput?.value);
        if (p) finalizeEntry(p, 100);
        else ocrStatus.textContent = 'Formato inválido (ABC123 o XYZ12A)';
    });

    if (typeof signalR !== 'undefined') {
        const hub = new signalR.HubConnectionBuilder().withUrl('/hubs/lpr').withAutomaticReconnect().build();
        hub.on('PlateDetected', d => { if (d?.placaDetectada) showPlacaDisplay(d.placaDetectada); });
        hub.start().catch(() => {});
    }

    checkMotor();
    setGateState('idle');

    if (!window.isSecureContext) {
        ocrStatus.textContent = 'Abra la app con https://localhost:7001 para usar la cámara.';
        ocrStatus.className = 'small text-warning';
    } else if (typeof Tesseract === 'undefined') {
        ocrStatus.textContent = 'Tesseract.js no cargó (CDN). La cámara puede funcionar; recargue la página.';
        ocrStatus.className = 'small text-warning';
    } else {
        initWorker().catch(() => {});
    }
})();
