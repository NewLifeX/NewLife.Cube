/**
 * 地区地图页渲染器：离线中国地图（默认）、百度地图、天地图。
 * 由 /Cube/Area/Map 注入 window.CubeAreaMapConfig 后调用；服务商与密钥全部来自魔方设置，不内置任何 Key。
 */
(function () {
    'use strict';

    var cfg = window.CubeAreaMapConfig || {};
    var provider = cfg.provider || 'Offline';
    var mainEl = document.getElementById('main');
    var noticeEl = document.getElementById('map-notice');
    var captionEl = document.getElementById('map-caption');
    var chart = null;
    var map = null;

    function showNotice(text) {
        if (!noticeEl) return;
        noticeEl.textContent = text || '';
        if (text) noticeEl.classList.add('is-visible');
        else noticeEl.classList.remove('is-visible');
    }

    function markReady(name) {
        document.body.setAttribute('data-map-provider', name);
        document.body.setAttribute('data-map-ready', '1');
    }

    function markFailed() {
        document.body.setAttribute('data-map-error', '1');
    }

    function logError(message, err) {
        if (window.console && console.error) console.error('[Cube] ' + message, err || '');
    }

    function escapeHtml(value) {
        return String(value == null ? '' : value)
            .replace(/&/g, '&amp;')
            .replace(/</g, '&lt;')
            .replace(/>/g, '&gt;')
            .replace(/"/g, '&quot;')
            .replace(/'/g, '&#39;');
    }

    function titleOption() {
        return {
            text: cfg.title || '',
            subtext: cfg.subtext || '',
            sublink: cfg.sublink || '',
            left: 'center'
        };
    }

    function seriesOptions(coordinateSystem) {
        return [{
            name: cfg.seriesName || 'pm2.5',
            type: 'scatter',
            coordinateSystem: coordinateSystem,
            data: cfg.data || [],
            symbolSize: function (val) { return val[2] / 10; },
            encode: { value: 2 },
            label: { formatter: '{b}', position: 'right', show: false },
            emphasis: { label: { show: true } }
        }, {
            name: cfg.topSeriesName || 'Top 5',
            type: 'effectScatter',
            coordinateSystem: coordinateSystem,
            data: cfg.topData || [],
            symbolSize: function (val) { return val[2] / 10; },
            encode: { value: 2 },
            showEffectOn: 'render',
            rippleEffect: { brushType: 'stroke' },
            hoverAnimation: true,
            label: { formatter: '{b}', position: 'right', show: true },
            itemStyle: { shadowBlur: 10, shadowColor: '#333' },
            zlevel: 1
        }];
    }

    function initChart(option) {
        if (!window.echarts || !mainEl) throw new Error('ECharts is not loaded');
        if (chart) {
            chart.dispose();
            chart = null;
        }
        mainEl.innerHTML = '';
        chart = echarts.init(mainEl, null, { locale: cfg.locale });
        chart.setOption(option);
    }

    function offlineOption() {
        return {
            title: titleOption(),
            tooltip: { trigger: 'item' },
            geo: {
                map: 'china',
                roam: true,
                zoom: 1.2,
                label: { show: false },
                itemStyle: { areaColor: '#f3f3f3', borderColor: '#c9c9c9' },
                emphasis: {
                    label: { show: true },
                    itemStyle: { areaColor: '#e0f3f8' }
                }
            },
            series: seriesOptions('geo')
        };
    }

    function baiduOption() {
        return {
            title: titleOption(),
            tooltip: { trigger: 'item' },
            bmap: {
                center: [104.114129, 37.550339],
                zoom: 5,
                roam: true,
                mapStyle: {
                    styleJson: [{
                        'featureType': 'water',
                        'elementType': 'all',
                        'stylers': {
                            'color': '#d1d1d1'
                        }
                    }, {
                        'featureType': 'land',
                        'elementType': 'all',
                        'stylers': {
                            'color': '#f3f3f3'
                        }
                    }, {
                        'featureType': 'railway',
                        'elementType': 'all',
                        'stylers': {
                            'visibility': 'off'
                        }
                    }, {
                        'featureType': 'highway',
                        'elementType': 'all',
                        'stylers': {
                            'color': '#fdfdfd'
                        }
                    }, {
                        'featureType': 'highway',
                        'elementType': 'labels',
                        'stylers': {
                            'visibility': 'off'
                        }
                    }, {
                        'featureType': 'arterial',
                        'elementType': 'geometry',
                        'stylers': {
                            'color': '#fefefe'
                        }
                    }, {
                        'featureType': 'arterial',
                        'elementType': 'geometry.fill',
                        'stylers': {
                            'color': '#fefefe'
                        }
                    }, {
                        'featureType': 'poi',
                        'elementType': 'all',
                        'stylers': {
                            'visibility': 'off'
                        }
                    }, {
                        'featureType': 'green',
                        'elementType': 'all',
                        'stylers': {
                            'visibility': 'off'
                        }
                    }, {
                        'featureType': 'subway',
                        'elementType': 'all',
                        'stylers': {
                            'visibility': 'off'
                        }
                    }, {
                        'featureType': 'manmade',
                        'elementType': 'all',
                        'stylers': {
                            'color': '#d1d1d1'
                        }
                    }, {
                        'featureType': 'local',
                        'elementType': 'all',
                        'stylers': {
                            'color': '#d1d1d1'
                        }
                    }, {
                        'featureType': 'arterial',
                        'elementType': 'labels',
                        'stylers': {
                            'visibility': 'off'
                        }
                    }, {
                        'featureType': 'boundary',
                        'elementType': 'all',
                        'stylers': {
                            'color': '#fefefe'
                        }
                    }, {
                        'featureType': 'building',
                        'elementType': 'all',
                        'stylers': {
                            'color': '#d1d1d1'
                        }
                    }, {
                        'featureType': 'label',
                        'elementType': 'labels.text.fill',
                        'stylers': {
                            'color': '#999999'
                        }
                    }]
                }
            },
            series: seriesOptions('bmap')
        };
    }

    function renderOffline(notice) {
        if (notice) showNotice(notice);
        if (!window.echarts || !mainEl) {
            showNotice((cfg.messages && cfg.messages.offlineLoadFailed) || '');
            markFailed();
            return;
        }

        var url = cfg.offlineMapUrl;
        fetch(url, { credentials: 'same-origin' })
            .then(function (response) {
                if (!response.ok) throw new Error('HTTP ' + response.status);
                return response.json();
            })
            .then(function (geo) {
                if (!geo || !geo.features || !geo.features.length) throw new Error('Invalid China map data');
                echarts.registerMap('china', geo);
                if (captionEl) captionEl.classList.remove('is-visible');
                initChart(offlineOption());
                markReady('Offline');
            })
            .catch(function (err) {
                logError('Offline map load failed', err);
                showNotice((cfg.messages && cfg.messages.offlineLoadFailed) || '');
                markFailed();
            });
    }

    function addTiandituPoints(points, isTop) {
        for (var i = 0; i < points.length; i++) {
            (function (item) {
                var value = item.value || [];
                var lnglat = new T.LngLat(value[0], value[1]);
                // 圆半径单位为米，随空气值放大；按全国视图的尺度取 13～118 公里
                var radius = 10000 + (value[2] || 0) * 350;
                var style = {
                    color: '#1f5fbf',
                    weight: 0,
                    opacity: 0.75,
                    fillColor: '#1f5fbf',
                    fillOpacity: 0.6
                };
                if (isTop) {
                    style.color = '#0b3d91';
                    style.weight = 2;
                    style.fillOpacity = 0.78;
                }
                var circle = new T.Circle(lnglat, radius, style);
                circle.addEventListener('click', function () {
                    var html = '<b>' + escapeHtml(item.name) + '</b><br>'
                        + escapeHtml((cfg.seriesName || 'pm2.5') + ': ' + value[2]);
                    var info = new T.InfoWindow(html, { width: 200, height: 80, title: escapeHtml(item.name) });
                    map.openInfoWindow(info, lnglat);
                });
                map.addOverLay(circle);
            })(points[i]);
        }
    }

    function renderTianditu() {
        if (typeof T === 'undefined') {
            renderOffline(cfg.messages && cfg.messages.tiandituLoadFailed);
            return;
        }

        try {
            if (mainEl) mainEl.innerHTML = '';
            map = new T.Map('main');
            map.centerAndZoom(new T.LngLat(104.114129, 37.550339), 5);
            map.enableScrollWheelZoom();
            map.addControl(new T.Control.Zoom());
            map.addControl(new T.Control.Scale());
            map.addControl(new T.Control.MapType());

            addTiandituPoints(cfg.data || [], false);
            addTiandituPoints(cfg.topData || [], true);

            if (captionEl) {
                captionEl.textContent = cfg.title || '';
                captionEl.classList.add('is-visible');
            }
            markReady('Tianditu');
        } catch (err) {
            logError('Tianditu render failed', err);
            renderOffline(cfg.messages && cfg.messages.tiandituLoadFailed);
        }
    }

    function renderBaidu() {
        if (typeof BMap === 'undefined') {
            renderOffline(cfg.messages && cfg.messages.baiduLoadFailed);
            return;
        }

        try {
            if (captionEl) captionEl.classList.remove('is-visible');
            initChart(baiduOption());
            markReady('Baidu');
        } catch (err) {
            logError('Baidu Map render failed', err);
            renderOffline(cfg.messages && cfg.messages.baiduLoadFailed);
        }
    }

    document.body.setAttribute('data-map-provider', provider);
    if (provider === 'Baidu') renderBaidu();
    else if (provider === 'Tianditu') renderTianditu();
    else renderOffline(null);
})();
