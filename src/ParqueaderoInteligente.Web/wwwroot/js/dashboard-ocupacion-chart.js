(() => {
    const HOUR_WIDTH = 56;
    const VISIBLE_HOURS = 8;
    const TZ = 'America/Bogota';

    function formatHourLabel(h) {
        return `${String(h).padStart(2, '0')}:00`;
    }

    function formatHourRange(h) {
        const next = (h + 1) % 24;
        return `${formatHourLabel(h)} – ${formatHourLabel(next)}`;
    }

    function normalizeRows(rows) {
        const byHour = new Map((rows || []).map(r => [r.hora ?? r.Hora, r]));
        return Array.from({ length: 24 }, (_, h) => {
            const r = byHour.get(h) || {};
            return {
                hora: h,
                entradas: r.entradas ?? r.Entradas ?? 0,
                salidas: r.salidas ?? r.Salidas ?? 0,
                vehiculosEnParqueo: r.vehiculosEnParqueo ?? r.VehiculosEnParqueo ?? 0,
                capacidad: r.capacidad ?? r.Capacidad ?? 0
            };
        });
    }

    function peakHour(rows) {
        let best = rows[0];
        for (const r of rows) {
            if (r.vehiculosEnParqueo > best.vehiculosEnParqueo) best = r;
        }
        return best;
    }

    function getNowHourLocal() {
        const parts = new Intl.DateTimeFormat('en-GB', {
            timeZone: TZ,
            hour: 'numeric',
            hour12: false
        }).formatToParts(new Date());
        return parseInt(parts.find(p => p.type === 'hour')?.value ?? '0', 10);
    }

    function scrollToHour(scrollEl, hour, smooth = true) {
        if (!scrollEl) return;
        const inner = scrollEl.querySelector('.ocupacion-chart-inner');
        const hourW = inner ? inner.offsetWidth / 24 : HOUR_WIDTH;
        const target = Math.max(0, hour * hourW - scrollEl.clientWidth / 2 + hourW / 2);
        scrollEl.scrollTo({ left: target, behavior: smooth ? 'smooth' : 'auto' });
    }

    function bindScrollHint(scrollEl) {
        if (!scrollEl || scrollEl.dataset.bound) return;
        scrollEl.dataset.bound = '1';
        let drag = false;
        let startX = 0;
        let startLeft = 0;

        scrollEl.addEventListener('mousedown', e => {
            if (e.button !== 0) return;
            drag = true;
            startX = e.pageX;
            startLeft = scrollEl.scrollLeft;
            scrollEl.classList.add('is-dragging');
        });
        window.addEventListener('mouseup', () => {
            drag = false;
            scrollEl.classList.remove('is-dragging');
        });
        scrollEl.addEventListener('mousemove', e => {
            if (!drag) return;
            e.preventDefault();
            scrollEl.scrollLeft = startLeft - (e.pageX - startX);
        });
        scrollEl.addEventListener('wheel', e => {
            if (Math.abs(e.deltaY) > Math.abs(e.deltaX)) {
                scrollEl.scrollLeft += e.deltaY;
                e.preventDefault();
            }
        }, { passive: false });
    }

    function buildOptions(capacidad, highlightHour, esHoy) {
        const pctCap = v => (capacidad > 0 ? Math.round((v / capacidad) * 100) : 0);
        const hl = esHoy ? highlightHour : -1;
        return {
            responsive: true,
            maintainAspectRatio: false,
            interaction: { mode: 'index', intersect: false },
            plugins: {
                legend: {
                    position: 'top',
                    align: 'end',
                    labels: { color: '#94a3b8', boxWidth: 12, padding: 16, font: { size: 11 } }
                },
                tooltip: {
                    backgroundColor: '#1e293b',
                    borderColor: 'rgba(255,255,255,.1)',
                    borderWidth: 1,
                    titleColor: '#f1f5f9',
                    bodyColor: '#cbd5e1',
                    padding: 12,
                    callbacks: {
                        title: items => {
                            const h = items[0].dataIndex;
                            return formatHourRange(h);
                        },
                        afterBody(items) {
                            const en = items.find(x => x.datasetIndex === 0)?.raw ?? 0;
                            return capacidad > 0 ? `Capacidad: ${pctCap(en)}% (${en}/${capacidad})` : '';
                        },
                        label(ctx) {
                            return `${ctx.dataset.label}: ${ctx.parsed.y ?? ctx.parsed.y1 ?? 0}`;
                        }
                    }
                }
            },
            scales: {
                x: {
                    grid: { color: 'rgba(255,255,255,.04)' },
                    ticks: {
                        color: ctx => (ctx.index === hl ? '#a5b4fc' : '#64748b'),
                        font: ctx => ({ weight: ctx.index === hl ? '600' : '400', size: 10 }),
                        maxRotation: 0,
                        autoSkip: false,
                        callback: (_, i) => formatHourLabel(i)
                    }
                },
                y: {
                    position: 'left',
                    beginAtZero: true,
                    suggestedMax: capacidad > 0 ? capacidad : undefined,
                    title: { display: true, text: 'Vehículos dentro', color: '#64748b', font: { size: 10 } },
                    grid: { color: 'rgba(255,255,255,.06)' },
                    ticks: { color: '#64748b', stepSize: 1, precision: 0 }
                },
                y1: {
                    position: 'right',
                    beginAtZero: true,
                    title: { display: true, text: 'Movimientos', color: '#64748b', font: { size: 10 } },
                    grid: { drawOnChartArea: false },
                    ticks: { color: '#64748b', stepSize: 1, precision: 0 }
                }
            }
        };
    }

    function createGradient(ctx, chartArea) {
        const g = ctx.createLinearGradient(0, chartArea.top, 0, chartArea.bottom);
        g.addColorStop(0, 'rgba(129, 140, 248, 0.5)');
        g.addColorStop(1, 'rgba(99, 102, 241, 0.03)');
        return g;
    }

    function applyChartData(chart, data, capacidad, meta = {}) {
        const esHoy = meta.esHoy !== false;
        const highlightHour = esHoy ? getNowHourLocal() : -1;
        chart.data.labels = data.map(r => formatHourLabel(r.hora));
        chart.data.datasets[0].data = data.map(r => r.vehiculosEnParqueo);
        chart.data.datasets[0].pointRadius = data.map(r => (esHoy && r.hora === highlightHour ? 6 : 0));
        chart.data.datasets[1].data = data.map(r => r.entradas);
        chart.data.datasets[2].data = data.map(r => r.salidas);
        chart.options = buildOptions(capacidad, highlightHour, esHoy);
        chart.$ocupacionMeta = {
            peak: peakHour(data),
            capacidad,
            nowHour: highlightHour,
            rows: data,
            esHoy,
            fecha: meta.fecha || getTodayIsoLocal()
        };
        chart.update();
        updateSummary(data, capacidad, chart.$ocupacionMeta);

        const scrollEl = document.getElementById('ocupacionChartScroll');
        const scrollTo = esHoy ? highlightHour : (peakHour(data).vehiculosEnParqueo > 0 ? peakHour(data).hora : 0);
        requestAnimationFrame(() => scrollToHour(scrollEl, scrollTo, !esHoy));
    }

    function formatFechaLarga(isoDate) {
        const [y, m, d] = isoDate.split('-').map(Number);
        const dt = new Date(y, m - 1, d, 12, 0, 0);
        return dt.toLocaleDateString('es-CO', { weekday: 'long', day: 'numeric', month: 'long', year: 'numeric' });
    }

    function updateSummary(data, capacidad, meta) {
        const peakEl = document.getElementById('ocupacionPeakText');
        const nowEl = document.getElementById('ocupacionNowText');
        const titleEl = document.getElementById('ocupacionChartTitle');
        const consultaEl = document.getElementById('ocupacionConsultaText');
        const p = peakHour(data);
        const pct = v => (capacidad > 0 ? Math.round((v / capacidad) * 100) : 0);
        const esHoy = meta.esHoy !== false;
        const fecha = meta.fecha || getTodayIsoLocal();

        if (titleEl) {
            titleEl.textContent = esHoy ? 'Ocupación hoy' : `Ocupación — ${fecha.split('-').reverse().join('/')}`;
        }
        if (consultaEl) {
            consultaEl.textContent = esHoy ? 'Gráfica del día actual' : `Gráfica: ${formatFechaLarga(fecha)}`;
        }
        if (peakEl) {
            peakEl.textContent = p.vehiculosEnParqueo > 0
                ? `Pico: ${formatHourLabel(p.hora)} · ${p.vehiculosEnParqueo} veh. (${pct(p.vehiculosEnParqueo)}%)`
                : (esHoy ? 'Sin movimiento hoy' : 'Sin movimiento este día');
        }
        if (nowEl) {
            if (esHoy) {
                const cur = data[getNowHourLocal()];
                nowEl.textContent = `Ahora: ${cur.vehiculosEnParqueo} dentro (${pct(cur.vehiculosEnParqueo)}% capacidad)`;
                nowEl.classList.remove('text-muted');
                nowEl.classList.add('text-primary', 'fw-semibold');
            } else {
                const totalEntradas = data.reduce((s, r) => s + r.entradas, 0);
                nowEl.textContent = `Día histórico · ${totalEntradas} entrada(s)`;
                nowEl.classList.remove('text-primary', 'fw-semibold');
                nowEl.classList.add('text-muted');
            }
        }
    }

    window.getTodayIsoLocal = function () {
        const p = new Intl.DateTimeFormat('en-CA', { timeZone: TZ, year: 'numeric', month: '2-digit', day: '2-digit' }).formatToParts(new Date());
        const y = p.find(x => x.type === 'year').value;
        const m = p.find(x => x.type === 'month').value;
        const d = p.find(x => x.type === 'day').value;
        return `${y}-${m}-${d}`;
    };

    function updateLiveClock() {
        const now = new Date();
        const mesEl = document.getElementById('ocupacionMesText');
        const diaEl = document.getElementById('ocupacionDiaText');
        const relojEl = document.getElementById('ocupacionRelojText');
        if (mesEl) {
            mesEl.textContent = now.toLocaleDateString('es-CO', { timeZone: TZ, month: 'long', year: 'numeric' });
        }
        if (diaEl) {
            diaEl.textContent = now.toLocaleDateString('es-CO', { timeZone: TZ, weekday: 'long', day: 'numeric' });
        }
        if (relojEl) {
            relojEl.textContent = now.toLocaleTimeString('es-CO', { timeZone: TZ, hour: '2-digit', minute: '2-digit', second: '2-digit', hour12: false });
        }
        const input = document.getElementById('ocupacionFecha');
        if (input) input.max = getTodayIsoLocal();
    }

    async function loadOcupacionForDate(chart, fecha) {
        const res = await fetch(`/Admin/Dashboard/Ocupacion?fecha=${encodeURIComponent(fecha)}`);
        if (!res.ok) return;
        const data = await res.json();
        updateOcupacionChart(chart, data.ocupacionPorHora, { esHoy: data.esHoy, fecha: data.fecha });
    }

    window.initOcupacionDatePicker = function (chart) {
        const input = document.getElementById('ocupacionFecha');
        const btnHoy = document.getElementById('ocupacionBtnHoy');
        if (!input || !chart) return;

        input.max = getTodayIsoLocal();
        updateLiveClock();
        setInterval(updateLiveClock, 1000);

        input.addEventListener('change', () => {
            if (!input.value) return;
            loadOcupacionForDate(chart, input.value);
        });
        btnHoy?.addEventListener('click', () => {
            input.value = getTodayIsoLocal();
            loadOcupacionForDate(chart, input.value);
        });
    };

    window.initOcupacionChart = function (canvas, rows) {
        if (!canvas || typeof Chart === 'undefined') return null;

        const scrollEl = document.getElementById('ocupacionChartScroll');
        const innerEl = scrollEl?.querySelector('.ocupacion-chart-inner');
        if (innerEl) innerEl.style.minWidth = `${24 * HOUR_WIDTH}px`;

        const data = normalizeRows(rows);
        const capacidad = data[0]?.capacidad ?? 0;
        const nowHour = getNowHourLocal();

        bindScrollHint(scrollEl);

        const chart = new Chart(canvas, {
            type: 'line',
            data: {
                labels: data.map(r => formatHourLabel(r.hora)),
                datasets: [
                    {
                        label: 'Vehículos dentro',
                        data: data.map(r => r.vehiculosEnParqueo),
                        yAxisID: 'y',
                        tension: 0.35,
                        fill: true,
                        borderWidth: 2.5,
                        borderColor: '#818cf8',
                        backgroundColor: 'rgba(99, 102, 241, 0.15)',
                        pointRadius: data.map(r => (r.hora === nowHour ? 6 : 0)),
                        pointHoverRadius: 7,
                        pointBackgroundColor: '#c7d2fe',
                        order: 1
                    },
                    {
                        type: 'bar',
                        label: 'Entradas',
                        data: data.map(r => r.entradas),
                        yAxisID: 'y1',
                        backgroundColor: 'rgba(34, 197, 94, 0.65)',
                        borderRadius: 4,
                        barPercentage: 0.55,
                        categoryPercentage: 0.85,
                        order: 2
                    },
                    {
                        type: 'bar',
                        label: 'Salidas',
                        data: data.map(r => r.salidas),
                        yAxisID: 'y1',
                        backgroundColor: 'rgba(248, 113, 113, 0.65)',
                        borderRadius: 4,
                        barPercentage: 0.55,
                        categoryPercentage: 0.85,
                        order: 3
                    }
                ]
            },
            options: buildOptions(capacidad, nowHour),
            plugins: [{
                id: 'ocupacionGradient',
                beforeDatasetDraw(chart, args) {
                    if (args.index !== 0) return;
                    const { ctx, chartArea } = chart;
                    if (!chartArea) return;
                    chart.data.datasets[0].backgroundColor = createGradient(ctx, chartArea);
                }
            }]
        });

        chart.$ocupacionMeta = { peak: peakHour(data), capacidad, nowHour, rows: data, esHoy: true, fecha: getTodayIsoLocal() };
        updateSummary(data, capacidad, chart.$ocupacionMeta);

        requestAnimationFrame(() => scrollToHour(scrollEl, nowHour, false));

        const btnPrev = document.getElementById('ocupacionScrollPrev');
        const btnNext = document.getElementById('ocupacionScrollNext');
        btnPrev?.addEventListener('click', () => {
            const h = Math.max(0, (scrollEl?.dataset.viewHour ? +scrollEl.dataset.viewHour : nowHour) - VISIBLE_HOURS);
            scrollEl.dataset.viewHour = h;
            scrollToHour(scrollEl, h);
        });
        btnNext?.addEventListener('click', () => {
            const h = Math.min(23, (scrollEl?.dataset.viewHour ? +scrollEl.dataset.viewHour : nowHour) + VISIBLE_HOURS);
            scrollEl.dataset.viewHour = h;
            scrollToHour(scrollEl, h);
        });

        return chart;
    };

    window.updateOcupacionChart = function (chart, rows, meta = {}) {
        if (!chart) return;
        const data = normalizeRows(rows);
        const capacidad = data[0]?.capacidad ?? chart.$ocupacionMeta?.capacidad ?? 0;
        const esHoy = meta.esHoy ?? (meta.fecha ? meta.fecha === getTodayIsoLocal() : true);
        applyChartData(chart, data, capacidad, { ...meta, esHoy, fecha: meta.fecha || getTodayIsoLocal() });
    };

    window.formatParqueoDateTime = function (iso) {
        if (!iso) return '—';
        return new Date(iso).toLocaleString('es-CO', {
            timeZone: TZ,
            day: '2-digit',
            month: '2-digit',
            year: 'numeric',
            hour: '2-digit',
            minute: '2-digit',
            hour12: false
        });
    };

    window.renderHistorialRows = function (items) {
        const tbody = document.getElementById('historialBody');
        if (!tbody) return;
        if (!items?.length) {
            tbody.innerHTML = '<tr><td colspan="6" class="text-muted text-center py-4">Sin parqueos registrados. Los movimientos reales aparecerán aquí.</td></tr>';
            return;
        }
        tbody.innerHTML = items.map(p => {
            const placa = p.placa ?? p.Placa ?? '';
            const espacio = p.espacio ?? p.Espacio ?? '';
            const entrada = formatParqueoDateTime(p.entrada ?? p.Entrada);
            const salidaRaw = p.salida ?? p.Salida;
            const salida = salidaRaw ? formatParqueoDateTime(salidaRaw) : '—';
            const valor = Number(p.valor ?? p.Valor ?? 0).toLocaleString('es-CO');
            const activo = p.activo ?? p.Activo ?? false;
            const espacioId = p.espacioId ?? p.EspacioId ?? 0;
            const mapaLink = activo
                ? `<a href="/Admin/Mapa${espacioId > 0 ? `?espacioId=${espacioId}` : ''}" class="parqueo-accion-link">Ver mapa</a>`
                : '';
            return `<tr><td>${placa}</td><td>${espacio}</td><td>${entrada}</td><td>${salida}</td><td>$${valor}</td><td class="small">${mapaLink}</td></tr>`;
        }).join('');
    };
})();
