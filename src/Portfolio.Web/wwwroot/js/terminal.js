// =============================================================================
//  terminal.js: the interactive terminal on the home page.
//
//  This file only handles typing and printing. The commands themselves live in
//  C#, in Services/TerminalService.cs. When you press Enter we POST what you
//  typed to /api/terminal, and print the lines that come back.
//
//  Keyboard: Enter runs, ↑/↓ scroll your history, Tab completes, Ctrl+L clears.
// =============================================================================
(() => {
    'use strict';

    const root = document.querySelector('[data-terminal]');
    if (!root) return; // no terminal on this page

    const screen = root.querySelector('[data-terminal-screen]');
    const form = root.querySelector('[data-terminal-form]');
    const input = root.querySelector('[data-terminal-input]');

    // Settings passed in from Index.cshtml through data-* attributes
    const endpoint = root.dataset.endpoint || '/api/terminal';
    const prompt = root.dataset.prompt || '$';
    const commandNames = (root.dataset.commands || '').split(' ').filter(Boolean);

    const history = [];      // commands typed so far
    let historyIndex = 0;    // where ↑/↓ currently points in the history
    let busy = false;        // true while waiting for the server

    // -------------------------------------------------------------- Printing

    // Adds one line to the screen. We always use textContent, never innerHTML,
    // so nothing a visitor types (or the server sends) can inject HTML or scripts.
    function printLine(text, style = 'text', href = null) {
        const line = document.createElement(href ? 'a' : 'p');
        line.className = `t-line t-line--${style}`;
        line.textContent = text;

        if (href) {
            line.href = href;
            if (/^https?:/i.test(href)) {   // external link: open in a new tab
                line.target = '_blank';
                line.rel = 'noopener';
            }
        }

        screen.appendChild(line);
    }

    // Echoes the command the visitor typed, with the prompt in front.
    function printCommand(text) {
        const line = document.createElement('p');
        line.className = 't-line t-line--command';

        const ps1 = document.createElement('span');
        ps1.className = 't-ps1';
        ps1.textContent = `${prompt} `;

        line.append(ps1, document.createTextNode(text));
        screen.appendChild(line);
    }

    function scrollToBottom() {
        screen.scrollTop = screen.scrollHeight;
    }

    // ------------------------------------------------------- Talking to C#

    async function run(rawText) {
        const text = rawText.trim();
        printCommand(text);

        if (!text) {
            scrollToBottom();
            return;
        }

        history.push(text);
        historyIndex = history.length;

        busy = true;
        root.classList.add('is-busy');
        scrollToBottom();

        try {
            const response = await fetch(endpoint, {
                method: 'POST',
                headers: { 'Content-Type': 'application/json', 'Accept': 'application/json' },
                body: JSON.stringify({ input: text }),
            });

            if (!response.ok) throw new Error(`Server answered ${response.status}`);

            // Same shape as the TerminalResult record in C#: { lines: [...], clear: true/false }
            const result = await response.json();

            if (result.clear) screen.replaceChildren();
            for (const line of result.lines) {
                printLine(line.text, line.style, line.href);
            }
        } catch (error) {
            printLine('Connection lost. Please try again in a moment.', 'error');
            console.error('Terminal request failed:', error);
        } finally {
            busy = false;
            root.classList.remove('is-busy');
            scrollToBottom();
        }
    }

    // --------------------------------------------------------------- Input

    form.addEventListener('submit', (event) => {
        event.preventDefault(); // stop the browser reloading the page
        if (busy) return;

        const text = input.value;
        input.value = '';
        run(text);
    });

    input.addEventListener('keydown', (event) => {
        if (event.key === 'ArrowUp' && history.length > 0) {
            event.preventDefault();
            historyIndex = Math.max(0, historyIndex - 1);
            input.value = history[historyIndex];
        } else if (event.key === 'ArrowDown' && history.length > 0) {
            event.preventDefault();
            historyIndex = Math.min(history.length, historyIndex + 1);
            input.value = history[historyIndex] ?? '';
        } else if (event.key === 'Tab') {
            const typed = input.value.trim().toLowerCase();
            if (!typed || typed.includes(' ')) return; // let Tab move focus as normal

            event.preventDefault();
            const matches = commandNames.filter((name) => name.startsWith(typed));
            if (matches.length === 1) {
                input.value = `${matches[0]} `;
            } else if (matches.length > 1) {
                printCommand(input.value);
                printLine(matches.join('   '), 'muted');
                scrollToBottom();
            }
        } else if (event.key.toLowerCase() === 'l' && event.ctrlKey) {
            event.preventDefault();
            screen.replaceChildren();
        }
    });

    // Clicking the screen focuses the input, like a real terminal
    // (but not when you're selecting text to copy, or clicking a link).
    screen.addEventListener('click', (event) => {
        if (event.target.closest('a') || window.getSelection().toString()) return;
        input.focus({ preventScroll: true });
    });

    // Quick-command buttons under the terminal (handy on phones).
    document.querySelectorAll('[data-terminal-run]').forEach((button) => {
        button.addEventListener('click', () => {
            if (!busy) run(button.dataset.terminalRun);
        });
    });
})();
