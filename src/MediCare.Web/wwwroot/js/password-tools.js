// MediCare: show/hide password button on every password field,
// plus a Weak / Medium / Strong bar under the main "Password" field on the register pages.
(function () {
    var EYE = '<svg viewBox="0 0 24 24" aria-hidden="true"><path d="M2 12s3.6-7 10-7 10 7 10 7-3.6 7-10 7S2 12 2 12z"/><circle cx="12" cy="12" r="3"/></svg>';
    var EYE_OFF = '<svg viewBox="0 0 24 24" aria-hidden="true"><path d="M3 3l18 18"/><path d="M10.6 5.1A9.8 9.8 0 0 1 12 5c6.4 0 10 7 10 7a17 17 0 0 1-3.2 4.1M6.5 6.6C3.7 8.4 2 12 2 12s3.6 7 10 7c1.7 0 3.2-.4 4.5-1"/><path d="M9.9 9.9a3 3 0 0 0 4.2 4.2"/></svg>';

    function evaluate(v) {
        if (!v) return { level: 0, label: '', tip: '' };
        var missing = [];
        if (v.length < 6) missing.push('at least 6 characters');
        if (!/[a-z]/.test(v)) missing.push('a lowercase letter');
        if (!/[A-Z]/.test(v)) missing.push('an uppercase letter');
        if (!/[0-9]/.test(v)) missing.push('a digit');
        if (!/[^A-Za-z0-9]/.test(v)) missing.push('a symbol');
        if (missing.length) return { level: 1, label: 'Weak', tip: 'Add ' + missing[0] + '.' };
        if (v.length < 10) return { level: 2, label: 'Medium', tip: 'Use 10 or more characters to make it strong.' };
        return { level: 3, label: 'Strong', tip: 'Good password.' };
    }

    function enhance(input) {
        if (input.getAttribute('data-pb-pw')) return;
        input.setAttribute('data-pb-pw', '1');

        var wrap = document.createElement('div');
        wrap.className = 'pb-pw';
        input.parentNode.insertBefore(wrap, input);
        wrap.appendChild(input);

        var btn = document.createElement('button');
        btn.type = 'button';
        btn.className = 'pb-pw-toggle';
        btn.setAttribute('aria-label', 'Show password');
        btn.setAttribute('aria-pressed', 'false');
        btn.innerHTML = EYE;
        btn.addEventListener('click', function () {
            var show = input.type === 'password';
            input.type = show ? 'text' : 'password';
            btn.innerHTML = show ? EYE_OFF : EYE;
            btn.setAttribute('aria-label', show ? 'Hide password' : 'Show password');
            btn.setAttribute('aria-pressed', show ? 'true' : 'false');
            input.focus();
        });
        wrap.appendChild(btn);

        var isMain = input.getAttribute('autocomplete') === 'new-password' && /(^|_)Password$/.test(input.id) && !/Confirm/i.test(input.id);
        if (!isMain) return;

        var meter = document.createElement('div');
        meter.className = 'pb-strength';
        meter.setAttribute('aria-live', 'polite');
        meter.innerHTML = '<div class="pb-strength-bars"><span></span><span></span><span></span></div><div class="pb-strength-text"><b></b><em></em></div>';
        wrap.parentNode.insertBefore(meter, wrap.nextSibling);

        var bars = meter.querySelectorAll('.pb-strength-bars span');
        var label = meter.querySelector('b');
        var tip = meter.querySelector('em');

        function update() {
            var r = evaluate(input.value);
            meter.setAttribute('data-level', String(r.level));
            for (var i = 0; i < bars.length; i++) bars[i].className = i < r.level ? 'on' : '';
            label.textContent = r.label;
            tip.textContent = r.tip;
        }
        input.addEventListener('input', update);
        update();
    }

    function init() {
        var list = document.querySelectorAll('input[type="password"]');
        for (var i = 0; i < list.length; i++) enhance(list[i]);
    }
    if (document.readyState === 'loading') document.addEventListener('DOMContentLoaded', init);
    else init();
})();
