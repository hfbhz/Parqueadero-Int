(() => {
    const GRID = 20;
    const MIN_ELEM = { w: 40, h: 40 };
    const ESTADOS = ['estado-libre', 'estado-ocupado', 'estado-reservado', 'estado-lavado', 'estado-mantenimiento'];
    const VIA_PRESETS = {
        h: { ancho: 280, alto: 44, etiqueta: 'Vía horizontal' },
        v: { ancho: 44, alto: 280, etiqueta: 'Vía vertical' }
    };
    const TIPO_ELEMENTO = {
        1: { cls: 'map-via', icon: 'bi-signpost-split', resizable: true },
        2: { cls: 'map-columna', icon: 'bi-square-fill', resizable: true, square: true },
        3: { cls: 'map-ascensor', icon: 'bi-building', resizable: true },
        4: { cls: 'map-lavado', icon: 'bi-droplet-half', resizable: true },
        5: { cls: 'map-entrada', icon: 'bi-box-arrow-in-right', resizable: true },
        6: { cls: 'map-salida', icon: 'bi-box-arrow-right', resizable: true },
        7: { cls: 'map-columna-redonda', icon: 'bi-circle-fill', resizable: true, square: true }
    };

    let editMode = false;
    let dragState = null;
    let groupDragState = null;
    let marqueeState = null;
    let resizeState = null;
    let rotateState = null;
    let selectedEspacioId = null;
    let selectedElementoId = null;
    let moved = false;
    let mapClientView = false;
    let mapPublicView = false;
    const ESTADO_LIBRE = 1;

    const SELECT_CLASS = 'map-selected';
    const MARQUEE_MIN = 4;

    const snap = v => Math.round(v / GRID) * GRID;

    function getMapPoint(ev, map) {
        const rect = map.getBoundingClientRect();
        return {
            x: ev.clientX - rect.left + map.scrollLeft,
            y: ev.clientY - rect.top + map.scrollTop
        };
    }

    function clearMapSelection(map) {
        map.querySelectorAll(`.parking-space.${SELECT_CLASS}, .map-element.${SELECT_CLASS}`)
            .forEach(el => el.classList.remove(SELECT_CLASS));
    }

    function getSelectedMapItems(map) {
        return [...map.querySelectorAll(`.parking-space.${SELECT_CLASS}, .map-element.${SELECT_CLASS}`)];
    }

    function getItemMapRect(el, map) {
        const mapRect = map.getBoundingClientRect();
        const r = el.getBoundingClientRect();
        return {
            left: r.left - mapRect.left + map.scrollLeft,
            top: r.top - mapRect.top + map.scrollTop,
            right: r.right - mapRect.left + map.scrollLeft,
            bottom: r.bottom - mapRect.top + map.scrollTop
        };
    }

    function rectsIntersect(a, b) {
        return !(a.right < b.left || a.left > b.right || a.bottom < b.top || a.top > b.bottom);
    }

    function restoreItemZIndex(el) {
        const kind = el.dataset.tipo;
        if (kind === 'espacio') el.style.zIndex = '5';
        else el.style.zIndex = elementoZIndex(parseInt(el.dataset.elementoTipo, 10));
    }

    function updateMarqueeBox(boxEl, state) {
        const left = Math.min(state.startX, state.currentX);
        const top = Math.min(state.startY, state.currentY);
        const w = Math.abs(state.currentX - state.startX);
        const h = Math.abs(state.currentY - state.startY);
        boxEl.style.left = `${left}px`;
        boxEl.style.top = `${top}px`;
        boxEl.style.width = `${w}px`;
        boxEl.style.height = `${h}px`;
    }

    function applyMarqueeSelection(map, state) {
        const sel = {
            left: Math.min(state.startX, state.currentX),
            top: Math.min(state.startY, state.currentY),
            right: Math.max(state.startX, state.currentX),
            bottom: Math.max(state.startY, state.currentY)
        };
        map.querySelectorAll('.parking-space, .map-element').forEach(el => {
            const r = getItemMapRect(el, map);
            const hit = rectsIntersect(sel, r);
            el.classList.toggle(SELECT_CLASS, hit);
        });
    }

    function bindMapMarquee(map) {
        map.addEventListener('mousedown', ev => {
            if (!editMode || ev.button !== 0) return;
            if (ev.target.closest('.parking-space, .map-element, .map-resize-handle, .map-rotate-handle, .map-selection-marquee')) return;
            if (ev.target !== map) return;

            ev.preventDefault();
            const pt = getMapPoint(ev, map);
            const boxEl = document.createElement('div');
            boxEl.className = 'map-selection-marquee';
            map.appendChild(boxEl);
            clearMapSelection(map);
            marqueeState = {
                map,
                boxEl,
                startX: pt.x,
                startY: pt.y,
                currentX: pt.x,
                currentY: pt.y
            };
            updateMarqueeBox(boxEl, marqueeState);
        });
    }

    function formatTiempo(minutos) {
        if (minutos == null || minutos < 0) return '';
        if (minutos < 60) return `${minutos} min`;
        const h = Math.floor(minutos / 60);
        const m = minutos % 60;
        return m ? `${h}h ${m}m` : `${h}h`;
    }

    function estadoClass(estado) {
        return ESTADOS[(estado || 1) - 1] || 'estado-libre';
    }

    function elementoZIndex(tipo) {
        return [5, 6].includes(tipo) ? '3' : '1';
    }

    function normalizeRotacion(deg) {
        const r = Math.round(deg) % 360;
        return r < 0 ? r + 360 : r;
    }

    function applyEspacioRotacion(el, deg) {
        const r = normalizeRotacion(deg);
        el.dataset.rotacion = r;
        el.style.transform = r ? `rotate(${r}deg)` : '';
    }

    function getEspacioCenter(el) {
        const rect = el.getBoundingClientRect();
        return { cx: rect.left + rect.width / 2, cy: rect.top + rect.height / 2 };
    }

    function setModalEstadoVisible(show) {
        document.getElementById('modalEstadoWrap')?.classList.toggle('d-none', !show);
    }

    function setText(id, text) {
        const el = document.getElementById(id);
        if (el) el.textContent = text ?? '—';
    }

    function setRowVisible(rowId, show) {
        document.getElementById(rowId)?.classList.toggle('d-none', !show);
    }

    function formatMonto(val) {
        if (val == null || val === '') return '—';
        const n = Number(val);
        return Number.isFinite(n) ? `$${n.toLocaleString('es-CO', { maximumFractionDigits: 0 })}` : '—';
    }

    function tipoClienteBadgeClass(tipo) {
        const t = (tipo || '').toLowerCase();
        if (t.includes('membres')) return 'map-modal-badge-membresia';
        if (t.includes('ocasional')) return 'map-modal-badge-ocasional';
        return 'map-modal-badge-cliente';
    }

    function clearModalTraslado() {
        document.getElementById('modalTrasladoWrap')?.classList.add('d-none');
        const sel = document.getElementById('modalTrasladoDestino');
        if (sel) sel.innerHTML = '<option value="">Seleccione cupo libre…</option>';
    }

    async function loadCuposLibres(excluirId) {
        const res = await fetch(`/api/parking/espacios/libres?excluir=${excluirId || ''}`, { credentials: 'same-origin' });
        if (!res.ok) return [];
        return res.json();
    }

    function fillTrasladoSelect(cupos) {
        const sel = document.getElementById('modalTrasladoDestino');
        if (!sel) return;
        sel.innerHTML = '<option value="">Seleccione cupo libre…</option>';
        (cupos || []).forEach(c => {
            const opt = document.createElement('option');
            opt.value = c.id ?? c.Id;
            opt.textContent = c.numero ?? c.Numero;
            sel.appendChild(opt);
        });
    }

    async function setupModalTraslado(espacioId, detalle) {
        clearModalTraslado();
        const estado = detalle?.estado ?? detalle?.Estado;
        const v = detalle?.vehiculo ?? detalle?.Vehiculo;
        const parqueoId = v?.parqueoId ?? v?.ParqueoId;
        if (estado !== 2 || !parqueoId) return;

        const cupos = await loadCuposLibres(espacioId);
        if (!cupos.length) return;

        document.getElementById('modalTrasladoWrap')?.classList.remove('d-none');
        fillTrasladoSelect(cupos);
    }

    let lastDesgloseTarifa = null;

    function hideFacturaDesglose() {
        document.getElementById('modalFacturaDesglose')?.classList.add('d-none');
    }

    function renderFacturaDesglose(d) {
        if (!d) return;
        const lineas = d.lineas ?? d.Lineas ?? [];
        const body = document.getElementById('modalFacturaDesgloseBody');
        if (!body) return;
        body.innerHTML = '';
        lineas.forEach(ln => {
            const tr = document.createElement('tr');
            const monto = ln.monto ?? ln.Monto ?? 0;
            tr.innerHTML = `<td>${ln.concepto ?? ln.Concepto}</td><td class="text-muted small">${ln.detalle ?? ln.Detalle}</td><td class="text-end">${monto > 0 ? formatMonto(monto) : '—'}</td>`;
            body.appendChild(tr);
        });
        const total = d.total ?? d.Total ?? 0;
        setText('modalFacturaTotal', formatMonto(total));
        const nota = d.nota ?? d.Nota;
        const notaEl = document.getElementById('modalFacturaNota');
        if (notaEl) {
            if (nota) {
                notaEl.textContent = nota;
                notaEl.classList.remove('d-none');
            } else {
                notaEl.classList.add('d-none');
            }
        }
        document.getElementById('modalFacturaDesglose')?.classList.remove('d-none');
    }

    function toggleFacturaDesglose() {
        if (!lastDesgloseTarifa) return;
        const panel = document.getElementById('modalFacturaDesglose');
        if (!panel) return;
        if (panel.classList.contains('d-none')) renderFacturaDesglose(lastDesgloseTarifa);
        else hideFacturaDesglose();
    }

    function setModalSalidaVisible(parqueoId) {
        const url = parqueoId ? `/Admin/Parqueos/Salida/${parqueoId}` : '#';
        document.getElementById('modalSalidaWrap')?.classList.toggle('d-none', !parqueoId);
        const btn = document.getElementById('btnModalRegistrarSalida');
        if (btn) btn.href = url;
    }

    function clearModalVehiculo() {
        clearModalTraslado();
        setModalSalidaVisible(null);
        lastDesgloseTarifa = null;
        hideFacturaDesglose();
        document.getElementById('modalVehiculoWrap')?.classList.add('d-none');
        document.getElementById('modalVehiculoVacio')?.classList.add('d-none');
        document.getElementById('modalPlacaImgLink')?.classList.add('d-none');
        document.getElementById('modalPlacaSinFoto')?.classList.remove('d-none');
        ['modalVMembresiaRow', 'modalVMontoRow', 'modalVReservaRow', 'modalVLavadoRow', 'modalVMensaje'].forEach(id => {
            document.getElementById(id)?.classList.add('d-none');
        });
    }

    function fillModalVehiculo(detalle) {
        clearModalVehiculo();
        const estado = detalle.estado ?? detalle.Estado;
        const v = detalle.vehiculo ?? detalle.Vehiculo;

        if (!v || estado === 1) {
            setModalSalidaVisible(null);
            document.getElementById('modalVehiculoVacio')?.classList.remove('d-none');
            return;
        }

        const placa = v.placa ?? v.Placa;
        const marca = v.marca ?? v.Marca;
        const modelo = v.modelo ?? v.Modelo;
        const color = v.color ?? v.Color;
        const tipoVeh = v.tipoVehiculo ?? v.TipoVehiculo;
        const cliente = v.clienteNombre ?? v.ClienteNombre;
        const tipoCliente = v.tipoCliente ?? v.TipoCliente;
        const membresiaActiva = v.membresiaActiva ?? v.MembresiaActiva;
        const tipoMembresia = v.tipoMembresia ?? v.TipoMembresia;
        const membresiaVence = v.membresiaVencimiento ?? v.MembresiaVencimiento;
        const entrada = v.entradaTexto ?? v.EntradaTexto;
        const tiempo = v.tiempoEstadia ?? v.TiempoEstadia;
        const monto = v.montoEstimado ?? v.MontoEstimado;
        const requierePago = v.requierePago ?? v.RequierePago;
        const imgUrl = v.imagenRecorteUrl ?? v.ImagenRecorteUrl ?? v.imagenPlacaUrl ?? v.ImagenPlacaUrl;
        const imgFull = v.imagenPlacaUrl ?? v.ImagenPlacaUrl ?? imgUrl;
        const reservaHasta = v.reservaHasta ?? v.ReservaHasta;
        const lavado = v.lavadoServicio ?? v.LavadoServicio;
        const mensaje = v.mensaje ?? v.Mensaje;
        const desglose = v.desgloseTarifa ?? v.DesgloseTarifa;
        const parqueoId = v.parqueoId ?? v.ParqueoId;
        lastDesgloseTarifa = desglose || null;
        hideFacturaDesglose();
        setModalSalidaVisible(parqueoId || null);

        document.getElementById('modalVehiculoWrap')?.classList.remove('d-none');
        setText('modalVPlaca', placa);
        setText('modalVVehiculo', `${tipoVeh} · ${marca} ${modelo}`.replace(/ · —/g, '').trim() || '—');
        setText('modalVColor', color);
        setText('modalVCliente', cliente);
        const tipoEl = document.getElementById('modalVTipoCliente');
        if (tipoEl) {
            tipoEl.textContent = tipoCliente || '—';
            tipoEl.className = `map-info-value ${tipoClienteBadgeClass(tipoCliente)}`;
        }
        setText('modalVEntrada', entrada || '—');
        setText('modalVTiempo', tiempo || '—');

        if (membresiaActiva && tipoMembresia) {
            setRowVisible('modalVMembresiaRow', true);
            setText('modalVMembresia', `${tipoMembresia}${membresiaVence ? ` · vence ${membresiaVence}` : ''}`);
        }

        if (desglose || (parqueoId && monto != null)) {
            setRowVisible('modalVMontoRow', true);
            const montoBtn = document.getElementById('modalVMontoBtn');
            if (montoBtn) {
                const total = desglose ? (desglose.total ?? desglose.Total) : monto;
                let label = formatMonto(total ?? 0);
                if (desglose?.membresiaActiva ?? desglose?.MembresiaActiva) label += ' (membresía)';
                else if (requierePago) label += ' · clic para desglose';
                else if (Number(total) > 0) label += ' · clic para desglose';
                else label += ' (sin cargo) · clic para desglose';
                montoBtn.textContent = label;
            }
        }

        if (reservaHasta) {
            setRowVisible('modalVReservaRow', true);
            setText('modalVReserva', reservaHasta);
        }

        if (lavado) {
            setRowVisible('modalVLavadoRow', true);
            setText('modalVLavado', lavado);
        }

        if (mensaje) {
            const msgEl = document.getElementById('modalVMensaje');
            if (msgEl) {
                msgEl.textContent = mensaje;
                msgEl.classList.remove('d-none');
            }
        }

        const img = document.getElementById('modalPlacaImg');
        const link = document.getElementById('modalPlacaImgLink');
        const sinFoto = document.getElementById('modalPlacaSinFoto');
        if (imgUrl && img && link && sinFoto) {
            img.src = imgUrl;
            link.href = imgFull || imgUrl;
            link.classList.remove('d-none');
            sinFoto.classList.add('d-none');
        }
    }

    async function loadEspacioDetalle(id) {
        const res = await fetch(`/api/parking/espacios/${id}/detalle`, { credentials: 'same-origin' });
        if (!res.ok) return null;
        return res.json();
    }

    function setModalRotacionVisible(show, value) {
        const wrap = document.getElementById('modalRotacionWrap');
        if (!wrap) return;
        wrap.classList.toggle('d-none', !show);
        if (show) {
            const v = normalizeRotacion(value ?? 0);
            document.getElementById('modalRotacion').value = v;
            document.getElementById('modalRotacionVal').textContent = `${v}°`;
        }
    }

    function clientEstadoLabel(estado) {
        switch (estado) {
            case 1: return 'Libre';
            case 2: return 'Ocupado';
            case 3: return 'Reservado';
            case 4: return 'Lavado';
            case 5: return 'Mantenimiento';
            default: return 'Cupo';
        }
    }

    function renderEspacio(e) {
        const el = document.createElement('div');
        const estado = e.estado ?? e.Estado;
        el.className = `parking-space ${estadoClass(estado)}`;
        el.dataset.id = e.id ?? e.Id;
        el.dataset.estado = estado;
        el.dataset.tipo = 'espacio';
        el.style.left = `${e.posicionX ?? e.PosicionX}px`;
        el.style.top = `${e.posicionY ?? e.PosicionY}px`;
        el.style.width = `${e.ancho ?? e.Ancho}px`;
        el.style.height = `${e.alto ?? e.Alto}px`;

        const numero = e.numero ?? e.Numero;
        const placa = e.placaActual ?? e.PlacaActual;
        const minutos = e.minutosOcupado ?? e.MinutosOcupado;
        const ocupado = estado === 2;
        const etiqueta = clientEstadoLabel(estado);

        if (mapClientView || mapPublicView) {
            el.classList.add('parking-space--client');
            if (mapPublicView) el.classList.add('parking-space--public');
            el.innerHTML = `
            <span class="ps-num">${numero}</span>
            <i class="bi bi-car-front-fill ps-car"></i>
            <span class="ps-placa d-none" aria-hidden="true"></span>
            <span class="ps-time">${etiqueta}</span>`;
            el.title = `${numero} · ${etiqueta}`;
        } else {
            el.innerHTML = `
            <span class="ps-num">${numero}</span>
            <i class="bi bi-car-front-fill ps-car"></i>
            ${placa ? `<span class="ps-placa">${placa}</span>` : '<span class="ps-placa">&nbsp;</span>'}
            <span class="ps-time">${ocupado && minutos != null ? formatTiempo(minutos) : (placa ? '' : 'Libre')}</span>`;
            el.title = `${numero} · ${ocupado ? placa : 'Disponible'}`;
        }

        applyEspacioRotacion(el, e.rotacion ?? e.Rotacion ?? 0);
        return el;
    }

    function getClientMapBounds(map) {
        const padding = 24;
        let maxX = 0;
        let maxY = 0;
        map.querySelectorAll('.parking-space, .map-element').forEach(item => {
            const left = parseInt(item.style.left, 10) || 0;
            const top = parseInt(item.style.top, 10) || 0;
            const w = parseInt(item.style.width, 10) || item.offsetWidth || 0;
            const h = parseInt(item.style.height, 10) || item.offsetHeight || 0;
            maxX = Math.max(maxX, left + w);
            maxY = Math.max(maxY, top + h);
        });
        return {
            width: Math.max(maxX + padding, 320),
            height: Math.max(maxY + padding, 240)
        };
    }

    function fitClientMapViewport() {
        const wrap = document.getElementById('clientMapWrap')
            || document.getElementById('publicMapWrap')
            || document.querySelector('.client-parking-map-wrap, .public-parking-map-wrap');
        const scaler = document.getElementById('clientMapScaler') || document.getElementById('publicMapScaler');
        const map = document.getElementById('parkingMap');
        if (!wrap || !map || !scaler) return;
        const readonlyMap = map.classList.contains('parking-map--client') || map.classList.contains('parking-map--public');
        if (!readonlyMap) return;

        const { width: contentW, height: contentH } = getClientMapBounds(map);
        map.style.width = `${contentW}px`;
        map.style.height = `${contentH}px`;
        map.style.minWidth = '0';
        map.style.minHeight = '0';
        map.style.transform = 'none';

        scaler.style.width = `${contentW}px`;
        scaler.style.height = `${contentH}px`;
        scaler.style.transform = 'none';

        const availableW = wrap.clientWidth;
        const availableH = wrap.clientHeight;
        if (availableW < 1 || availableH < 1) return;

        const scale = Math.min(availableW / contentW, availableH / contentH);
        scaler.style.transform = `scale(${scale})`;
        scaler.style.transformOrigin = 'center center';
        wrap.dataset.mapScale = String(scale);
    }

    function bindClientMapResize() {
        const wrap = document.getElementById('clientMapWrap')
            || document.getElementById('publicMapWrap')
            || document.querySelector('.client-parking-map-wrap, .public-parking-map-wrap');
        if (!wrap || wrap._clientMapResizeBound) return;
        wrap._clientMapResizeBound = true;
        if (typeof ResizeObserver !== 'undefined') {
            new ResizeObserver(() => fitClientMapViewport()).observe(wrap);
        }
        window.addEventListener('resize', () => {
            if (mapClientView || mapPublicView) fitClientMapViewport();
        });
        window.addEventListener('orientationchange', () => {
            setTimeout(() => fitClientMapViewport(), 120);
        });
    }

    window.fitClientMapViewport = fitClientMapViewport;

    function bindRotateEspacio(map, el) {
        el.querySelector('.map-rotate-handle')?.remove();
        const handle = document.createElement('div');
        handle.className = 'map-rotate-handle';
        handle.title = 'Rotar cupo (360°)';
        handle.innerHTML = '<i class="bi bi-arrow-clockwise"></i>';
        handle.addEventListener('mousedown', ev => {
            if (!editMode || ev.button !== 0) return;
            ev.stopPropagation();
            ev.preventDefault();
            moved = true;
            const { cx, cy } = getEspacioCenter(el);
            const startRot = parseInt(el.dataset.rotacion, 10) || 0;
            const startAngle = Math.atan2(ev.clientY - cy, ev.clientX - cx) * 180 / Math.PI;
            rotateState = { el, cx, cy, startRot, startAngle };
            el.classList.add('rotating');
            el.style.zIndex = '1000';
        });
        el.appendChild(handle);
    }

    function wireEspacio(map, el) {
        bindDrag(map, el);
        bindEspacioClick(el);
        bindRotateEspacio(map, el);
    }

    function refreshViaOrientation(el, label) {
        if (parseInt(el.dataset.elementoTipo, 10) !== 1) return;
        el.classList.remove('map-via-h', 'map-via-v');
        const w = el.offsetWidth;
        const h = el.offsetHeight;
        el.classList.add(w >= h ? 'map-via-h' : 'map-via-v');
        const txt = (label || el.querySelector('span')?.textContent || '').toLowerCase();
        el.classList.toggle('map-via-principal', txt.includes('principal'));
    }

    function setCount(key, value) {
        const el = document.querySelector(`[data-count="${key}"]`);
        if (el) el.textContent = value;
    }

    function refreshMapCounters() {
        const map = document.getElementById('parkingMap');
        if (!map) return;

        const espacios = map.querySelectorAll('.parking-space');
        const elems = map.querySelectorAll('.map-element');
        const byEstado = { 1: 0, 2: 0, 3: 0, 4: 0, 5: 0 };
        const byTipo = { 1: 0, 2: 0, 3: 0, 4: 0, 5: 0, 6: 0, 7: 0 };

        espacios.forEach(el => {
            const est = parseInt(el.dataset.estado, 10);
            if (byEstado[est] != null) byEstado[est]++;
        });
        elems.forEach(el => {
            const t = parseInt(el.dataset.elementoTipo, 10);
            if (byTipo[t] != null) byTipo[t]++;
        });

        setCount('espacio-total', espacios.length);
        setCount('espacio-libre', byEstado[1]);
        setCount('espacio-ocupado', byEstado[2]);
        setCount('espacio-reservado', byEstado[3]);
        setCount('espacio-lavado', byEstado[4]);
        setCount('espacio-mant', byEstado[5]);
        setCount('elem-via', byTipo[1]);
        let viaH = 0;
        let viaV = 0;
        map.querySelectorAll('.map-element[data-elemento-tipo="1"]').forEach(el => {
            if (el.offsetWidth >= el.offsetHeight) viaH++;
            else viaV++;
        });
        setCount('elem-via-h', viaH);
        setCount('elem-via-v', viaV);
        setCount('elem-columna', byTipo[2] + byTipo[7]);
        setCount('elem-ascensor', byTipo[3]);
        setCount('elem-lavado', byTipo[4]);
        setCount('elem-entrada', byTipo[5]);
        setCount('elem-salida', byTipo[6]);
        setCount('elem-total', elems.length);
    }

    function renderElemento(e) {
        const tipo = e.tipo ?? e.Tipo;
        const meta = TIPO_ELEMENTO[tipo] || TIPO_ELEMENTO[1];
        const el = document.createElement('div');
        el.className = `map-element ${meta.cls} editable`;
        if (meta.resizable) el.classList.add('resizable');
        el.dataset.id = e.id ?? e.Id;
        el.dataset.tipo = 'elemento';
        el.dataset.elementoTipo = tipo;
        el.style.left = `${e.posicionX ?? e.PosicionX}px`;
        el.style.top = `${e.posicionY ?? e.PosicionY}px`;
        el.style.width = `${e.ancho ?? e.Ancho}px`;
        el.style.height = `${e.alto ?? e.Alto}px`;
        el.style.zIndex = e.capa ?? e.Capa ?? elementoZIndex(tipo);
        const label = e.etiqueta ?? e.Etiqueta;
        el.innerHTML = `<div class="map-element-body"><i class="bi ${meta.icon}"></i><span>${label}</span></div>`;
        refreshViaOrientation(el, label);
        return el;
    }

    function bindResize(map, el) {
        const tipo = parseInt(el.dataset.elementoTipo, 10);
        const meta = TIPO_ELEMENTO[tipo];
        if (!meta?.resizable) return;

        el.querySelectorAll('.map-resize-handle').forEach(h => h.remove());
        const dirs = meta.square ? ['se'] : ['e', 's', 'se'];
        dirs.forEach(dir => {
            const handle = document.createElement('div');
            handle.className = `map-resize-handle map-resize-${dir}`;
            handle.title = dir === 'e' ? 'Ensanchar' : dir === 's' ? 'Alargar' : 'Redimensionar';
            handle.addEventListener('mousedown', ev => {
                if (!editMode || ev.button !== 0) return;
                ev.stopPropagation();
                ev.preventDefault();
                moved = true;
                resizeState = {
                    el,
                    dir,
                    square: !!meta.square,
                    startX: ev.clientX,
                    startY: ev.clientY,
                    startW: el.offsetWidth,
                    startH: el.offsetHeight
                };
                el.classList.add('resizing');
                el.style.zIndex = '1000';
            });
            el.appendChild(handle);
        });
    }

    function wireElemento(map, el) {
        bindDrag(map, el);
        bindElementoClick(el);
        bindResize(map, el);
    }

    function bindDrag(map, el) {
        el.addEventListener('mousedown', ev => {
            if (!editMode || ev.button !== 0 || ev.target.closest('.map-resize-handle, .map-rotate-handle')) return;
            ev.stopPropagation();
            moved = false;

            const multi = ev.ctrlKey || ev.metaKey;
            const wasSelected = el.classList.contains(SELECT_CLASS);
            if (multi) {
                el.classList.toggle(SELECT_CLASS);
                if (!el.classList.contains(SELECT_CLASS)) return;
            } else if (!wasSelected) {
                clearMapSelection(map);
                el.classList.add(SELECT_CLASS);
            }

            const selected = getSelectedMapItems(map);
            if (selected.length > 1) {
                groupDragState = {
                    map,
                    startX: ev.clientX,
                    startY: ev.clientY,
                    items: selected.map(item => ({
                        el: item,
                        kind: item.dataset.tipo,
                        left: parseInt(item.style.left, 10) || 0,
                        top: parseInt(item.style.top, 10) || 0
                    }))
                };
                selected.forEach(item => { item.style.zIndex = '1000'; });
                return;
            }

            const rect = map.getBoundingClientRect();
            dragState = {
                el,
                kind: el.dataset.tipo,
                startX: ev.clientX,
                startY: ev.clientY,
                offsetX: ev.clientX - rect.left - el.offsetLeft + map.scrollLeft,
                offsetY: ev.clientY - rect.top - el.offsetTop + map.scrollTop
            };
            el.style.zIndex = '1000';
        });
    }

    function getEspacioSize(el) {
        const w = parseInt(el.style.width, 10);
        const h = parseInt(el.style.height, 10);
        if (w > 0 && h > 0) return { ancho: w, alto: h };
        return { ancho: el.offsetWidth, alto: el.offsetHeight };
    }

    async function saveEspacioPos(el) {
        const { ancho, alto } = getEspacioSize(el);
        await fetch('/api/parking/espacios/posicion', {
            method: 'POST',
            headers: { 'Content-Type': 'application/json' },
            body: JSON.stringify({
                id: +el.dataset.id,
                posicionX: parseInt(el.style.left, 10),
                posicionY: parseInt(el.style.top, 10),
                ancho,
                alto,
                rotacion: parseInt(el.dataset.rotacion, 10) || 0
            })
        });
    }

    async function saveElementoPos(el) {
        await fetch('/api/parking/mapa/elementos/posicion', {
            method: 'POST',
            headers: { 'Content-Type': 'application/json' },
            body: JSON.stringify({
                id: +el.dataset.id,
                posicionX: parseInt(el.style.left, 10),
                posicionY: parseInt(el.style.top, 10),
                ancho: el.offsetWidth,
                alto: el.offsetHeight,
                etiqueta: el.querySelector('.map-element-body span')?.textContent
            })
        });
    }

    function wireEspacioClient() {
        /* Vista cliente: sin arrastre, modal ni edición */
    }

    function appendEspacioToMap(map, espacio) {
        const el = renderEspacio(espacio);
        if (mapClientView) wireEspacioClient(el);
        else wireEspacio(map, el);
        map.appendChild(el);
    }

    function updateEspacioDom(espacio) {
        const map = document.getElementById('parkingMap');
        if (!map) return;

        const id = espacio.id ?? espacio.Id;
        const estado = espacio.estado ?? espacio.Estado;
        const el = map.querySelector(`.parking-space[data-id="${id}"]`);

        if (mapClientView || mapPublicView) {
            if (el) {
                const fresh = renderEspacio(espacio);
                fresh.style.left = el.style.left;
                fresh.style.top = el.style.top;
                fresh.style.width = el.style.width;
                fresh.style.height = el.style.height;
                wireEspacioClient(fresh);
                el.replaceWith(fresh);
            } else {
                appendEspacioToMap(map, espacio);
            }
            if (typeof window.refreshClientMapLibres === 'function') window.refreshClientMapLibres();
            if (typeof window.refreshPublicCounters === 'function') window.refreshPublicCounters();
            requestAnimationFrame(() => fitClientMapViewport());
            return;
        }

        if (!el) return;
        const fresh = renderEspacio(espacio);
        fresh.style.left = el.style.left;
        fresh.style.top = el.style.top;
        fresh.style.width = el.style.width;
        fresh.style.height = el.style.height;
        wireEspacio(map, fresh);
        el.replaceWith(fresh);
        refreshMapCounters();
    }

    function applyEspacioVisual(el, data) {
        const estado = data.estado ?? data.Estado;
        const numero = data.numero ?? data.Numero;
        el.dataset.estado = estado;
        el.className = `parking-space ${estadoClass(estado)}`;
        const numEl = el.querySelector('.ps-num');
        if (numEl) numEl.textContent = numero;
        applyEspacioRotacion(el, data.rotacion ?? data.Rotacion ?? 0);
        el.title = `${numero} · cupo`;
    }

    function bindEspacioClick(el) {
        el.addEventListener('click', async () => {
            if (moved) return;
            selectedEspacioId = +el.dataset.id;
            selectedElementoId = null;
            const numero = el.querySelector('.ps-num')?.textContent || '';
            document.getElementById('modalNumero').textContent = numero;
            document.getElementById('modalNumeroInput').value = numero;
            document.getElementById('modalCupoEdicionWrap')?.classList.toggle('d-none', !editMode);
            document.getElementById('modalCupoEdicionSep')?.classList.toggle('d-none', !editMode);
            setModalEstadoVisible(editMode);
            document.getElementById('modalEstado').value = el.dataset.estado;
            document.getElementById('espacioModalTitle').textContent = 'Cupo de parqueo';
            document.getElementById('btnEliminarCupo')?.classList.toggle('d-none', !editMode);
            document.getElementById('btnEliminarElemento').classList.add('d-none');
            document.getElementById('btnGuardarEstado').classList.toggle('d-none', !editMode);
            setModalRotacionVisible(editMode, el.dataset.rotacion);

            clearModalVehiculo();
            const modal = bootstrap.Modal.getOrCreateInstance(document.getElementById('espacioModal'));
            modal.show();

            const detalle = await loadEspacioDetalle(selectedEspacioId);
            if (detalle) {
                fillModalVehiculo(detalle);
                await setupModalTraslado(selectedEspacioId, detalle);
            } else if (parseInt(el.dataset.estado, 10) === 1) {
                document.getElementById('modalVehiculoVacio')?.classList.remove('d-none');
            }
        });
    }

    function bindElementoClick(el) {
        el.addEventListener('click', ev => {
            if (!editMode || moved) return;
            ev.stopPropagation();
            selectedElementoId = +el.dataset.id;
            selectedEspacioId = null;
            document.getElementById('modalNumero').textContent = el.querySelector('.map-element-body span')?.textContent || 'Elemento';
            document.getElementById('modalNumeroWrap')?.classList.add('d-none');
            setModalEstadoVisible(false);
            document.getElementById('espacioModalTitle').textContent = 'Elemento del mapa';
            document.getElementById('btnEliminarCupo')?.classList.add('d-none');
            document.getElementById('btnGuardarEstado').classList.add('d-none');
            document.getElementById('btnEliminarElemento').classList.remove('d-none');
            setModalRotacionVisible(false);
            bootstrap.Modal.getOrCreateInstance(document.getElementById('espacioModal')).show();
        });
    }

    async function addElemento(tipo, extra = {}) {
        const map = document.getElementById('parkingMap');
        const body = {
            tipo,
            posicionX: snap(80 + Math.random() * 200),
            posicionY: snap(80 + Math.random() * 200)
        };
        if (extra.etiqueta) body.etiqueta = extra.etiqueta;
        if (extra.ancho) body.ancho = extra.ancho;
        if (extra.alto) body.alto = extra.alto;

        const res = await fetch('/api/parking/mapa/elementos', {
            method: 'POST',
            headers: { 'Content-Type': 'application/json' },
            body: JSON.stringify(body)
        });
        if (!res.ok) return;
        const data = await res.json();
        const el = renderElemento(data);
        wireElemento(map, el);
        map.appendChild(el);
        refreshMapCounters();
    }

    function syncEspaciosNumeros(espacios) {
        const map = document.getElementById('parkingMap');
        if (!map) return;
        (espacios || []).forEach(e => {
            const id = e.id ?? e.Id;
            const numero = e.numero ?? e.Numero;
            const el = map.querySelector(`.parking-space[data-id="${id}"]`);
            if (!el) return;
            const numEl = el.querySelector('.ps-num');
            if (numEl) numEl.textContent = numero;
            el.title = el.title?.replace(/^[^\·]+/, numero) || numero;
        });
    }

    const fetchOpts = { credentials: 'same-origin', headers: { 'Content-Type': 'application/json' } };

    async function readApiError(res, fallback) {
        try {
            const err = await res.json();
            return err.mensaje || err.title || err.detail || fallback;
        } catch {
            const text = await res.text().catch(() => '');
            return text || fallback;
        }
    }

    async function addEspacio() {
        const map = document.getElementById('parkingMap');
        const res = await fetch('/api/parking/espacios', {
            method: 'POST',
            ...fetchOpts,
            body: JSON.stringify({
                posicionX: snap(60 + Math.random() * 280),
                posicionY: snap(60 + Math.random() * 320),
                ancho: 100,
                alto: 60,
                rotacion: 0
            })
        });

        if (!res.ok) {
            alert(await readApiError(res, 'No se pudo crear el cupo.'));
            return;
        }

        const data = await res.json();
        const el = renderEspacio(data);
        wireEspacio(map, el);
        map.appendChild(el);
        refreshMapCounters();
    }

    async function deleteEspacio(id) {
        const map = document.getElementById('parkingMap');
        const res = await fetch(`/api/parking/espacios/${id}`, { method: 'DELETE', credentials: 'same-origin' });
        if (!res.ok) {
            alert(await readApiError(res, 'No se pudo eliminar el cupo.'));
            return;
        }
        const espacios = await res.json();
        map.querySelector(`.parking-space[data-id="${id}"]`)?.remove();
        syncEspaciosNumeros(espacios);
        refreshMapCounters();
    }

    window.initParkingMap = function (espacios, elementos, espacioIdFocus, options) {
        if (typeof espacioIdFocus === 'object' && espacioIdFocus !== null && options === undefined) {
            options = espacioIdFocus;
            espacioIdFocus = null;
        }
        options = options || {};
        mapPublicView = !!options.publicView;
        mapClientView = !!options.clientView || mapPublicView;

        const map = document.getElementById('parkingMap');
        if (!map) return;

        map.classList.remove('parking-map--client', 'parking-map--public');
        if (mapPublicView) {
            map.classList.add('parking-map--client', 'parking-map--public');
        } else if (mapClientView) {
            map.classList.add('parking-map--client');
        }

        map.innerHTML = '';
        (elementos || []).forEach(e => {
            const el = renderElemento(e);
            if (!mapClientView && !mapPublicView) wireElemento(map, el);
            map.appendChild(el);
        });
        (espacios || []).forEach(e => appendEspacioToMap(map, e));

        if (mapClientView || mapPublicView) {
            if (typeof window.refreshClientMapLibres === 'function') window.refreshClientMapLibres();
            if (typeof window.refreshPublicCounters === 'function') window.refreshPublicCounters();
            bindClientMapResize();
            requestAnimationFrame(() => {
                fitClientMapViewport();
                requestAnimationFrame(fitClientMapViewport);
            });
            return;
        }

        bindMapMarquee(map);

        document.addEventListener('mousemove', ev => {
            if (marqueeState) {
                const pt = getMapPoint(ev, marqueeState.map);
                marqueeState.currentX = pt.x;
                marqueeState.currentY = pt.y;
                updateMarqueeBox(marqueeState.boxEl, marqueeState);
                return;
            }

            if (groupDragState) {
                const dx = ev.clientX - groupDragState.startX;
                const dy = ev.clientY - groupDragState.startY;
                if (Math.abs(dx) > MARQUEE_MIN || Math.abs(dy) > MARQUEE_MIN) moved = true;
                groupDragState.items.forEach(({ el, left, top }) => {
                    el.style.left = `${Math.max(0, snap(left + dx))}px`;
                    el.style.top = `${Math.max(0, snap(top + dy))}px`;
                });
                return;
            }

            if (rotateState) {
                const { el, cx, cy, startRot, startAngle } = rotateState;
                const currentAngle = Math.atan2(ev.clientY - cy, ev.clientX - cx) * 180 / Math.PI;
                applyEspacioRotacion(el, startRot + (currentAngle - startAngle));
                return;
            }

            if (resizeState) {
                const { el, dir, square, startX, startY, startW, startH } = resizeState;
                const dx = ev.clientX - startX;
                const dy = ev.clientY - startY;
                let w = startW;
                let h = startH;

                if (square || dir === 'se') {
                    const delta = Math.max(dx, dy);
                    const size = snap(Math.max(MIN_ELEM.w, startW + delta));
                    w = size;
                    h = size;
                } else {
                    if (dir === 'e' || dir === 'se') w = snap(Math.max(MIN_ELEM.w, startW + dx));
                    if (dir === 's' || dir === 'se') h = snap(Math.max(MIN_ELEM.h, startH + dy));
                }

                el.style.width = `${w}px`;
                el.style.height = `${h}px`;
                refreshViaOrientation(el);
                return;
            }

            if (!dragState) return;
            const dx = Math.abs(ev.clientX - dragState.startX);
            const dy = Math.abs(ev.clientY - dragState.startY);
            if (dx > 4 || dy > 4) moved = true;
            const rect = map.getBoundingClientRect();
            const x = snap(ev.clientX - rect.left - dragState.offsetX + map.scrollLeft);
            const y = snap(ev.clientY - rect.top - dragState.offsetY + map.scrollTop);
            dragState.el.style.left = `${Math.max(0, x)}px`;
            dragState.el.style.top = `${Math.max(0, y)}px`;
        });

        document.addEventListener('mouseup', async () => {
            if (marqueeState) {
                const { map, boxEl, startX, startY, currentX, currentY } = marqueeState;
                const w = Math.abs(currentX - startX);
                const h = Math.abs(currentY - startY);
                if (w >= MARQUEE_MIN || h >= MARQUEE_MIN) {
                    applyMarqueeSelection(map, marqueeState);
                    moved = true;
                }
                boxEl.remove();
                marqueeState = null;
                return;
            }

            if (groupDragState) {
                const saves = [];
                if (moved) {
                    groupDragState.items.forEach(({ el, kind }) => {
                        if (kind === 'espacio') saves.push(saveEspacioPos(el));
                        else {
                            refreshViaOrientation(el);
                            saves.push(saveElementoPos(el));
                        }
                    });
                    await Promise.all(saves);
                    refreshMapCounters();
                }
                groupDragState.items.forEach(({ el }) => restoreItemZIndex(el));
                groupDragState = null;
                return;
            }

            if (rotateState) {
                const { el } = rotateState;
                el.classList.remove('rotating');
                el.style.zIndex = '5';
                await saveEspacioPos(el);
                rotateState = null;
                return;
            }

            if (resizeState) {
                const { el } = resizeState;
                el.classList.remove('resizing');
                const tipo = parseInt(el.dataset.elementoTipo, 10);
                el.style.zIndex = elementoZIndex(tipo);
                await saveElementoPos(el);
                refreshMapCounters();
                resizeState = null;
                return;
            }

            if (!dragState) return;
            const { el, kind } = dragState;
            const tipo = parseInt(el.dataset.elementoTipo, 10);
            el.style.zIndex = kind === 'espacio' ? '5' : elementoZIndex(tipo);
            if (moved) {
                if (kind === 'espacio') await saveEspacioPos(el);
                else await saveElementoPos(el);
            }
            dragState = null;
        });

        document.getElementById('btnModoEdicion')?.addEventListener('click', () => {
            editMode = !editMode;
            map.classList.toggle('edit-mode', editMode);
            document.getElementById('btnModoEdicion').classList.toggle('active', editMode);
            document.getElementById('mapaToolsZona')?.classList.toggle('d-none', !editMode);
            document.getElementById('modoEdicionLabel').textContent = editMode ? 'Modo diseño ON' : 'Modo diseño OFF';
            if (!editMode) clearMapSelection(map);
        });

        document.getElementById('btnAgregarCupo')?.addEventListener('click', () => addEspacio());

        document.getElementById('btnRenumerarCupos')?.addEventListener('click', async () => {
            if (!confirm('¿Renumerar todos los cupos activos como E01, E02, E03…?')) return;
            const res = await fetch('/api/parking/espacios/renumerar', { method: 'POST', ...fetchOpts });
            if (!res.ok) {
                alert(await readApiError(res, 'No se pudo renumerar.'));
                return;
            }
            syncEspaciosNumeros(await res.json());
            refreshMapCounters();
        });

        document.querySelectorAll('[data-add-zona]').forEach(btn => {
            btn.addEventListener('click', () => {
                const tipo = +btn.dataset.addZona;
                const orient = btn.dataset.viaOrient;
                const extra = orient && VIA_PRESETS[orient] ? { ...VIA_PRESETS[orient] } : {};
                addElemento(tipo, extra);
            });
        });

        const modalRotacion = document.getElementById('modalRotacion');
        modalRotacion?.addEventListener('input', () => {
            const v = normalizeRotacion(parseInt(modalRotacion.value, 10) || 0);
            document.getElementById('modalRotacionVal').textContent = `${v}°`;
            const el = map.querySelector(`.parking-space[data-id="${selectedEspacioId}"]`);
            if (el) applyEspacioRotacion(el, v);
        });

        document.getElementById('btnRotar90')?.addEventListener('click', () => {
            if (!modalRotacion) return;
            const v = normalizeRotacion((parseInt(modalRotacion.value, 10) || 0) + 90);
            modalRotacion.value = v;
            document.getElementById('modalRotacionVal').textContent = `${v}°`;
            const el = map.querySelector(`.parking-space[data-id="${selectedEspacioId}"]`);
            if (el) applyEspacioRotacion(el, v);
        });

        document.getElementById('btnGuardarEstado')?.addEventListener('click', async () => {
            const el = map.querySelector(`.parking-space[data-id="${selectedEspacioId}"]`);
            const res = await fetch('/api/parking/espacios/mapa/guardar', {
                method: 'POST',
                ...fetchOpts,
                body: JSON.stringify({
                    id: selectedEspacioId,
                    numero: document.getElementById('modalNumeroInput').value,
                    estado: parseInt(document.getElementById('modalEstado').value, 10),
                    rotacion: normalizeRotacion(parseInt(document.getElementById('modalRotacion')?.value, 10) || 0)
                })
            });
            if (!res.ok) {
                alert(await readApiError(res, 'No se pudo guardar el cupo.'));
                return;
            }
            const data = await res.json();
            if (el) {
                applyEspacioVisual(el, data);
            }
            const detalle = await loadEspacioDetalle(selectedEspacioId);
            if (detalle) fillModalVehiculo(detalle);
            bootstrap.Modal.getInstance(document.getElementById('espacioModal'))?.hide();
        });

        document.getElementById('modalVMontoBtn')?.addEventListener('click', ev => {
            ev.preventDefault();
            ev.stopPropagation();
            toggleFacturaDesglose();
        });

        document.getElementById('btnCerrarFacturaDesglose')?.addEventListener('click', () => hideFacturaDesglose());

        document.getElementById('btnTrasladarCupo')?.addEventListener('click', async () => {
            const destinoId = parseInt(document.getElementById('modalTrasladoDestino')?.value, 10);
            if (!selectedEspacioId || !destinoId) {
                alert('Seleccione el cupo libre al que desea mover el vehículo.');
                return;
            }
            const origenNum = document.getElementById('modalNumero')?.textContent?.trim() || '';
            const destinoNum = document.getElementById('modalTrasladoDestino')?.selectedOptions[0]?.textContent?.trim() || '';
            if (!confirm(`¿Trasladar el vehículo de ${origenNum} a ${destinoNum}?`)) return;

            const res = await fetch('/api/parking/espacios/trasladar', {
                method: 'POST',
                ...fetchOpts,
                body: JSON.stringify({
                    espacioOrigenId: selectedEspacioId,
                    espacioDestinoId: destinoId
                })
            });
            if (!res.ok) {
                alert(await readApiError(res, 'No se pudo trasladar el vehículo.'));
                return;
            }
            const result = await res.json();
            const origen = result.origen ?? result.Origen;
            const destino = result.destino ?? result.Destino;
            if (origen) updateEspacioDom(origen);
            if (destino) updateEspacioDom(destino);
            refreshMapCounters();
            bootstrap.Modal.getInstance(document.getElementById('espacioModal'))?.hide();
            selectedEspacioId = null;
            if (result.mensaje || result.Mensaje) {
                setTimeout(() => alert(result.mensaje ?? result.Mensaje), 200);
            }
        });

        document.getElementById('btnEliminarCupo')?.addEventListener('click', async () => {
            if (!selectedEspacioId || !confirm('¿Eliminar este cupo? Los demás se renumerarán (E01, E02, …).')) return;
            await deleteEspacio(selectedEspacioId);
            bootstrap.Modal.getInstance(document.getElementById('espacioModal'))?.hide();
            selectedEspacioId = null;
        });

        document.getElementById('btnEliminarElemento')?.addEventListener('click', async () => {
            if (!selectedElementoId || !confirm('¿Eliminar este elemento del mapa?')) return;
            await fetch(`/api/parking/mapa/elementos/${selectedElementoId}`, { method: 'DELETE' });
            map.querySelector(`.map-element[data-id="${selectedElementoId}"]`)?.remove();
            bootstrap.Modal.getInstance(document.getElementById('espacioModal'))?.hide();
            refreshMapCounters();
        });

        map.classList.toggle('edit-mode', editMode);
        document.getElementById('btnModoEdicion')?.classList.toggle('active', editMode);
        document.getElementById('mapaToolsZona')?.classList.toggle('d-none', !editMode);
        document.getElementById('modoEdicionLabel').textContent = editMode ? 'Modo diseño ON' : 'Modo diseño OFF';
        refreshMapCounters();

        const focusId = espacioIdFocus || new URLSearchParams(window.location.search).get('espacioId');
        if (focusId) {
            setTimeout(() => {
                const el = map.querySelector(`.parking-space[data-id="${focusId}"]`);
                if (el) {
                    el.scrollIntoView({ behavior: 'smooth', block: 'center', inline: 'center' });
                    el.click();
                }
            }, 400);
        }
    };

    window.onEspacioActualizado = function (espacio) {
        updateEspacioDom(espacio);
    };
})();
