//JS
// layui 2.8 起内置模块全部打进 layui.js，自定义模块必须显式映射路径（默认解析到 base + 模块名）
layui.config({ base: window.CUBE_LAYUI_BASE || '/Content/layui/' });
layui.extend({ element_cube: 'modules/element_cube' });

layui.use(['element_cube', 'layer', 'util'], function () {
    var cube = layui.element_cube,
        layer = layui.layer,
        util = layui.util,
        $ = layui.$;

    //头部事件
    util.event('lay-header-event', {
        // 左侧菜单
        menuLeft: function (othis) {
            $('.layui-index-shade').addClass('layui-layer-shade');
            $('.layui-layout').removeClass('cube-layout-admin');
        },
        // 右侧菜单
        menuRight: function () {
            layer.open({
                type: 1,
                content: '<div style="padding: 15px;">处理右侧面板的操作</div>',
                area: ['260px', '100%'],
                offset: 'rt', //右上角
                anim: 5,
                shadeClose: true
            });
        },
        // 设置菜单
        menuSetting: function (othis) {
            var url = othis.data('url');
            var title = othis.data('title');
            var isout = othis.data('loginout');
            // 过滤登出菜单操作
            if (isout) {
                console.log('open');
                location.href = url;
                return;
            }

            cubeAddTab(url, title);
        }
    });

    // 菜单按钮是 li[role=button]，补齐键盘触发；触屏和鼠标仍走 Layui 的点击事件
    $('[lay-header-event="menuLeft"]').on('keydown', function (e) {
        if (e.key === 'Enter' || e.key === ' ') {
            e.preventDefault();
            $(this).trigger('click');
        }
    });

    // 遮罩层事件
    util.event('layui-layer-shade-event', {
        shadeClose: function (othis) {
            $('.layui-index-shade').removeClass('layui-layer-shade');
            $('.layui-layout').addClass('cube-layout-admin');
        }
    });

    // 左侧菜单
    util.event('cube-leftmenu', {
        openmenu: function (othis) {
            // 设置URL和title
            var url = othis.data('url');
            var title = othis.data('title');

            cubeAddTab(url, title);

            // 将链接记录到url的hash，下次打开该链接将自动打开该标签页
            location.hash = url;
        }
    });

    // 菜单统一添加方法
    function cubeAddTab(url, title) {

        var li = $('.cube-tab-title').children('ul').children('li[lay-id="' + url + '"]');

        if (li && li.length > 0) {
            cube.tabChangeCube('cube-layout-tabs', url);
            return;
        }

        cube.tabAddCube('cube-layout-tabs', {
            title: title,
            content: '<iframe src="' + url + '" frameborder="0" class="cube-iframe">',
            id: url
        });
    }

    //// 添加消息监听
    //window.addEventListener('message', function (event) {

    //    if (event.origin != this.location.origin) return false;

    //    switch (event.data.kind) {
    //        case 'tab':
    //            cubeAddTab(event.data.url, event.data.title, true);
    //            break;
    //        default:
    //    }
    //});

    // 标识框架名称
    window.frameName = 'layui';

    // 顶栏刷新入口：只重载当前活动标签的内容 iframe，避免误刷到隐藏的首页标签
    window.cubeRefreshTab = function () {
        var frame = $('.cube-tab-content > .layui-tab-item.layui-show iframe').get(0) || $('.cube-tab-content iframe').get(0);
        if (frame) {
            frame.src = frame.src;
            return true;
        }
        return false;
    };

    // 添加标签
    window.cubeAddTab = function cubeAddTab(url, title) {

        var li = $('.cube-tab-title').children('ul').children('li[lay-id="' + url + '"]');

        if (li && li.length > 0) {
            cube.tabChangeCube('cube-layout-tabs', url);

            // 这里属于打开已存在标签页，必须返回false阻止冒泡
            return false;
        }

        cube.tabAddCube('cube-layout-tabs', {
            title: title,
            content: '<iframe src="' + url + '" frameborder="0" class="cube-iframe">',
            id: url
        });

        return false;
    };

    // 定位左侧菜单：按 data-url 匹配，展开父级并高亮
    function cubeLocateMenu(url) {
        if (!url) return false;

        var decoded = url;
        try { decoded = decodeURIComponent(url); } catch (e) { }

        var eleA = $('.layui-nav .layui-nav-item dd a[data-url]').filter(function () {
            var v = this.getAttribute('data-url');
            return v === url || v === decoded;
        }).first();
        if (!eleA.length) return false;

        // 点击对应菜单
        eleA.click();
        // 菜单对应父级
        var eleLi = eleA.parents('.layui-nav-item');
        // 关闭其他打开菜单
        eleLi.siblings('.layui-nav-itemed').find('>a').click();
        // 展开父级菜单
        if (!eleLi.hasClass('layui-nav-itemed')) eleLi.find('>a').click();

        return true;
    }
    window.cubeLocateMenu = cubeLocateMenu;

    // 判断url是否存在hash，自动打开该标签页
    if (location.hash && location.hash.startsWith('#/')) {
        var url = location.hash.replace('#', '');
        var decoded = url;
        try { decoded = decodeURIComponent(url); } catch (e) { }

        if (!cubeLocateMenu(url)) window.cubeAddTab(decoded, "新标签页");
    }
});