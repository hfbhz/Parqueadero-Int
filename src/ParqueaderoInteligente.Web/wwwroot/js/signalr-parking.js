(function () {
    if (typeof signalR === 'undefined') return;

    const connection = new signalR.HubConnectionBuilder()
        .withUrl('/hubs/parking')
        .withAutomaticReconnect()
        .build();

    connection.on('DashboardActualizado', () => {
        if (typeof window.refreshDashboard === 'function') window.refreshDashboard();
        if (typeof window.refreshPublicDisplay === 'function') window.refreshPublicDisplay();
    });

    connection.on('EspacioActualizado', (espacio) => {
        if (typeof window.onEspacioActualizado === 'function') window.onEspacioActualizado(espacio);
    });

    connection.on('ParqueoRegistrado', (parqueo) => {
        if (typeof window.onParqueoRegistrado === 'function') window.onParqueoRegistrado(parqueo);
    });

    connection.start().catch(err => console.warn('SignalR:', err));

    window.parkingHub = connection;
})();
