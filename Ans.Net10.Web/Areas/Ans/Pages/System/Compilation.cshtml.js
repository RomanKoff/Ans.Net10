// rev 2026-12-29

(() => {
    const root = document.getElementById('ansCompileRoot');
    const resetBtn = document.getElementById('ansCompileResetBtn');
    const batchBox = document.getElementById('ansCompileBatchBox');
    if (!root || !resetBtn || !batchBox)
        return;

    const i18n = JSON.parse(root.dataset.i18n || '{}');
    const xsrfToken = root.dataset.xsrf || '';
    const rawBase = (root.dataset.apiBase || '/api/ans/compile').replace(/\/+$/, '');
    const apiBase = rawBase.startsWith('/') || rawBase.startsWith('http')
        ? rawBase
        : `/${rawBase}`;

    function fmt(tpl, ...args) {
        return String(tpl ?? '').replace(/\{(\d+)\}/g, (_, i) => args[i] ?? '');
    }

    function esc(s) {
        return String(s ?? '').replace(/&/g, '&amp;').replace(/</g, '&lt;').replace(/>/g, '&gt;');
    }

    function renderErrorsList(errors) {
        if (!errors || !errors.length)
            return '';

        const groups = new Map();
        for (const e of errors) {
            const key = e.filePath || 'Unknown';
            if (!groups.has(key))
                groups.set(key, []);
            groups.get(key).push(e);
        }

        const blocks = [];
        for (const [filePath, fileErrors] of groups) {
            const rows = fileErrors.map(e => `<div class="list-group-item py-2 px-3">
                <div class="d-flex align-items-center gap-2 font-monospace small mb-1">
                    <span class="badge text-bg-danger">${esc(e.errorCode)}</span>
                    <span class="badge text-bg-light border text-body-secondary">${e.line}:${e.column}</span>
                </div>
                <div class="small text-body" style="white-space: pre-wrap;">${esc(e.message)}</div>
            </div>`).join('');

            blocks.push(`<div class="card border-danger-subtle mt-3">
                <div class="card-header bg-body-tertiary py-1 px-3 d-flex justify-content-between align-items-center gap-2 font-monospace small">
                    <span class="fw-semibold text-body-emphasis text-break">${esc(filePath)}</span>
                    <span class="badge text-bg-danger rounded-pill">${fileErrors.length}</span>
                </div>
                <div class="list-group list-group-flush">${rows}</div>
            </div>`);
        }

        return blocks.join('');
    }

    async function postJson(action) {
        const res = await fetch(`${apiBase}/${action}`, {
            method: 'POST',
            headers: { 'RequestVerificationToken': xsrfToken }
        });
        return res.ok
            ? await res.json()
            : null;
    }

    async function runBatchCheck() {
        const data = await postJson('batch');
        if (!data) {
            batchBox.innerHTML = '';
            return;
        }
        const ok = data.failedCount === 0;
        batchBox.innerHTML = `<div class="card mb-4 ${ok ? 'border-success' : 'border-danger'}">
            <div class="card-header d-flex justify-content-between align-items-center ${ok ? 'bg-success-subtle text-success-emphasis' : 'bg-danger-subtle text-danger-emphasis'}">
                <strong>${esc(ok ? i18n.batchSuccess : fmt(i18n.batchError, data.failedCount, data.totalViewsCount))}</strong>
                <span class="small">${esc(fmt(i18n.buildTime, data.elapsedMilliseconds))}</span>
            </div>
            <div class="card-body">
                <div class="d-flex flex-wrap gap-2">
                    <span class="badge text-bg-secondary">${esc(fmt(i18n.total, data.totalViewsCount))}</span>
                    <span class="badge text-bg-success">${esc(fmt(i18n.succeeded, data.succeededCount))}</span>
                    <span class="badge text-bg-danger">${esc(fmt(i18n.failed, data.failedCount))}</span>
                </div>
                ${renderErrorsList(data.errors)}
            </div>
        </div>`;
    }

    resetBtn.addEventListener('click', async () => {
        const origHtml = resetBtn.innerHTML;
        resetBtn.disabled = true;
        resetBtn.innerHTML = `<span class="spinner-border spinner-border-sm me-1" role="status" aria-hidden="true"></span>${origHtml}`;
        try {
            const resetRes = await postJson('reset');
            if (resetRes) {
                const deltaBadge = document.getElementById('ansCompileDeltaBadge');
                if (deltaBadge && deltaBadge.dataset.zeroText)
                    deltaBadge.textContent = deltaBadge.dataset.zeroText;
                await runBatchCheck();
            }
        } finally {
            resetBtn.disabled = false;
            resetBtn.innerHTML = origHtml;
        }
    });

    (async () => {
        resetBtn.disabled = true;
        try {
            await runBatchCheck();
        } finally {
            resetBtn.disabled = false;
        }
    })();

})();
