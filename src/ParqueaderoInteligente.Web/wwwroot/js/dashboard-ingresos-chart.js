(function () {
    'use strict';

    function formatCop(value) {
        return '$' + Number(value || 0).toLocaleString('es-CO', { maximumFractionDigits: 0 });
    }

    function createBarGradient(ctx, chartArea) {
        const g = ctx.createLinearGradient(0, chartArea.bottom, 0, chartArea.top);
        g.addColorStop(0, 'rgba(34, 197, 94, 0.35)');
        g.addColorStop(1, 'rgba(74, 222, 128, 0.95)');
        return g;
    }

    function buildChartOptions() {
        return {
            responsive: true,
            maintainAspectRatio: false,
            interaction: { mode: 'index', intersect: false },
            plugins: {
                legend: { display: false },
                tooltip: {
                    backgroundColor: 'rgba(15, 23, 42, 0.95)',
                    borderColor: 'rgba(34, 197, 94, 0.5)',
                    borderWidth: 1,
                    titleFont: { size: 13 },
                    bodyFont: { size: 12 },
                    callbacks: {
                        label(ctx) {
                            return 'Ingresos: ' + formatCop(ctx.parsed.y);
                        }
                    }
                }
            },
            scales: {
                x: {
                    grid: { color: 'rgba(148, 163, 184, 0.08)' },
                    ticks: {
                        color: '#94a3b8',
                        maxRotation: 45,
                        minRotation: 0,
                        autoSkip: true,
                        maxTicksLimit: 10,
                        font: { size: 10 }
                    }
                },
                y: {
                    beginAtZero: true,
                    grid: { color: 'rgba(148, 163, 184, 0.12)' },
                    ticks: {
                        color: '#94a3b8',
                        callback: (v) => formatCop(v)
                    }
                }
            }
        };
    }

    function applySerie(chart, serie) {
        const puntos = serie.puntos || [];
        const labels = puntos.length ? puntos.map((p) => p.etiqueta) : ['Sin datos'];
        const values = puntos.length ? puntos.map((p) => p.monto) : [0];

        chart.data.labels = labels;
        chart.data.datasets[0].data = values;
        chart.$ingresosPeriodo = serie.periodo;
        chart.data.datasets[0].maxBarThickness = serie.periodo === 'hoy' ? 18 : 42;
        chart.options.scales.x.ticks.maxTicksLimit = serie.periodo === 'hoy' ? 8 : 10;
        chart.update();

        const titulo = document.getElementById('ingresosChartTitulo');
        const subtitulo = document.getElementById('ingresosChartSubtitulo');
        const total = document.getElementById('ingresosChartTotal');
        if (titulo) titulo.textContent = serie.titulo || 'Ingresos';
        if (subtitulo) subtitulo.textContent = serie.subtitulo || '';
        if (total) total.textContent = formatCop(serie.total);
    }

    async function fetchIngresos(periodo) {
        const res = await fetch(`/Admin/Dashboard/Ingresos?periodo=${encodeURIComponent(periodo)}`);
        if (!res.ok) throw new Error('No se pudieron cargar los ingresos');
        return res.json();
    }

    function setActiveToggle(periodo) {
        document.querySelectorAll('.ingresos-periodo-toggle [data-periodo]').forEach((btn) => {
            btn.classList.toggle('active', btn.dataset.periodo === periodo);
        });
    }

    window.initIngresosChart = function (canvas, periodoInicial) {
        if (!canvas || typeof Chart === 'undefined') return null;

        const chart = new Chart(canvas, {
            type: 'bar',
            data: {
                labels: [],
                datasets: [{
                    label: 'Ingresos',
                    data: [],
                    borderRadius: 6,
                    borderSkipped: false,
                    maxBarThickness: 42,
                    backgroundColor: 'rgba(34, 197, 94, 0.55)',
                    borderColor: '#4ade80',
                    borderWidth: 1
                }]
            },
            options: buildChartOptions(),
            plugins: [{
                id: 'ingresosBarGradient',
                beforeDatasetDraw(ch, args) {
                    if (args.index !== 0) return;
                    const { ctx, chartArea } = ch;
                    if (!chartArea) return;
                    ch.data.datasets[0].backgroundColor = createBarGradient(ctx, chartArea);
                }
            }]
        });

        chart.$ingresosPeriodo = periodoInicial || 'hoy';

        document.querySelectorAll('.ingresos-periodo-toggle [data-periodo]').forEach((btn) => {
            btn.addEventListener('click', async () => {
                const periodo = btn.dataset.periodo;
                if (!periodo || periodo === chart.$ingresosPeriodo) return;
                setActiveToggle(periodo);
                try {
                    const serie = await fetchIngresos(periodo);
                    applySerie(chart, serie);
                } catch (e) {
                    console.error(e);
                }
            });
        });

        (async () => {
            try {
                const serie = await fetchIngresos(chart.$ingresosPeriodo);
                applySerie(chart, serie);
                setActiveToggle(chart.$ingresosPeriodo);
            } catch (e) {
                console.error(e);
            }
        })();

        window.refreshIngresosChart = async function () {
            try {
                const serie = await fetchIngresos(chart.$ingresosPeriodo || 'hoy');
                applySerie(chart, serie);
            } catch (e) {
                console.error(e);
            }
        };

        window.ingresosChart = chart;
        return chart;
    };
})();
