(function () {
    'use strict';

    const INTERVALO_MS = 30000;

    function formatCop(value) {
        return '$' + Number(value || 0).toLocaleString('es-CO', { maximumFractionDigits: 0 });
    }

    function formatTiempo(minutos) {
        if (minutos < 60) return minutos + ' min';
        const h = Math.floor(minutos / 60);
        const m = minutos % 60;
        return m > 0 ? h + ' h ' + m + ' min' : h + ' h';
    }

    function idsActivosVisibles() {
        return Array.from(document.querySelectorAll('[data-valor-activo="1"]'))
            .map((el) => Number(el.dataset.parqueoId))
            .filter((id) => id > 0);
    }

    function aplicarValores(items) {
        if (!items || !items.length) return;
        const porId = Object.fromEntries(items.map((x) => [x.id, x]));
        document.querySelectorAll('[data-valor-activo="1"]').forEach((cell) => {
            const id = Number(cell.dataset.parqueoId);
            const item = porId[id];
            if (!item) return;
            const montoEl = cell.querySelector('[data-valor-monto]');
            const detalleEl = cell.querySelector('[data-valor-detalle]');
            if (montoEl) montoEl.textContent = formatCop(item.valor);
            if (detalleEl) {
                detalleEl.textContent = item.sinCargo
                    ? formatTiempo(item.minutosEstadia) + ' · sin cargo'
                    : formatTiempo(item.minutosEstadia) + ' · est.';
            }
        });
    }

    async function refrescarValoresActivos() {
        const ids = idsActivosVisibles();
        if (!ids.length) return;
        try {
            const qs = ids.map((id) => 'ids=' + id).join('&');
            const res = await fetch('/Admin/Parqueos/ValoresActivos?' + qs);
            if (!res.ok) return;
            const data = await res.json();
            aplicarValores(data);
        } catch (e) {
            console.warn('Valores activos:', e);
        }
    }

    window.refrescarParqueosValorVivo = refrescarValoresActivos;

    function enlazarSignalR() {
        const hub = window.parkingHub;
        if (!hub || hub._parqueosValorVivoHook) return;
        hub._parqueosValorVivoHook = true;
        hub.on('DashboardActualizado', () => refrescarValoresActivos());
        hub.on('ParqueoRegistrado', () => refrescarValoresActivos());
    }

    document.addEventListener('DOMContentLoaded', () => {
        if (!document.querySelector('[data-valor-activo="1"]')) return;
        refrescarValoresActivos();
        setInterval(refrescarValoresActivos, INTERVALO_MS);
        enlazarSignalR();
        setTimeout(enlazarSignalR, 1500);
    });
})();
