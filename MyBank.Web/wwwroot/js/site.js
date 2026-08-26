(() => {
    const toggle = document.querySelector('[data-nav-toggle]');
    const nav = document.querySelector('[data-site-nav]');
    const themeToggle = document.querySelector('[data-theme-toggle]');
    const themeLabel = document.querySelector('[data-theme-label]');
    const themeColor = document.querySelector('meta[name="theme-color"]');
    const t = value => window.MyBankI18n?.t(value) ?? value;

    toggle?.addEventListener('click', () => nav?.classList.toggle('open'));

    const applyTheme = (theme, persist = false) => {
        const dark = theme === 'dark';
        document.documentElement.dataset.theme = dark ? 'dark' : 'light';
        document.documentElement.style.colorScheme = dark ? 'dark' : 'light';
        themeToggle?.setAttribute('aria-pressed', String(dark));
        themeToggle?.setAttribute('aria-label', t(dark ? 'فعال‌کردن حالت روشن' : 'فعال‌کردن حالت تیره'));
        if (themeLabel) themeLabel.textContent = t(dark ? 'تیره' : 'روشن');
        if (themeColor) themeColor.content = dark ? '#071612' : '#071b18';

        if (persist) {
            try {
                localStorage.setItem('mybank-theme', dark ? 'dark' : 'light');
            } catch {
                // Theme switching still works when browser storage is unavailable.
            }
        }
    };

    applyTheme(document.documentElement.dataset.theme || 'light');
    themeToggle?.addEventListener('click', () => {
        const nextTheme = document.documentElement.dataset.theme === 'dark' ? 'light' : 'dark';
        applyTheme(nextTheme, true);
    });
    document.addEventListener('mybank:languagechange', () => {
        applyTheme(document.documentElement.dataset.theme || 'light');
    });

    document.querySelectorAll('[data-toggle-password]').forEach(button => {
        button.addEventListener('click', () => {
            const input = button.parentElement?.querySelector('input');
            if (!input) return;
            input.type = input.type === 'password' ? 'text' : 'password';
            button.textContent = input.type === 'password' ? '◉' : '◌';
        });
    });

    const featureNavigation = document.querySelector('[data-feature-navigation]');
    if (featureNavigation) {
        const featureLinks = [...featureNavigation.querySelectorAll('[data-feature-key]')];
        let selectedFeature = 'transfers';

        try {
            selectedFeature = sessionStorage.getItem('mybank-selected-feature') || selectedFeature;
        } catch {
            // The default selection still works when browser storage is unavailable.
        }

        const selectFeature = key => {
            featureLinks.forEach(link => {
                const selected = link.dataset.featureKey === key;
                link.classList.toggle('feature-active', selected);
                link.setAttribute('aria-current', selected ? 'page' : 'false');
            });
        };

        selectFeature(selectedFeature);

        featureLinks.forEach(link => {
            link.addEventListener('click', event => {
                if (event.button !== 0 || event.ctrlKey || event.metaKey || event.shiftKey || event.altKey) return;

                event.preventDefault();
                const key = link.dataset.featureKey;
                selectFeature(key);
                link.classList.add('feature-clicked');

                try {
                    sessionStorage.setItem('mybank-selected-feature', key);
                } catch {
                    // Navigation should never depend on browser storage.
                }

                window.setTimeout(() => window.location.assign(link.href), 480);
            });
        });
    }
})();
