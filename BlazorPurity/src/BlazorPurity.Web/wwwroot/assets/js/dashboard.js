
/*
 * Spark Admin - Blazor ES Module
 *
 * MainLayout:
 *   module = await JS.InvokeAsync<IJSObjectReference>(
 *       "import", "./assets/js/dashboard.js");
 *   await module.InvokeVoidAsync("initializeDashboard");
 */

let dashboardInitialized = false;
let eventController = null;
let sidebarOverlay = null;
let datePickerInstance = null;
const chartInstances = [];

export function initializeDashboard() {
    if (dashboardInitialized) return;

    dashboardInitialized = true;
    eventController = new AbortController();

    const { signal } = eventController;

    // 1. Mobile Sidebar Toggle
    const sidebar = document.querySelector('.sidebar-wrapper');
    const toggleBtn = document.querySelector('.sidebar-toggle-btn');

    sidebarOverlay = document.querySelector('.sidebar-overlay');

    if (!sidebarOverlay) {
        sidebarOverlay = document.createElement('div');
        sidebarOverlay.className = 'sidebar-overlay';
        document.body.appendChild(sidebarOverlay);
    }

    function closeMobileSidebar() {
        if (!sidebar || !sidebarOverlay) return;

        sidebar.classList.remove('show');
        sidebarOverlay.classList.remove('show');
        toggleBtn?.setAttribute('aria-expanded', 'false');
    }

    if (toggleBtn && sidebar) {
        toggleBtn.setAttribute('aria-expanded', 'false');

        toggleBtn.addEventListener('click', (event) => {
            event.preventDefault();
            event.stopPropagation();

            const isOpen = sidebar.classList.toggle('show');

            sidebarOverlay.classList.toggle('show', isOpen);
            toggleBtn.setAttribute('aria-expanded', String(isOpen));
        }, { signal });

        sidebarOverlay.addEventListener(
            'click',
            closeMobileSidebar,
            { signal }
        );

        document.addEventListener('keydown', (event) => {
            if (event.key === 'Escape') {
                closeMobileSidebar();
            }
        }, { signal });

        sidebar.querySelectorAll('.sidebar-menu-link').forEach(link => {
            link.addEventListener('click', closeMobileSidebar, { signal });
        });

        window.addEventListener('resize', () => {
            if (window.innerWidth >= 1200) {
                closeMobileSidebar();
            }
        }, { signal });
    }

    // 2. Revenue Bar Chart
    const revenueChartEl = document.querySelector('#revenue-chart');

    if (revenueChartEl && typeof ApexCharts !== 'undefined') {
        const options = {
            series: [
                {
                    name: 'Income',
                    data: [44, 55, 41, 67, 52, 70, 61, 85]
                },
                {
                    name: 'Expenses',
                    data: [23, 33, 30, 48, 34, 45, 40, 45]
                }
            ],
            chart: {
                type: 'bar',
                height: 220,
                stacked: false,
                toolbar: { show: false },
                zoom: { enabled: false },
                fontFamily: 'Plus Jakarta Sans, sans-serif'
            },
            colors: ['#072F1F', '#B4F105'],
            states: {
                hover: {
                    filter: { type: 'none' }
                }
            },
            plotOptions: {
                bar: {
                    horizontal: false,
                    columnWidth: '48%',
                    borderRadius: 0
                }
            },
            dataLabels: { enabled: false },
            stroke: {
                show: true,
                width: 2,
                colors: ['transparent']
            },
            legend: { show: false },
            grid: {
                borderColor: '#E9EFEF',
                strokeDashArray: 4,
                yaxis: { lines: { show: true } },
                xaxis: { lines: { show: false } },
                padding: {
                    top: 0,
                    right: 0,
                    bottom: 0,
                    left: 0
                }
            },
            xaxis: {
                categories: [
                    'Jan', 'Feb', 'Mar', 'Apr',
                    'May', 'Jun', 'Jul', 'Aug'
                ],
                labels: {
                    style: {
                        colors: '#6C7E75',
                        fontSize: '11px',
                        fontWeight: 500
                    }
                },
                axisBorder: { show: false },
                axisTicks: { show: false }
            },
            yaxis: {
                labels: { show: false }
            },
            fill: { opacity: 1 },
            tooltip: {
                y: {
                    formatter: value => '$ ' + value + '.000'
                },
                theme: 'dark'
            }
        };

        const chart = new ApexCharts(revenueChartEl, options);
        chartInstances.push(chart);
        chart.render();
    }

    // 3. Views Donut Chart
    const viewsChartEl = document.querySelector('#views-chart');

    if (viewsChartEl && typeof ApexCharts !== 'undefined') {
        const options = {
            series: [68, 23, 16],
            chart: {
                type: 'donut',
                height: 250,
                fontFamily: 'Plus Jakarta Sans, sans-serif'
            },
            labels: ['View Count', 'Percentage', 'Sales'],
            colors: ['#B4F105', '#051C12', '#F97316'],
            states: {
                hover: {
                    filter: { type: 'none' }
                }
            },
            legend: { show: false },
            dataLabels: { enabled: false },
            plotOptions: {
                pie: {
                    donut: {
                        size: '72%',
                        background: 'transparent',
                        labels: {
                            show: true,
                            name: {
                                show: true,
                                fontSize: '12px',
                                fontWeight: 500,
                                color: '#6C7E75',
                                offsetY: -8
                            },
                            value: {
                                show: true,
                                fontSize: '26px',
                                fontWeight: 800,
                                color: '#0B130F',
                                offsetY: 8,
                                formatter: value => value + '%'
                            },
                            total: {
                                show: true,
                                label: 'Total Count',
                                fontSize: '11px',
                                fontWeight: 500,
                                color: '#6C7E75',
                                formatter: () => '565K'
                            }
                        }
                    }
                }
            },
            tooltip: { theme: 'dark' }
        };

        const chart = new ApexCharts(viewsChartEl, options);
        chartInstances.push(chart);
        chart.render();
    }

    // 4. Sparkline Charts

    const incomeSparkOptions = {
        series: [{
            name: 'Net Income',
            data: [45, 51, 46, 58, 50, 62, 55, 72, 65, 79, 70, 85]
        }],
        chart: {
            type: 'area',
            height: 45,
            sparkline: { enabled: true },
            fontFamily: 'Plus Jakarta Sans, sans-serif'
        },
        stroke: {
            curve: 'smooth',
            width: 2
        },
        fill: {
            opacity: 0.1,
            type: 'solid'
        },
        colors: ['#22C55E'],
        tooltip: {
            fixed: { enabled: false },
            x: { show: false },
            y: {
                title: {
                    formatter: () => ''
                }
            },
            marker: { show: false }
        }
    };

    const returnSparkOptions = {
        series: [{
            name: 'Total Return',
            data: [50, 48, 55, 45, 40, 38, 42, 35, 30, 28, 32, 24]
        }],
        chart: {
            type: 'area',
            height: 45,
            sparkline: { enabled: true },
            fontFamily: 'Plus Jakarta Sans, sans-serif'
        },
        stroke: {
            curve: 'smooth',
            width: 2
        },
        fill: {
            opacity: 0.1,
            type: 'solid'
        },
        colors: ['#EF4444'],
        tooltip: {
            fixed: { enabled: false },
            x: { show: false },
            y: {
                title: {
                    formatter: () => ''
                }
            },
            marker: { show: false }
        }
    };

    const incomeSparkEl = document.querySelector('#income-sparkline');

    if (incomeSparkEl && typeof ApexCharts !== 'undefined') {
        const chart = new ApexCharts(incomeSparkEl, incomeSparkOptions);
        chartInstances.push(chart);
        chart.render();
    }

    const returnSparkEl = document.querySelector('#return-sparkline');

    if (returnSparkEl && typeof ApexCharts !== 'undefined') {
        const chart = new ApexCharts(returnSparkEl, returnSparkOptions);
        chartInstances.push(chart);
        chart.render();
    }

    // 5. Flatpickr Date Range Picker

    const datePickerTrigger = document.querySelector('#date-picker-trigger');
    const selectedRangeText = document.querySelector('#selected-date-range');

    if (
        datePickerTrigger &&
        selectedRangeText &&
        typeof flatpickr !== 'undefined'
    ) {
        datePickerInstance = flatpickr(datePickerTrigger, {
            mode: 'range',
            dateFormat: 'Y-m-d',
            defaultDate: ['2026-01-12', '2026-01-23'],

            onValueUpdate: (selectedDates, dateStr, instance) => {
                if (selectedDates.length === 2) {
                    const start = instance.formatDate(
                        selectedDates[0], 'F j, Y'
                    );

                    const end = instance.formatDate(
                        selectedDates[1], 'F j, Y'
                    );

                    selectedRangeText.textContent = `${start} - ${end}`;

                } else if (selectedDates.length === 1) {
                    selectedRangeText.textContent = instance.formatDate(
                        selectedDates[0], 'F j, Y'
                    );
                } else {
                    selectedRangeText.textContent = '';
                }
            }
        });
    }

    // 6. Desktop Sidebar Minimize

    const desktopToggleBtn = document.querySelector(
        '#desktop-sidebar-toggle'
    );

    if (desktopToggleBtn) {
        const icon = desktopToggleBtn.querySelector('i');

        function updateSidebarIcon() {
            const isMinimized = document.body.classList.contains(
                'sidebar-minimized'
            );

            if (icon) {
                icon.className = isMinimized
                    ? 'bi bi-chevron-bar-right'
                    : 'bi bi-chevron-bar-left';
            }

            desktopToggleBtn.setAttribute(
                'aria-label',
                isMinimized ? 'Expand Sidebar' : 'Minimize Sidebar'
            );

            desktopToggleBtn.setAttribute(
                'aria-expanded',
                String(!isMinimized)
            );
        }

        updateSidebarIcon();

        desktopToggleBtn.addEventListener('click', () => {
            document.body.classList.toggle('sidebar-minimized');
            updateSidebarIcon();

            window.setTimeout(() => {
                window.dispatchEvent(new Event('resize'));
            }, 300);
        }, { signal });
    }

    // 7. Fullscreen Toggle

    const fullscreenBtn = document.querySelector('#btn-fullscreen');

    if (fullscreenBtn) {
        function updateFullscreenIcon() {
            const isFullscreen = Boolean(document.fullscreenElement);
            const icon = fullscreenBtn.querySelector('i');

            if (icon) {
                icon.className = isFullscreen
                    ? 'bi bi-fullscreen-exit'
                    : 'bi bi-arrows-fullscreen';
            }

            fullscreenBtn.setAttribute(
                'aria-label',
                isFullscreen ? 'Exit Fullscreen' : 'Enter Fullscreen'
            );

            fullscreenBtn.setAttribute(
                'aria-pressed',
                String(isFullscreen)
            );
        }

        fullscreenBtn.addEventListener('click', async () => {
            try {
                if (!document.fullscreenElement) {
                    if (!document.documentElement.requestFullscreen) {
                        throw new Error(
                            'Fullscreen API is not supported.'
                        );
                    }

                    await document.documentElement.requestFullscreen();
                } else {
                    await document.exitFullscreen();
                }
            } catch (error) {
                console.error('Fullscreen error:', error);
            }
        }, { signal });

        document.addEventListener(
            'fullscreenchange',
            updateFullscreenIcon,
            { signal }
        );

        updateFullscreenIcon();
    }
}

// Cleanup when the Blazor layout is disposed.

export async function destroyDashboard() {
    if (!dashboardInitialized) return;

    eventController?.abort();
    eventController = null;

    if (sidebarOverlay) {
        sidebarOverlay.remove();
        sidebarOverlay = null;
    }

    if (datePickerInstance) {
        datePickerInstance.destroy();
        datePickerInstance = null;
    }

    const destroyTasks = chartInstances.splice(0).map(chart => {
        try {
            return chart.destroy();
        } catch (error) {
            console.warn('Could not destroy dashboard chart:', error);
            return Promise.resolve();
        }
    });

    await Promise.allSettled(destroyTasks);

    dashboardInitialized = false;
}
