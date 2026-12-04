// 魔方 MVC 外壳 iframe 多标签。仅在外壳页启用 EnableTabs 时加载。
// 约定：菜单链接保留 href + target="main"，JS 拦截失败时仍按原方式打开。
(function () {
    'use strict';

    var root = document.getElementById('cubeTabs');
    var panes = document.getElementById('cubeTabPanes');
    if (!root || !panes) return;

    var scroll = root.querySelector('.cube-tabs-scroll');
    var homeUrl = normalize(root.getAttribute('data-home-url') || '/Admin/Index/Dashboard');
    var homeTitle = root.getAttribute('data-home-title') || 'Dashboard';
    // 界面文案由外壳页按请求语言下发，缺失时回退英文源文
    var i18n = {
        refresh: root.getAttribute('data-text-refresh') || 'Refresh',
        close: root.getAttribute('data-text-close') || 'Close',
        closeOthers: root.getAttribute('data-text-close-others') || 'Close others',
        closeAll: root.getAttribute('data-text-close-all') || 'Close all'
    };
    var maxTabs = parseInt(root.getAttribute('data-max') || '10', 10) || 10;
    var storageKey = 'cube-tabs-v1';
    var tabs = [];
    var activeUrl = '';
    var menuEl = null;

    function normalize(url) {
        if (!url) return '';
        try {
            var u = new URL(url, window.location.origin);
            if (u.origin !== window.location.origin) return '';
            return u.pathname + u.search + u.hash;
        } catch (e) {
            return '';
        }
    }

    function sameOrigin(url) {
        return !!normalize(url);
    }

    function find(url) {
        url = normalize(url);
        for (var i = 0; i < tabs.length; i++) {
            if (tabs[i].url === url) return tabs[i];
        }
        return null;
    }

    function findMenuTitle(url) {
        url = normalize(url);
        var links = document.querySelectorAll('.nav-list a[data-url]');
        for (var i = 0; i < links.length; i++) {
            if (normalize(links[i].getAttribute('data-url')) === url) {
                return links[i].getAttribute('data-title') || (links[i].textContent || '').replace(/\s+/g, ' ').trim();
            }
        }
        return '';
    }

    function ensureHome() {
        var home = find(homeUrl);
        if (home) {
            home.home = true;
            return;
        }

        // 首页必须排在最前
        tabs.unshift({ url: homeUrl, title: homeTitle, home: true });
    }

    function save() {
        try {
            var data = [];
            for (var i = 0; i < tabs.length; i++) {
                data.push({ url: tabs[i].url, title: tabs[i].title });
            }
            sessionStorage.setItem(storageKey, JSON.stringify({ tabs: data, active: activeUrl }));
        } catch (e) {
            // 隐私模式或存储被禁用时忽略
        }
    }

    function load() {
        try {
            var data = JSON.parse(sessionStorage.getItem(storageKey) || 'null');
            if (data && data.tabs && data.tabs.length) {
                for (var i = 0; i < data.tabs.length && tabs.length < maxTabs; i++) {
                    var url = normalize(data.tabs[i].url);
                    if (!url || find(url)) continue;
                    tabs.push({ url: url, title: data.tabs[i].title || findMenuTitle(url) || url, home: false });
                }
                activeUrl = normalize(data.active || '');
            }
        } catch (e) {
            tabs = [];
            activeUrl = '';
        }

        ensureHome();
        if (!find(activeUrl)) activeUrl = homeUrl;
    }

    function createTabElement(tab) {
        var el = document.createElement('div');
        el.className = 'cube-tab' + (tab.home ? ' home' : '');
        el.setAttribute('role', 'tab');
        el.setAttribute('data-url', tab.url);
        el.setAttribute('tabindex', '-1');

        var icon = document.createElement('i');
        icon.className = 'fa ' + (tab.home ? 'fa-home' : 'fa-file-text-o');
        icon.setAttribute('aria-hidden', 'true');
        el.appendChild(icon);

        var title = document.createElement('span');
        title.className = 'cube-tab-title';
        title.textContent = tab.title || tab.url;
        title.title = tab.title || tab.url;
        el.appendChild(title);

        if (!tab.home) {
            var close = document.createElement('button');
            close.type = 'button';
            close.className = 'close';
            close.setAttribute('aria-label', i18n.close + ' ' + (tab.title || tab.url));
            close.innerHTML = '<i class="fa fa-times" aria-hidden="true"></i>';
            close.addEventListener('click', function (e) {
                e.stopPropagation();
                closeTab(tab.url);
            });
            el.appendChild(close);
        }

        el.addEventListener('click', function () {
            activate(tab.url);
        });
        el.addEventListener('mousedown', function (e) {
            if (e.button === 1) {
                e.preventDefault();
                closeTab(tab.url);
            }
        });
        el.addEventListener('keydown', function (e) {
            if (e.key === 'Enter' || e.key === ' ') {
                e.preventDefault();
                activate(tab.url);
            } else if (e.key === 'Delete') {
                e.preventDefault();
                closeTab(tab.url);
            } else if (e.key === 'ArrowLeft' || e.key === 'ArrowRight') {
                e.preventDefault();
                var list = scroll.querySelectorAll('.cube-tab');
                var index = Array.prototype.indexOf.call(list, el);
                var next = e.key === 'ArrowLeft' ? index - 1 : index + 1;
                if (next >= 0 && next < list.length) list[next].focus();
            }
        });
        el.addEventListener('contextmenu', function (e) {
            e.preventDefault();
            showMenu(e.clientX, e.clientY, tab.url);
        });

        return el;
    }

    function render() {
        scroll.innerHTML = '';
        for (var i = 0; i < tabs.length; i++) {
            var el = createTabElement(tabs[i]);
            if (tabs[i].url === activeUrl) {
                el.classList.add('active');
                el.setAttribute('aria-selected', 'true');
                el.setAttribute('tabindex', '0');
            } else {
                el.setAttribute('aria-selected', 'false');
            }
            scroll.appendChild(el);
        }

        var active = scroll.querySelector('.cube-tab.active');
        if (active && active.scrollIntoView) {
            try { active.scrollIntoView({ block: 'nearest', inline: 'nearest' }); } catch (e) { }
        }
    }

    function getPane(url) {
        var list = panes.querySelectorAll('.cube-tab-pane');
        for (var i = 0; i < list.length; i++) {
            if (normalize(list[i].getAttribute('data-url')) === url) return list[i];
        }

        var pane = document.createElement('div');
        pane.className = 'cube-tab-pane';
        pane.setAttribute('data-url', url);

        var frame = document.createElement('iframe');
        frame.setAttribute('frameborder', '0');
        frame.setAttribute('data-url', url);
        frame.src = url;
        frame.addEventListener('load', function () {
            if (activeUrl === url) locateMenu(url);
        });
        pane.appendChild(frame);
        panes.appendChild(pane);

        return pane;
    }

    function locateMenu(url) {
        if (typeof window.cubeLocateMenu === 'function') {
            window.cubeLocateMenu(url);
            return;
        }
        // 外壳内联脚本可能尚未完成 ready，稍后重试一次
        window.setTimeout(function () {
            if (typeof window.cubeLocateMenu === 'function') window.cubeLocateMenu(url);
        }, 100);
    }

    function activate(url) {
        url = normalize(url);
        var tab = find(url);
        if (!tab) return;

        activeUrl = url;
        var items = scroll.querySelectorAll('.cube-tab');
        for (var i = 0; i < items.length; i++) {
            var active = items[i].getAttribute('data-url') === url;
            items[i].classList.toggle('active', active);
            items[i].setAttribute('aria-selected', active ? 'true' : 'false');
            items[i].setAttribute('tabindex', active ? '0' : '-1');
        }

        var pane = getPane(url);
        var paneList = panes.querySelectorAll('.cube-tab-pane');
        for (var j = 0; j < paneList.length; j++) {
            paneList[j].classList.toggle('active', paneList[j] === pane);
        }

        // 只让当前 iframe 使用 name=main，保证 target="main" 指向当前标签
        var frames = panes.querySelectorAll('iframe');
        for (var k = 0; k < frames.length; k++) frames[k].removeAttribute('name');
        var frame = pane.querySelector('iframe');
        if (frame) frame.setAttribute('name', 'main');

        save();
        locateMenu(url);
    }

    function addTab(url, title) {
        url = normalize(url);
        if (!url) return false;

        var tab = find(url);
        if (tab) {
            activate(url);
            return false;
        }

        if (tabs.length >= maxTabs) {
            for (var i = 0; i < tabs.length; i++) {
                if (!tabs[i].home && tabs[i].url !== activeUrl) {
                    closeTab(tabs[i].url, true);
                    break;
                }
            }
        }

        tabs.push({ url: url, title: title || findMenuTitle(url) || url, home: false });
        render();
        activate(url);
        return false;
    }

    function closeTab(url, skipActivate) {
        url = normalize(url);
        var tab = find(url);
        if (!tab || tab.home) return;

        var index = tabs.indexOf(tab);
        tabs.splice(index, 1);

        var paneList = panes.querySelectorAll('.cube-tab-pane');
        for (var i = 0; i < paneList.length; i++) {
            if (normalize(paneList[i].getAttribute('data-url')) === url) {
                paneList[i].parentNode.removeChild(paneList[i]);
                break;
            }
        }

        if (activeUrl === url) {
            var next = tabs[index] || tabs[index - 1] || tabs[0];
            activeUrl = next ? next.url : homeUrl;
            render();
            if (!skipActivate) activate(activeUrl);
        } else {
            render();
            save();
        }
    }

    function closeOthers(url) {
        url = normalize(url);
        var keep = find(url) || find(activeUrl);
        if (!keep) return;

        var next = [];
        for (var i = 0; i < tabs.length; i++) {
            if (tabs[i].home || tabs[i].url === keep.url) next.push(tabs[i]);
        }
        tabs = next;
        removeOrphanPanes();
        activeUrl = keep.url;
        render();
        activate(keep.url);
    }

    function closeAll() {
        var home = find(homeUrl);
        tabs = home ? [home] : [{ url: homeUrl, title: homeTitle, home: true }];
        removeOrphanPanes();
        activeUrl = homeUrl;
        render();
        activate(homeUrl);
    }

    function removeOrphanPanes() {
        var list = panes.querySelectorAll('.cube-tab-pane');
        for (var i = 0; i < list.length; i++) {
            var url = normalize(list[i].getAttribute('data-url'));
            if (!find(url)) list[i].parentNode.removeChild(list[i]);
        }
    }

    function refreshActive() {
        var pane = panes.querySelector('.cube-tab-pane.active');
        if (!pane) return;
        var frame = pane.querySelector('iframe');
        if (!frame) return;
        try {
            frame.contentWindow.location.reload();
        } catch (e) {
            frame.src = frame.src;
        }
    }

    function hideMenu() {
        if (menuEl && menuEl.parentNode) menuEl.parentNode.removeChild(menuEl);
        menuEl = null;
    }

    function showMenu(x, y, url) {
        hideMenu();
        menuEl = document.createElement('div');
        menuEl.className = 'cube-tab-menu';
        menuEl.style.left = x + 'px';
        menuEl.style.top = y + 'px';

        addMenuItem(i18n.refresh, function () { hideMenu(); activate(url); refreshActive(); });
        if (normalize(url) !== homeUrl) addMenuItem(i18n.close, function () { hideMenu(); closeTab(url); });
        addMenuItem(i18n.closeOthers, function () { hideMenu(); closeOthers(url); });
        addMenuItem(i18n.closeAll, function () { hideMenu(); closeAll(); });

        document.body.appendChild(menuEl);
    }

    function addMenuItem(text, handler) {
        var a = document.createElement('a');
        a.href = '#';
        a.textContent = text;
        a.addEventListener('click', function (e) {
            e.preventDefault();
            handler();
        });
        menuEl.appendChild(a);
    }

    function bindActions() {
        var refresh = root.querySelector('[data-action="refresh"]');
        if (refresh) refresh.addEventListener('click', refreshActive);

        var others = root.querySelector('[data-action="close-others"]');
        if (others) others.addEventListener('click', function () { closeOthers(activeUrl); });

        var all = root.querySelector('[data-action="close-all"]');
        if (all) all.addEventListener('click', closeAll);
    }

    function bindMenu() {
        document.addEventListener('click', function (e) {
            if (e.defaultPrevented) return;
            if (e.button && e.button !== 0) return;
            if (e.ctrlKey || e.metaKey || e.shiftKey || e.altKey) return;

            var a = e.target;
            while (a && a !== document && a.tagName !== 'A') a = a.parentNode;
            if (!a || a === document) return;
            if (a.getAttribute('target') === '_blank') return;

            var url = a.getAttribute('data-url');
            if (!url || !sameOrigin(url)) return;

            e.preventDefault();
            addTab(url, a.getAttribute('data-title') || (a.textContent || '').replace(/\s+/g, ' ').trim());
        });

        document.addEventListener('click', hideMenu);
        document.addEventListener('scroll', hideMenu, true);
        window.addEventListener('resize', hideMenu);
    }

    function openHashTab() {
        var hash = window.location.hash || '';
        if (hash.indexOf('#/') !== 0) return;
        var url = hash.substring(1);
        try { url = decodeURIComponent(url); } catch (e) { }
        if (!sameOrigin(url)) return;
        window.setTimeout(function () { addTab(url, findMenuTitle(url)); }, 0);
    }

    // 初始化
    load();
    render();
    activate(activeUrl);
    bindActions();
    bindMenu();
    openHashTab();

    window.cubeAddTab = addTab;
    window.cubeCloseTab = closeTab;
    window.cubeRefreshTab = refreshActive;
})();
