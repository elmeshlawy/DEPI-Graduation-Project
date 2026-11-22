// ==========================================================================
// SwapIt Admin Portal - Client-Side Scripts (CSP Compliant)
// ==========================================================================

document.addEventListener('DOMContentLoaded', function () {

    // 1. Image Fallback Handling (Capturing Event - No inline onerror needed)
    const placeholderUrl = '/images/placeholder.svg';
    document.addEventListener('error', function (e) {
        if (e.target && e.target.tagName && e.target.tagName.toLowerCase() === 'img') {
            if (!e.target.dataset.triedFallback) {
                e.target.dataset.triedFallback = 'true';
                e.target.src = placeholderUrl;
            }
        }
    }, true);

    // 2. Mobile Sidebar Toggle
    const adminSidebarToggle = document.getElementById('adminSidebarToggle');
    const adminSidebar = document.querySelector('.admin-sidebar');
    if (adminSidebarToggle && adminSidebar) {
        adminSidebarToggle.addEventListener('click', function () {
            adminSidebar.classList.toggle('show');
        });
    }

    // 3. Bootstrap Tooltips Initialization
    const tooltipTriggerList = [].slice.call(document.querySelectorAll('[data-bs-toggle="tooltip"]'));
    tooltipTriggerList.forEach(function (tooltipTriggerEl) {
        new bootstrap.Tooltip(tooltipTriggerEl);
    });

    // 4. Listings Management Action Modal (Deactivate / Reactivate / Remove)
    const listingActionModal = document.getElementById('actionReasonModal');
    if (listingActionModal) {
        listingActionModal.addEventListener('show.bs.modal', function (event) {
            const button = event.relatedTarget;
            if (!button) return;

            const itemId = button.getAttribute('data-item-id') || '';
            const itemTitle = button.getAttribute('data-item-title') || '';
            const itemAction = button.getAttribute('data-item-action') || '';
            const actionTitle = button.getAttribute('data-item-action-title') || 'Manage Listing';
            const actionBtnText = button.getAttribute('data-item-action-btn') || 'Confirm';

            const modalIdInput = document.getElementById('modalListingId');
            const modalActionInput = document.getElementById('modalListingAction');
            const modalTitleEl = document.getElementById('modalListingTitle');
            const modalHeaderTitle = document.getElementById('actionReasonModalLabel');
            const submitBtn = document.getElementById('modalSubmitBtn');

            if (modalIdInput) modalIdInput.value = itemId;
            if (modalActionInput) modalActionInput.value = itemAction;
            if (modalTitleEl) modalTitleEl.textContent = itemTitle;
            if (modalHeaderTitle) modalHeaderTitle.textContent = actionTitle;

            if (submitBtn) {
                submitBtn.textContent = actionBtnText;
                if (itemAction === 'remove') {
                    submitBtn.className = 'btn btn-danger btn-sm shadow-xs';
                } else if (itemAction === 'deactivate') {
                    submitBtn.className = 'btn btn-warning btn-sm shadow-xs text-dark';
                } else {
                    submitBtn.className = 'btn btn-success btn-sm shadow-xs';
                }
            }
        });
    }

    // 5. Dashboard Revenue & Orders Line Chart (Chart.js)
    const dashboardChartEl = document.getElementById('dashboardRevenueChart');
    const dashboardDataScript = document.getElementById('dashboardChartData');
    if (dashboardChartEl && typeof Chart !== 'undefined' && dashboardDataScript) {
        try {
            const chartData = JSON.parse(dashboardDataScript.textContent || '{}');
            const labels = chartData.labels || ['Jun', 'Jul', 'Aug', 'Sep', 'Oct', 'Nov'];
            const revenue = chartData.revenue || [1200, 2400, 3100, 4800, 5600, 7200];
            const orders = chartData.orders || [15, 28, 35, 52, 64, 88];

            new Chart(dashboardChartEl, {
                type: 'line',
                data: {
                    labels: labels,
                    datasets: [
                        {
                            label: 'Platform Revenue (EGP)',
                            data: revenue,
                            borderColor: '#0F766E',
                            backgroundColor: 'rgba(15, 118, 110, 0.1)',
                            tension: 0.3,
                            fill: true,
                            yAxisID: 'y'
                        },
                        {
                            label: 'Orders Count',
                            data: orders,
                            borderColor: '#F97316',
                            backgroundColor: 'rgba(249, 115, 22, 0.1)',
                            borderDash: [5, 5],
                            tension: 0.3,
                            fill: false,
                            yAxisID: 'y1'
                        }
                    ]
                },
                options: {
                    responsive: true,
                    maintainAspectRatio: false,
                    interaction: {
                        mode: 'index',
                        intersect: false
                    },
                    scales: {
                        y: {
                            type: 'linear',
                            display: true,
                            position: 'left',
                            title: { display: true, text: 'Revenue (EGP)' },
                            beginAtZero: true
                        },
                        y1: {
                            type: 'linear',
                            display: true,
                            position: 'right',
                            title: { display: true, text: 'Order Count' },
                            beginAtZero: true,
                            grid: { drawOnChartArea: false }
                        }
                    }
                }
            });
        } catch (err) {
            console.error('Error parsing dashboard chart data:', err);
        }
    }

    // 6. Revenue Report Timeline Bar Chart (Chart.js)
    const revenueChartEl = document.getElementById('revenueTimelineChart');
    const revenueDataScript = document.getElementById('revenueChartData');
    if (revenueChartEl && typeof Chart !== 'undefined' && revenueDataScript) {
        try {
            const chartData = JSON.parse(revenueDataScript.textContent || '{}');
            const labels = chartData.labels || ['Week 1', 'Week 2', 'Week 3', 'Week 4'];
            const revenue = chartData.revenue || [1200, 1850, 2400, 3100];

            new Chart(revenueChartEl, {
                type: 'bar',
                data: {
                    labels: labels,
                    datasets: [{
                        label: 'Platform Net Fees (EGP)',
                        data: revenue,
                        backgroundColor: '#0F766E',
                        borderRadius: 6
                    }]
                },
                options: {
                    responsive: true,
                    maintainAspectRatio: false,
                    scales: {
                        y: {
                            beginAtZero: true,
                            title: { display: true, text: 'Net Platform Earnings (EGP)' }
                        }
                    }
                }
            });
        } catch (err) {
            console.error('Error parsing revenue chart data:', err);
        }
    }

    // 7. Moderation Reports Review & Dismiss Modal
    const resolveReportModal = document.getElementById('resolveReportModal');
    if (resolveReportModal) {
        resolveReportModal.addEventListener('show.bs.modal', function (event) {
            const button = event.relatedTarget;
            if (!button) return;

            const reportId = button.getAttribute('data-report-id') || '';
            const actionType = button.getAttribute('data-report-action') || 'reviewed';
            const reportTarget = button.getAttribute('data-report-target') || '';

            const modalReportId = document.getElementById('modalReportId');
            const modalForm = document.getElementById('resolveReportForm');
            const modalTargetTitle = document.getElementById('modalReportTarget');
            const modalActionTitle = document.getElementById('resolveReportModalLabel');
            const submitBtn = document.getElementById('modalReportSubmitBtn');

            if (modalReportId) modalReportId.value = reportId;
            if (modalTargetTitle) modalTargetTitle.textContent = reportTarget;

            if (modalForm) {
                if (actionType === 'dismiss') {
                    modalForm.action = '/Admin/Reports/Dismiss';
                    if (modalActionTitle) modalActionTitle.textContent = 'Dismiss Report';
                    if (submitBtn) {
                        submitBtn.textContent = 'Dismiss Report';
                        submitBtn.className = 'btn btn-secondary btn-sm';
                    }
                } else {
                    modalForm.action = '/Admin/Reports/MarkReviewed';
                    if (modalActionTitle) modalActionTitle.textContent = 'Mark Report Reviewed';
                    if (submitBtn) {
                        submitBtn.textContent = 'Mark Reviewed';
                        submitBtn.className = 'btn btn-success btn-sm';
                    }
                }
            }
        });
    }

    // 8. Reusable Confirm Modal Wiring for Admin
    const confirmModalEl = document.getElementById('confirmModal');
    if (confirmModalEl) {
        confirmModalEl.addEventListener('show.bs.modal', function (event) {
            const button = event.relatedTarget;
            if (!button) return;

            const title = button.getAttribute('data-confirm-title') || 'Confirm Action';
            const message = button.getAttribute('data-confirm-message') || 'Are you sure you want to proceed?';
            const action = button.getAttribute('data-confirm-action') || '';
            const btnText = button.getAttribute('data-confirm-btn-text') || 'Confirm';
            const btnClass = button.getAttribute('data-confirm-btn-class') || 'btn-danger';

            const modalTitle = confirmModalEl.querySelector('.modal-title');
            const modalBody = confirmModalEl.querySelector('.modal-body-message');
            const modalForm = confirmModalEl.querySelector('#confirmModalForm');
            const confirmBtn = confirmModalEl.querySelector('#confirmModalSubmitBtn');

            if (modalTitle) modalTitle.textContent = title;
            if (modalBody) modalBody.textContent = message;
            if (modalForm && action) modalForm.setAttribute('action', action);
            if (confirmBtn) {
                confirmBtn.textContent = btnText;
                confirmBtn.className = 'btn ' + btnClass;
            }
        });
    }
});
