// rev 2026-12-02

(() => {
    document.querySelectorAll('.js-ans-copy').forEach((btn) => {
        btn.addEventListener('click', async () => {
            const targetId = btn.dataset.target;
            const input = targetId ? document.getElementById(targetId) : null;
            if (!input)
                return;

            try {
                await navigator.clipboard.writeText(input.value);
                btn.classList.replace('btn-outline-secondary', 'btn-success');
                setTimeout(() => {
                    btn.classList.replace('btn-success', 'btn-outline-secondary');
                }, 1200);
            } catch {
                input.select();
            }
        });
    });

    const root = document.getElementById('ansKeyGenRoot');
    const form = document.getElementById('ansKeyGenForm');
    if (!root || !form)
        return;

    const i18n = JSON.parse(root.dataset.i18n || '{}');
    const xsrfToken = root.dataset.xsrf || '';
    const rawBase = (root.dataset.apiBase || '/api/ans/access').replace(/\/+$/, '');
    const apiBase = rawBase.startsWith('/') || rawBase.startsWith('http')
        ? rawBase
        : `/${rawBase}`;

    const userInput = document.getElementById('ansKeyGenUser');
    const customKeyInput = document.getElementById('ansKeyGenCustomKey');
    const submitBtn = document.getElementById('ansKeyGenSubmitBtn');
    const errBox = document.getElementById('ansKeyGenError');
    const resultBox = document.getElementById('ansKeyGenResultBox');
    const plainOut = document.getElementById('ansKeyGenPlainOut');
    const jsonOut = document.getElementById('ansKeyGenJsonOut');

    form.addEventListener('submit', async (e) => {
        e.preventDefault();
        if (!userInput || !customKeyInput || !submitBtn || !errBox || !resultBox || !plainOut || !jsonOut)
            return;

        errBox.classList.add('d-none');
        const origHtml = submitBtn.innerHTML;
        submitBtn.disabled = true;
        submitBtn.innerHTML = `<span class="spinner-border spinner-border-sm me-1" role="status" aria-hidden="true"></span>${origHtml}`;

        try {
            const res = await fetch(`${apiBase}/keygen`, {
                method: 'POST',
                headers: {
                    'Content-Type': 'application/json',
                    'RequestVerificationToken': xsrfToken
                },
                body: JSON.stringify({
                    username: userInput.value,
                    customKey: customKeyInput.value
                })
            });

            if (res.ok) {
                const data = await res.json();
                plainOut.value = data.plainKey || '';
                jsonOut.value = data.jsonSnippet || '';
                resultBox.classList.remove('d-none');
                return;
            }

            if (res.status === 429)
                errBox.textContent = i18n.errRateLimit || 'Too many requests.';
            else
                errBox.textContent = i18n.errGeneric || 'Error.';

            errBox.classList.remove('d-none');
        } catch {
            errBox.textContent = i18n.errGeneric || 'Network error.';
            errBox.classList.remove('d-none');
        } finally {
            submitBtn.disabled = false;
            submitBtn.innerHTML = origHtml;
        }
    });
})();
