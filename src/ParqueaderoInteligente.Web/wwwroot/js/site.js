(function () {
    const themeKey = 'pi-theme';
    const html = document.documentElement;
    const saved = localStorage.getItem(themeKey);
    if (saved) html.setAttribute('data-bs-theme', saved);

    document.getElementById('themeToggle')?.addEventListener('click', () => {
        const next = html.getAttribute('data-bs-theme') === 'dark' ? 'light' : 'dark';
        html.setAttribute('data-bs-theme', next);
        localStorage.setItem(themeKey, next);
    });

    const sidebarKey = 'pi-sidebar-collapsed';
    const sidebar = document.getElementById('sidebar');
    const sidebarToggle = document.getElementById('sidebarToggle');
    if (sidebar && localStorage.getItem(sidebarKey) === '1') {
        sidebar.classList.add('collapsed');
    }
    sidebarToggle?.addEventListener('click', () => {
        if (!sidebar) return;
        sidebar.classList.toggle('collapsed');
        localStorage.setItem(sidebarKey, sidebar.classList.contains('collapsed') ? '1' : '0');
    });

    document.querySelectorAll('.input-solo-numeros').forEach((input) => {
        input.addEventListener('input', () => {
            input.value = input.value.replace(/\D/g, '');
        });
    });

})();
