// rev 2026-11-29

(() => {
    const btn = document.getElementById('ansInfoRestartBtn');
    if (!btn)
        return;

    const rawBase = (btn.dataset.apiBase || '/api/ans/access').replace(/\/+$/, '');
    const apiBase = rawBase.startsWith('/') || rawBase.startsWith('http') ? rawBase : `/${rawBase}`;
    const xsrfToken = btn.dataset.xsrf || '';
    const confirmMsg = btn.dataset.confirm || 'Restart application?';
    const restartingLabel = btn.dataset.restarting || 'Restarting...';

    async function waitUntilReadyAndReload() {
        const deadline = Date.now() + 20000;
        await new Promise((r) => setTimeout(r, 800));

        while (Date.now() < deadline) {
            try {
                const res = await fetch(window.location.href, {
                    method: 'HEAD',
                    cache: 'no-store'
                });
                if (res.ok || res.status === 401 || res.status === 403) {
                    window.location.reload();
                    return;
                }
            } catch {
            }
            await new Promise((r) => setTimeout(r, 500));
        }

        window.location.reload();
    }

    btn.addEventListener('click', async () => {
        if (!window.confirm(confirmMsg))
            return;

        btn.disabled = true;
        const originalHtml = btn.innerHTML;
        btn.textContent = restartingLabel;

        try {
            const res = await fetch(`${apiBase}/restart`, {
                method: 'POST',
                headers: { 'RequestVerificationToken': xsrfToken }
            });

            if (!res.ok) {
                btn.disabled = false;
                btn.innerHTML = originalHtml;
                return;
            }
        } catch {
        }

        await waitUntilReadyAndReload();
    });
})();
