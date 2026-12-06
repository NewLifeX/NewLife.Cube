(function (global) {
    'use strict';

    function parse(text) {
        var value = text == null ? '' : String(text);
        if (!value.trim()) return { ok: true, value: undefined };
        try {
            return { ok: true, value: JSON.parse(value) };
        } catch (e) {
            return { ok: false, message: e && e.message ? e.message : String(e) };
        }
    }

    function locate(text, message) {
        var match = /line\s+(\d+)\s+column\s+(\d+)/i.exec(message || '');
        if (match) return { line: Number(match[1]), column: Number(match[2]) };

        match = /position\s+(\d+)/i.exec(message || '');
        if (!match) return null;

        var pos = Number(match[1]);
        var before = String(text || '').slice(0, pos);
        var index = before.lastIndexOf('\n');

        return { line: before.split('\n').length, column: pos - index };
    }

    function errorText(root, text, message) {
        var label = root.getAttribute('data-cube-json-error-label') || 'Invalid JSON';
        var loc = locate(text, message);
        return loc ? label + ' (' + loc.line + ':' + loc.column + '): ' + message : label + ': ' + message;
    }

    function setError(root, message, text) {
        var box = root.querySelector('[data-cube-json-error]');
        var ta = root.querySelector('textarea');
        if (box) box.textContent = message ? errorText(root, text, message) : '';
        if (ta) {
            if (message) ta.classList.add('is-invalid');
            else ta.classList.remove('is-invalid');
        }
        root._cubeJsonInvalid = !!message;
    }

    function validate(root) {
        var ta = root && root.querySelector('textarea');
        if (!ta) return true;

        var rs = parse(ta.value);
        setError(root, rs.ok ? '' : rs.message, ta.value);
        return rs.ok;
    }

    function format(root, compact) {
        var ta = root && root.querySelector('textarea');
        if (!ta) return;

        var text = ta.value;
        if (!String(text || '').trim()) {
            setError(root, '', text);
            return;
        }

        var rs = parse(text);
        if (!rs.ok) {
            setError(root, rs.message, text);
            return;
        }

        ta.value = compact ? JSON.stringify(rs.value) : JSON.stringify(rs.value, null, 2);
        setError(root, '', ta.value);
    }

    function bind(root) {
        if (!root || root._cubeJsonBound) return;
        root._cubeJsonBound = true;

        var ta = root.querySelector('textarea');
        if (ta) {
            var timer = null;
            ta.addEventListener('input', function () {
                if (timer) clearTimeout(timer);
                timer = setTimeout(function () { validate(root); }, 300);
            });
            ta.addEventListener('blur', function () { validate(root); });
        }

        var buttons = root.querySelectorAll('[data-cube-json-action]');
        for (var i = 0; i < buttons.length; i++) {
            buttons[i].addEventListener('click', function () {
                format(root, this.getAttribute('data-cube-json-action') === 'compact');
            });
        }

        var form = root.closest ? root.closest('form') : null;
        if (form && !form._cubeJsonBound) {
            form._cubeJsonBound = true;
            form.addEventListener('submit', function (e) {
                var roots = form.querySelectorAll('[data-cube-json]');
                for (var j = 0; j < roots.length; j++) {
                    if (validate(roots[j])) continue;

                    e.preventDefault();
                    e.stopPropagation();

                    var textarea = roots[j].querySelector('textarea');
                    if (textarea) {
                        textarea.focus();
                        if (textarea.scrollIntoView) textarea.scrollIntoView();
                    }
                    return false;
                }
            }, true);
        }
    }

    function init() {
        var roots = document.querySelectorAll('[data-cube-json]');
        for (var i = 0; i < roots.length; i++) bind(roots[i]);
    }

    global.CubeJson = { init: init, validate: validate, format: format, parse: parse };

    if (document.readyState === 'loading') document.addEventListener('DOMContentLoaded', init);
    else init();
})(window);
