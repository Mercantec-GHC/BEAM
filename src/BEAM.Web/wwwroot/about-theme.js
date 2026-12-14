(() => {
    const key = 'beam-about-theme';
    const system = window.matchMedia('(prefers-color-scheme: dark)');
    let preference;
    try { preference = localStorage.getItem(key); } catch { /* Storage can be unavailable. */ }
    const isDark = () => preference === 'dark' || (preference !== 'light' && system.matches);
    function sync() {
        if (preference === 'light' || preference === 'dark') {
            document.documentElement.dataset.aboutTheme = preference;
        }
        document.querySelectorAll('[data-about-theme-toggle]').forEach(button => {
            button.setAttribute('aria-pressed', String(isDark()));
        });
    }
    sync();
    document.addEventListener('DOMContentLoaded', sync);
    system.addEventListener('change', sync);
    document.addEventListener('click', event => {
        if (!event.target.closest('[data-about-theme-toggle]')) return;
        preference = isDark() ? 'light' : 'dark';
        try { localStorage.setItem(key, preference); } catch { /* Keep the selection for this visit. */ }
        sync();
    });
    new MutationObserver(sync).observe(document.documentElement, { childList:true, subtree:true });
})();
