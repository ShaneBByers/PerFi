// Small helpers the screens need that Blazor cannot do on its own.
window.perfi = (() => {
    const selectable = element => element instanceof HTMLInputElement
        && !['checkbox', 'radio', 'date'].includes(element.type)
        && !element.readOnly
        && element.closest('.pf-page');

    // Clicking or tabbing into a box selects everything, so typing replaces it.
    let justFocused = null;
    document.addEventListener('focusin', event => {
        if (!selectable(event.target)) return;
        justFocused = event.target;
        event.target.select();
    });
    document.addEventListener('mouseup', event => {
        if (event.target === justFocused) event.preventDefault();
        justFocused = null;
    });

    // Enter moves down the balances; on an empty box it first keeps the previous value. ⌘↵ or Ctrl+↵ saves.
    document.addEventListener('keydown', event => {
        if (event.key !== 'Enter') return;
        const save = document.getElementById('save-update');
        if (!save) return;

        if (event.metaKey || event.ctrlKey) {
            event.preventDefault();
            document.activeElement?.blur();
            setTimeout(() => { if (!save.disabled) save.click(); }, 50);
            return;
        }

        const input = event.target;
        if (!(input instanceof HTMLInputElement) || !input.hasAttribute('data-balance')) return;
        event.preventDefault();
        if (input.value.trim() === '' && input.dataset.previous) {
            input.value = input.dataset.previous;
            input.dispatchEvent(new Event('input', { bubbles: true }));
        }
        const inputs = [...document.querySelectorAll('input[data-balance]')];
        inputs[inputs.indexOf(input) + 1]?.focus();
    });

    // Chart tooltips. Built with textContent because names come from the user.
    const tip = document.createElement('div');
    tip.className = 'pf-tip';
    tip.hidden = true;

    const element = (tag, className, text) => {
        const node = document.createElement(tag);
        if (className) node.className = className;
        if (text !== undefined) node.textContent = text;
        return node;
    };

    function showTip(event) {
        const target = event.target.closest?.('[data-tip]');
        if (!target) { tip.hidden = true; return; }

        const data = JSON.parse(target.dataset.tip);
        tip.replaceChildren(element('b', '', data.t));
        for (const [name, value, color] of data.r) {
            const row = element('div', 'pf-row');
            const label = element('span', '', name);
            if (color) {
                const dot = element('span', 'dot');
                dot.style.background = color;
                label.prepend(dot);
            }
            row.append(label, element('span', '', value));
            tip.append(row);
        }

        if (!tip.isConnected) document.body.append(tip);
        tip.hidden = false;
        const { offsetWidth: width, offsetHeight: height } = tip;
        const left = event.clientX + 16 + width > innerWidth ? event.clientX - width - 16 : event.clientX + 16;
        tip.style.left = `${Math.max(4, left)}px`;
        tip.style.top = `${Math.max(4, Math.min(innerHeight - height - 4, event.clientY - height / 2))}px`;
    }
    document.addEventListener('pointermove', showTip);
    document.addEventListener('pointerdown', showTip);
    addEventListener('scroll', () => { tip.hidden = true; }, { passive: true, capture: true });
    addEventListener('popstate', () => { tip.hidden = true; });

    return {
        observeWidth(target, reference) {
            const report = () => reference.invokeMethodAsync('SetWidth', target.clientWidth);
            const observer = new ResizeObserver(() => { if (target.clientWidth > 0) report(); });
            observer.observe(target);
            return { disconnect: () => observer.disconnect() };
        },
        hideTip() { tip.hidden = true; }
    };
})();
