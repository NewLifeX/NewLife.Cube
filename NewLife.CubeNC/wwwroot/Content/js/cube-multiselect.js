// Tabler 多选下拉：把原生 select[multiple] 包装成"按钮 + 复选面板"，保持表单提交语义不变。
// 原生 multiple 在窄栏里只能显示一行、滚动条挤压文字；ACE 用 bootstrap-multiselect 解决，
// Tabler 侧不引入 BS3 插件，这里用无依赖实现（仅供整页导航外壳使用）。
(function () {
    'use strict';

    var OPEN = 'is-open';

    var i18n = {
        selectAll: '全选',
        clearAll: '清空',
        filter: '筛选…',
        none: '未选择'
    };

    if (document.body && document.body.dataset.cubeMultiselectI18n) {
        try { i18n = JSON.parse(document.body.dataset.cubeMultiselectI18n); } catch (e) { }
    }

    function optionText(option) {
        return (option.textContent || '').trim();
    }

    function create(tag, cls, html) {
        var el = document.createElement(tag);
        if (cls) el.className = cls;
        if (html != null) el.innerHTML = html;
        return el;
    }

    function selectedNames(select) {
        var names = [];
        for (var i = 0; i < select.options.length; i++) {
            if (select.options[i].selected) names.push(optionText(select.options[i]));
        }
        return names;
    }

    function summary(names) {
        if (!names.length) return i18n.none;
        if (names.length <= 2) return names.join('、');
        return names[0] + ' +' + (names.length - 1);
    }

    // 只读场景（详情页 fieldset[disabled]）：只渲染已选摘要，不提供展开
    function renderReadonly(select) {
        var root = create('div', 'cube-ms is-readonly');
        var button = create('button', 'cube-ms-toggle');
        button.type = 'button';
        button.disabled = true;

        var label = create('span', 'cube-ms-label');
        var names = selectedNames(select);
        label.textContent = names.length ? summary(names) : '—';
        button.appendChild(label);
        root.appendChild(button);

        select.classList.add('cube-ms-native');
        select.parentNode.insertBefore(root, select.nextSibling);
    }

    function enhance(select) {
        if (select.dataset.cubeMultiselect) return;
        select.dataset.cubeMultiselect = '1';

        // 只读场景先渲染摘要：详情页可能没有枚举选项，仍要占位
        if (select.disabled || select.closest('fieldset[disabled]')) {
            renderReadonly(select);
            return;
        }

        var options = Array.prototype.slice.call(select.options);
        if (!options.length) return;

        var root = create('div', 'cube-ms');
        var button = create('button', 'cube-ms-toggle');
        button.type = 'button';
        button.setAttribute('aria-haspopup', 'listbox');
        button.setAttribute('aria-expanded', 'false');

        var label = create('span', 'cube-ms-label');
        var caret = create('span', 'cube-ms-caret', '<i class="fa fa-angle-down" aria-hidden="true"></i>');
        button.appendChild(label);
        button.appendChild(caret);

        var panel = create('div', 'cube-ms-panel');
        panel.hidden = true;

        var head = create('div', 'cube-ms-head');
        var all = create('button', 'cube-ms-action');
        all.type = 'button';
        all.textContent = i18n.selectAll;
        var none = create('button', 'cube-ms-action');
        none.type = 'button';
        none.textContent = i18n.clearAll;
        head.appendChild(all);
        head.appendChild(none);

        var searchWrap = create('div', 'cube-ms-search');
        var search = create('input');
        search.type = 'search';
        search.placeholder = i18n.filter;
        searchWrap.appendChild(search);
        if (options.length <= 8) searchWrap.hidden = true;

        var list = create('ul', 'cube-ms-list');
        list.setAttribute('role', 'listbox');
        list.setAttribute('aria-multiselectable', 'true');

        options.forEach(function (option, index) {
            var li = create('li', 'cube-ms-option');
            var id = (select.id || 'cube-ms') + '_opt' + index;
            var box = create('input');
            box.type = 'checkbox';
            box.id = id;
            box.checked = option.selected;
            box.disabled = option.disabled;

            var text = create('label');
            text.setAttribute('for', id);
            text.textContent = optionText(option);

            li.appendChild(box);
            li.appendChild(text);
            box.addEventListener('change', function () {
                option.selected = box.checked;
                select.dispatchEvent(new Event('change', { bubbles: true }));
                sync();
            });

            list.appendChild(li);
        });

        panel.appendChild(head);
        panel.appendChild(searchWrap);
        panel.appendChild(list);

        root.appendChild(button);
        root.appendChild(panel);

        // 原生控件隐藏但仍参与表单提交；不设 disabled，避免丢值
        select.classList.add('cube-ms-native');
        select.parentNode.insertBefore(root, select.nextSibling);

        function sync() {
            var names = selectedNames(select);
            label.textContent = summary(names);
            label.title = names.join('、');

            // 让外部（列表筛选等）能感知当前值
            var values = [];
            for (var i = 0; i < select.options.length; i++) {
                if (select.options[i].selected) values.push(select.options[i].value);
            }
            root.setAttribute('data-value', values.join(','));
        }

        function toggle(show) {
            var next = show == null ? !root.classList.contains(OPEN) : show;
            root.classList.toggle(OPEN, next);
            panel.hidden = !next;
            button.setAttribute('aria-expanded', next ? 'true' : 'false');
            if (next) {
                var first = list.querySelector('.cube-ms-option:not([hidden]) input');
                if (first) first.focus();
            }
        }

        button.addEventListener('click', function (e) {
            e.preventDefault();
            toggle();
        });

        panel.addEventListener('click', function (e) {
            e.stopPropagation();
        });

        all.addEventListener('click', function () {
            Array.prototype.forEach.call(list.querySelectorAll('.cube-ms-option:not([hidden]) input'), function (b) {
                if (b.disabled || b.checked) return;
                b.checked = true;
                b.dispatchEvent(new Event('change'));
            });
        });

        none.addEventListener('click', function () {
            Array.prototype.forEach.call(list.querySelectorAll('.cube-ms-option input'), function (b) {
                if (!b.checked) return;
                b.checked = false;
                b.dispatchEvent(new Event('change'));
            });
        });

        search.addEventListener('input', function () {
            var keyword = search.value.trim().toLowerCase();
            Array.prototype.forEach.call(list.children, function (li) {
                li.hidden = keyword && li.textContent.toLowerCase().indexOf(keyword) < 0;
            });
        });

        document.addEventListener('click', function (e) {
            if (root.classList.contains(OPEN) && !root.contains(e.target)) toggle(false);
        });

        document.addEventListener('keydown', function (e) {
            if (e.key === 'Escape' && root.classList.contains(OPEN)) {
                toggle(false);
                button.focus();
            }
        });

        select.addEventListener('change', sync);
        sync();
    }

    function init(scope) {
        var nodes = (scope || document).querySelectorAll('select[multiple]');
        for (var i = 0; i < nodes.length; i++) {
            enhance(nodes[i]);
        }
    }

    if (document.readyState === 'loading') {
        document.addEventListener('DOMContentLoaded', function () { init(); });
    } else {
        init();
    }

    window.cubeInitMultiselect = init;
})();
