/**
 * Formato placa carro Colombia: 3 letras + 3 números (ABC123).
 */
(function (global) {
    function formatPlaca(value) {
        const raw = String(value ?? '').toUpperCase().replace(/[^A-Z0-9]/g, '');
        const letters = (raw.match(/^[A-Z]*/) || [''])[0].slice(0, 3);
        const digits = raw.slice(letters.length).replace(/\D/g, '').slice(0, 3);
        return letters + digits;
    }

    function bindPlacaInput(input) {
        if (!input || input.dataset.placaBound === '1') return;
        input.dataset.placaBound = '1';
        input.setAttribute('maxlength', '6');
        input.setAttribute('autocomplete', 'off');
        input.setAttribute('spellcheck', 'false');

        const applyFormat = () => {
            const formatted = formatPlaca(input.value);
            if (input.value !== formatted) input.value = formatted;
        };

        input.addEventListener('keydown', (e) => {
            if (e.ctrlKey || e.metaKey || e.altKey) return;

            const controlKeys = ['Backspace', 'Delete', 'Tab', 'Enter', 'Escape', 'ArrowLeft', 'ArrowRight', 'ArrowUp', 'ArrowDown', 'Home', 'End'];
            if (controlKeys.includes(e.key)) return;
            if (e.key.length !== 1) return;

            const start = input.selectionStart ?? input.value.length;
            const end = input.selectionEnd ?? start;
            const candidate = input.value.slice(0, start) + e.key + input.value.slice(end);
            const prev = formatPlaca(input.value);
            const next = formatPlaca(candidate);

            if (next === prev) {
                e.preventDefault();
            }
        });

        input.addEventListener('input', applyFormat);
        input.addEventListener('paste', (e) => {
            e.preventDefault();
            const text = (e.clipboardData || global.clipboardData)?.getData('text') || '';
            const start = input.selectionStart ?? input.value.length;
            const end = input.selectionEnd ?? start;
            input.value = input.value.slice(0, start) + text + input.value.slice(end);
            applyFormat();
        });

        input.addEventListener('blur', applyFormat);
        applyFormat();
    }

    function initPlacaInputs(root) {
        const scope = root || document;
        scope.querySelectorAll('.input-placa-carro').forEach(bindPlacaInput);
    }

    global.initPlacaInputs = initPlacaInputs;

    if (document.readyState === 'loading') {
        document.addEventListener('DOMContentLoaded', () => initPlacaInputs());
    } else {
        initPlacaInputs();
    }
})(window);
