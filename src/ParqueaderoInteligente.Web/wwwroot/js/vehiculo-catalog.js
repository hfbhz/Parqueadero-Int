(function (global) {
    const MODELO_OTRO_DEFAULT = 'Otro';
    const MARCA_OTRA_DEFAULT = 'Otra marca';
    const COLOR_OTRO_DEFAULT = 'Otro';

    function getCatalogo(modelosPorMarca) {
        if (modelosPorMarca && typeof modelosPorMarca === 'object') return modelosPorMarca;
        return global.VEHICULO_CATALOGO_MODELOS || {};
    }

    function modelosDeMarca(catalogo, marca) {
        if (!marca) return [];
        if (catalogo[marca]) return catalogo[marca];
        const key = Object.keys(catalogo).find((k) => k.toLowerCase() === marca.toLowerCase());
        return key ? catalogo[key] : [];
    }

    function fillModelos(marcaSelect, modeloSelect, modelosPorMarca, selectedModelo) {
        const marca = (marcaSelect?.value || '').trim();
        const catalogo = getCatalogo(modelosPorMarca);
        const modelos = modelosDeMarca(catalogo, marca);
        const modeloOtro = modeloSelect?.dataset.modeloOtro || MODELO_OTRO_DEFAULT;

        modeloSelect.innerHTML = '';
        const empty = document.createElement('option');
        empty.value = '';
        empty.textContent = 'Sin especificar (opcional)';
        modeloSelect.appendChild(empty);

        modelos.forEach((m) => {
            const opt = document.createElement('option');
            opt.value = m;
            opt.textContent = m;
            modeloSelect.appendChild(opt);
        });

        if (selectedModelo) {
            const match = [...modeloSelect.options].find((o) => o.value === selectedModelo);
            if (match) {
                match.selected = true;
            } else if (selectedModelo !== modeloOtro) {
                const otroOpt = [...modeloSelect.options].find((o) => o.value === modeloOtro);
                if (otroOpt) otroOpt.selected = true;
            } else {
                const otroOpt = [...modeloSelect.options].find((o) => o.value === modeloOtro);
                if (otroOpt) otroOpt.selected = true;
            }
        }

        const tieneMarcaCatalogo = marca && marca !== (marcaSelect?.dataset.marcaOtra || MARCA_OTRA_DEFAULT);
        modeloSelect.disabled = !tieneMarcaCatalogo;
    }

    function setFieldEnabled(input, enabled, required) {
        if (!input) return;
        if (enabled) {
            input.disabled = false;
            input.removeAttribute('disabled');
            if (required) input.setAttribute('required', 'required');
            else input.removeAttribute('required');
        } else {
            input.disabled = true;
            input.removeAttribute('required');
        }
    }

    function updateModeloUi(form) {
        const marcaSelect = form.querySelector('[data-vehiculo-marca]');
        const marcaOtra = marcaSelect?.dataset.marcaOtra || MARCA_OTRA_DEFAULT;
        const esOtraMarca = marcaSelect?.value === marcaOtra;

        const modeloSelect = form.querySelector('[data-vehiculo-modelo]');
        const modeloOtro = modeloSelect?.dataset.modeloOtro || MODELO_OTRO_DEFAULT;
        const esModeloOtro = !esOtraMarca && modeloSelect?.value === modeloOtro;

        const selectWrap = form.querySelector('[data-vehiculo-modelo-select-wrap]');
        const personalizadoWrap = form.querySelector('[data-vehiculo-modelo-personalizado-wrap]');
        const personalizadoInput = form.querySelector('[data-vehiculo-modelo-personalizado-input]');
        const personalizadoLabel = form.querySelector('[data-vehiculo-modelo-personalizado-label]');

        const mostrarPersonalizado = esOtraMarca || esModeloOtro;

        if (selectWrap) selectWrap.classList.toggle('d-none', esOtraMarca);
        if (personalizadoWrap) personalizadoWrap.classList.toggle('d-none', !mostrarPersonalizado);

        if (modeloSelect) {
            if (esOtraMarca) {
                modeloSelect.disabled = true;
            } else {
                modeloSelect.disabled = !marcaSelect?.value;
            }
        }

        if (personalizadoLabel) {
            personalizadoLabel.textContent = esOtraMarca ? 'Modelo (opcional)' : 'Nombre del modelo';
        }
        if (personalizadoInput) {
            personalizadoInput.placeholder = esOtraMarca ? 'Ej. 208' : 'Ej. Custom / Limited';
        }

        setFieldEnabled(personalizadoInput, mostrarPersonalizado, esModeloOtro);
    }

    function updateColorOtro(form) {
        const colorSelect = form.querySelector('[data-vehiculo-color]');
        const colorOtro = colorSelect?.dataset.colorOtro || COLOR_OTRO_DEFAULT;
        const esColorOtro = colorSelect?.value === colorOtro;
        const otroWrap = form.querySelector('[data-vehiculo-color-otro-wrap]');
        const personalizadoInput = form.querySelector('[data-vehiculo-color-personalizado-input]');

        if (otroWrap) otroWrap.classList.toggle('d-none', !esColorOtro);
        setFieldEnabled(personalizadoInput, esColorOtro, esColorOtro);
    }

    function updateMarcaOtra(form, modelosPorMarca) {
        const marcaSelect = form.querySelector('[data-vehiculo-marca]');
        const marcaOtraWrap = form.querySelector('[data-vehiculo-marca-otra-wrap]');
        const marcaOtraInput = form.querySelector('[data-vehiculo-marca-otra-input]')
            || marcaOtraWrap?.querySelector('input');
        const modeloSelect = form.querySelector('[data-vehiculo-modelo]');
        const marcaOtra = marcaSelect?.dataset.marcaOtra || MARCA_OTRA_DEFAULT;
        const esOtra = marcaSelect?.value === marcaOtra;

        if (marcaOtraWrap) marcaOtraWrap.classList.toggle('d-none', !esOtra);
        setFieldEnabled(marcaOtraInput, esOtra, esOtra);

        if (modeloSelect && marcaSelect) {
            if (esOtra) {
                fillModelos(marcaSelect, modeloSelect, modelosPorMarca, '');
            } else {
                const selected = modeloSelect.dataset.selectedModelo || modeloSelect.value || '';
                fillModelos(marcaSelect, modeloSelect, modelosPorMarca, selected);
            }
        }

        updateModeloUi(form);
    }

    function syncOtrosFromServer(form, catalogo) {
        const marcaSelect = form.querySelector('[data-vehiculo-marca]');
        const marcaOtra = marcaSelect?.dataset.marcaOtra || MARCA_OTRA_DEFAULT;
        if (marcaSelect?.value && marcaSelect.value !== marcaOtra) {
            const enCatalogo = modelosDeMarca(getCatalogo(catalogo), marcaSelect.value);
            if (!enCatalogo.length) {
                marcaSelect.value = marcaOtra;
                const marcaInput = form.querySelector('[data-vehiculo-marca-otra-input]') || form.querySelector('[name$="MarcaPersonalizada"]');
                if (marcaInput && marcaInput.value) { /* ya viene del servidor */ }
            }
        }

        const modeloSelect = form.querySelector('[data-vehiculo-modelo]');
        const modeloOtro = modeloSelect?.dataset.modeloOtro || MODELO_OTRO_DEFAULT;
        const modeloInput = form.querySelector('[data-vehiculo-modelo-personalizado-input]');
        if (modeloInput?.value?.trim() && modeloSelect?.value !== modeloOtro) {
            modeloSelect.value = modeloOtro;
        }

        const colorSelect = form.querySelector('[data-vehiculo-color]');
        const colorOtro = colorSelect?.dataset.colorOtro || COLOR_OTRO_DEFAULT;
        const colorInput = form.querySelector('[data-vehiculo-color-personalizado-input]');
        if (colorInput?.value?.trim() && colorSelect?.value !== colorOtro) {
            colorSelect.value = colorOtro;
        }
    }

    function initVehiculoCatalog(root, modelosPorMarca) {
        const catalogo = getCatalogo(modelosPorMarca);
        const scope = root?.querySelectorAll ? root : document;
        const forms = root?.matches?.('[data-vehiculo-catalog]')
            ? [root]
            : [...scope.querySelectorAll('form[data-vehiculo-catalog]')];

        forms.forEach((form) => {
            if (form.dataset.vehiculoCatalogInit === '1') return;
            form.dataset.vehiculoCatalogInit = '1';

            const marcaSelect = form.querySelector('[data-vehiculo-marca]');
            const modeloSelect = form.querySelector('[data-vehiculo-modelo]');
            const colorSelect = form.querySelector('[data-vehiculo-color]');
            if (!marcaSelect || !modeloSelect) return;

            const modeloOtro = modeloSelect.dataset.modeloOtro || MODELO_OTRO_DEFAULT;
            const colorOtro = colorSelect?.dataset.colorOtro || COLOR_OTRO_DEFAULT;

            syncOtrosFromServer(form, catalogo);

            let selected = modeloSelect.dataset.selectedModelo || '';
            const modeloInput = form.querySelector('[data-vehiculo-modelo-personalizado-input]');
            if (modeloInput?.value?.trim()) {
                selected = modeloOtro;
            }

            fillModelos(marcaSelect, modeloSelect, catalogo, selected);
            updateMarcaOtra(form, catalogo);
            updateColorOtro(form);

            marcaSelect.addEventListener('change', () => {
                modeloSelect.dataset.selectedModelo = '';
                if (modeloInput) modeloInput.value = '';
                fillModelos(marcaSelect, modeloSelect, catalogo, '');
                updateMarcaOtra(form, catalogo);
            });

            modeloSelect.addEventListener('change', () => {
                if (modeloSelect.value !== modeloOtro && modeloInput) {
                    modeloInput.value = '';
                }
                updateModeloUi(form);
            });

            colorSelect?.addEventListener('change', () => {
                const colorInput = form.querySelector('[data-vehiculo-color-personalizado-input]');
                if (colorSelect.value !== colorOtro && colorInput) {
                    colorInput.value = '';
                }
                updateColorOtro(form);
            });
        });
    }

    global.initVehiculoCatalog = initVehiculoCatalog;
})(window);
