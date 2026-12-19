// =============================================================================
//  site.js: the only JavaScript used on every page. The site works without it;
//  it just adds two small conveniences:
//    1. "Copy" buttons (data-copy="text to copy")
//    2. "Print" buttons (data-print), used on the CV page
//
//  The home page's terminal has its own file: terminal.js.
//
//  Everything is wrapped in (() => { ... })() so our variables don't leak into
//  the global scope and clash with other scripts.
// =============================================================================
(() => {
    'use strict';

    // ------------------------------------------------------------- 1. Copy
    document.querySelectorAll('[data-copy]').forEach((button) => {
        button.addEventListener('click', async () => {
            const original = button.textContent;
            try {
                await navigator.clipboard.writeText(button.dataset.copy);
                button.textContent = 'Copied';
            } catch {
                // Clipboard blocked (old browser or no permission): open the email app instead.
                window.location.href = `mailto:${button.dataset.copy}`;
                return;
            }
            setTimeout(() => { button.textContent = original; }, 2000);
        });
    });

    // ------------------------------------------------------------ 2. Print
    document.querySelectorAll('[data-print]').forEach((button) => {
        button.addEventListener('click', () => window.print());
    });
})();
