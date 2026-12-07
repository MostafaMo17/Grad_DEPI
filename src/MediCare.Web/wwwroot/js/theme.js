/* MediCare theme controller.
   One source of truth: <html data-theme="light|dark">.
   The inline snippet in each layout sets the attribute before paint; this file
   keeps it in sync with the toggle, localStorage and the OS preference. */
(function () {
    'use strict';

    var STORAGE_KEY = 'medicare-theme';
    var root = document.documentElement;
    var media = window.matchMedia ? window.matchMedia('(prefers-color-scheme: dark)') : null;

    /* Sign-in and registration screens are pinned to light by the layout. Stop
       here so a stored dark choice is neither applied nor overwritten there. */
    if (root.getAttribute('data-theme-locked') === 'true') {
        root.setAttribute('data-theme', 'light');
        return;
    }

    function storedTheme() {
        try {
            var value = window.localStorage.getItem(STORAGE_KEY);
            return value === 'dark' || value === 'light' ? value : null;
        } catch (error) {
            return null;
        }
    }

    function systemTheme() {
        return media && media.matches ? 'dark' : 'light';
    }

    function currentTheme() {
        return root.getAttribute('data-theme') === 'dark' ? 'dark' : 'light';
    }

    function syncButton(button) {
        var dark = currentTheme() === 'dark';
        var label = dark ? 'Switch to light theme' : 'Switch to dark theme';
        button.setAttribute('aria-pressed', dark ? 'true' : 'false');
        button.setAttribute('aria-label', label);
        button.setAttribute('title', label);
    }

    function syncAllButtons() {
        var buttons = document.querySelectorAll('[data-theme-toggle]');
        for (var i = 0; i < buttons.length; i += 1) {
            syncButton(buttons[i]);
        }
    }

    function syncMeta(theme) {
        var meta = document.querySelector('meta[name="theme-color"]');
        if (!meta) {
            meta = document.createElement('meta');
            meta.setAttribute('name', 'theme-color');
            document.head.appendChild(meta);
        }
        meta.setAttribute('content', theme === 'dark' ? '#12141F' : '#FAF8F7');
    }

    function applyTheme(theme, persist) {
        var next = theme === 'dark' ? 'dark' : 'light';
        root.setAttribute('data-theme', next);

        if (persist) {
            try {
                window.localStorage.setItem(STORAGE_KEY, next);
            } catch (error) {
                /* Private mode / storage disabled: the session still switches. */
            }
        }

        syncAllButtons();
        syncMeta(next);
    }

    function flashTransition() {
        root.classList.add('mc-theme-transition');
        window.setTimeout(function () {
            root.classList.remove('mc-theme-transition');
        }, 300);
    }

    function toggleTheme() {
        flashTransition();
        applyTheme(currentTheme() === 'dark' ? 'light' : 'dark', true);
    }

    /* Start from the same value the inline head script already chose. */
    applyTheme(currentTheme() === 'dark' ? 'dark' : (storedTheme() || systemTheme()), false);

    document.addEventListener('click', function (event) {
        var button = event.target.closest ? event.target.closest('[data-theme-toggle]') : null;
        if (!button) {
            return;
        }
        event.preventDefault();
        toggleTheme();
    });

    /* Keep following the OS only while the visitor has not made a choice. */
    function handleSystemChange() {
        if (!storedTheme()) {
            flashTransition();
            applyTheme(systemTheme(), false);
        }
    }

    if (media) {
        if (media.addEventListener) {
            media.addEventListener('change', handleSystemChange);
        } else if (media.addListener) {
            media.addListener(handleSystemChange);
        }
    }

    window.addEventListener('storage', function (event) {
        if (event.key === STORAGE_KEY && (event.newValue === 'dark' || event.newValue === 'light')) {
            flashTransition();
            applyTheme(event.newValue, false);
        }
    });

    function toggleContent() {
        return '<svg class="theme-toggle-moon" viewBox="0 0 24 24" aria-hidden="true">' +
            '<path d="M21 12.8A8.5 8.5 0 1 1 11.2 3a6.6 6.6 0 0 0 9.8 9.8Z"/></svg>' +
            '<svg class="theme-toggle-sun" viewBox="0 0 24 24" aria-hidden="true">' +
            '<circle cx="12" cy="12" r="4"/>' +
            '<path d="M12 2v2M12 20v2M4.9 4.9l1.4 1.4M17.7 17.7l1.4 1.4M2 12h2M20 12h2M4.9 19.1l1.4-1.4M17.7 6.3l1.4-1.4"/></svg>';
    }

    function createToggle(extraClass) {
        var button = document.createElement('button');
        button.type = 'button';
        button.className = 'theme-toggle' + (extraClass ? ' ' + extraClass : '');
        button.setAttribute('data-theme-toggle', '');
        button.innerHTML = toggleContent();
        return button;
    }

    /* Dashboard pages draw their own top bar, so the shell has no header to put
       the switch in. Mirror the sidebar switch into that bar without touching
       the dashboard views. Pages that already use the shared header toggle
       (public layout) keep that one and do not get a second injected copy. */
    function mirrorIntoTops() {
        if (document.querySelector('.mc-header [data-theme-toggle]')) {
            syncAllButtons();
            return;
        }

        var bars = document.querySelectorAll('.dsh-top-r, .pd-top-actions');
        for (var i = 0; i < bars.length; i += 1) {
            if (bars[i].querySelector('[data-theme-toggle]')) {
                continue;
            }
            var button = createToggle('theme-toggle--topbar');
            bars[i].appendChild(button);
        }
        syncAllButtons();
    }

    function loadUiAlerts() {
        if (!document.querySelector('[data-flash], form[data-confirm]')) {
            return;
        }
        if (document.querySelector('script[data-ui-alerts]')) {
            return;
        }

        var script = document.querySelector('script[src*="theme.js"]');
        var src = script ? script.src.replace(/theme\.js(\?.*)?$/, 'ui-alerts.js') : '/js/ui-alerts.js';
        var loader = document.createElement('script');
        loader.src = src;
        loader.defer = true;
        loader.setAttribute('data-ui-alerts', '');
        document.body.appendChild(loader);
    }

    function init() {
        mirrorIntoTops();
        syncAllButtons();
        loadUiAlerts();
    }

    if (document.readyState === 'loading') {
        document.addEventListener('DOMContentLoaded', init);
    } else {
        init();
    }
}());
