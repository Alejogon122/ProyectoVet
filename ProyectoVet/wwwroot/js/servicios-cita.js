(() => {
    const service = document.querySelector('[data-service-select]');
    if (!service) return;
    const start = document.getElementById('FechaHoraInicio') || document.getElementById('fechaHoraInicio');
    const end = document.getElementById('FechaHoraFin') || document.getElementById('fechaHoraFin');
    const hint = document.querySelector('[data-service-duration]');
    const update = (recalculate = true) => {
        const minutes = Number(service.selectedOptions[0]?.dataset.duration || 0);
        if (hint) hint.textContent = minutes ? `Duración del servicio: ${minutes} minutos.` : 'Selecciona un servicio para conocer su duración.';
        if (!start || !end) return;
        end.readOnly = minutes > 0 || service.required;
        if (!minutes || !start.value || recalculate === false) return;
        const finish = new Date(start.value);
        if (Number.isNaN(finish.getTime())) return;
        finish.setMinutes(finish.getMinutes() + minutes);
        const pad = value => String(value).padStart(2, '0');
        end.value = `${finish.getFullYear()}-${pad(finish.getMonth() + 1)}-${pad(finish.getDate())}T${pad(finish.getHours())}:${pad(finish.getMinutes())}`;
    };
    service.addEventListener('change', update);
    start?.addEventListener('input', update);
    update(!service.hasAttribute('data-preserve-initial'));
    const search = document.querySelector('[data-availability-search]');
    search?.addEventListener('change', () => {
        const results = document.querySelector('[data-availability-results]');
        const message = document.querySelector('[data-availability-stale]');
        if (results) results.hidden = true;
        if (message) message.hidden = false;
    });
})();
