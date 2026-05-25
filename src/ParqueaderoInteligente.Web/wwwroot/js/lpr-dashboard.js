(() => {
    if (typeof signalR === 'undefined') return;
    const hub = new signalR.HubConnectionBuilder().withUrl('/hubs/lpr').withAutomaticReconnect().build();
    hub.on('DashboardUpdated', () => location.reload());
    hub.on('PlateDetected', () => location.reload());
    hub.start().catch(() => {});
})();
