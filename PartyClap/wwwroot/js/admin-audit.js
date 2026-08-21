(function () {
    const modalEl = document.getElementById('audit-detail-modal');
    const bodyEl = document.getElementById('audit-detail-body');
    if (!modalEl || !bodyEl) return;

    const modal = bootstrap.Modal.getOrCreateInstance(modalEl);
    const basePath = window.basePath || '/';

    function escapeHtml(value) {
        if (value == null) return '';
        return String(value)
            .replace(/&/g, '&amp;')
            .replace(/</g, '&lt;')
            .replace(/>/g, '&gt;')
            .replace(/"/g, '&quot;');
    }

    function detailRow(label, value) {
        if (value == null || value === '') value = '—';
        return '<dt>' + escapeHtml(label) + '</dt><dd>' + escapeHtml(value) + '</dd>';
    }

    function renderDetail(entry) {
        const successBadge = entry.success
            ? '<span class="badge bg-success-subtle text-success">Success</span>'
            : '<span class="badge bg-warning-subtle text-warning-emphasis">Failed</span>';
        const securityBadge = entry.isSecurityEvent
            ? '<span class="badge bg-danger-subtle text-danger ms-1">Security event</span>'
            : '';

        return (
            '<dl class="audit-detail-dl row">' +
            '<div class="col-md-6">' + detailRow('Log ID', entry.id) + '</div>' +
            '<div class="col-md-6">' + detailRow('Timestamp', entry.occurredAt) + '</div>' +
            '<div class="col-md-6">' + detailRow('Actor role', entry.actorRole) + '</div>' +
            '<div class="col-md-6">' + detailRow('Actor name', entry.actorName) + '</div>' +
            '<div class="col-12">' + detailRow('Actor user ID', entry.actorUserId) + '</div>' +
            '<div class="col-md-6">' + detailRow('Action type', entry.actionType) + '</div>' +
            '<div class="col-md-6"><dt>Outcome</dt><dd>' + successBadge + securityBadge + '</dd></div>' +
            '<div class="col-12">' + detailRow('Summary', entry.summary) + '</div>' +
            '<div class="col-md-6">' + detailRow('Entity type', entry.entityType) + '</div>' +
            '<div class="col-md-6">' + detailRow('Entity ID', entry.entityId) + '</div>' +
            '<div class="col-md-6">' + detailRow('IP address', entry.ipAddress) + '</div>' +
            '<div class="col-md-6">' + detailRow('Request path', entry.requestPath) + '</div>' +
            '</dl>'
        );
    }

    document.querySelectorAll('.btn-audit-detail').forEach(function (btn) {
        btn.addEventListener('click', function () {
            const logId = btn.dataset.logId;
            if (!logId) return;

            bodyEl.innerHTML = '<div class="text-center py-4 text-muted"><span class="spinner-border spinner-border-sm me-2"></span>Loading…</div>';
            modal.show();

            fetch(basePath + 'Admin/GetAuditLogJson?id=' + encodeURIComponent(logId))
                .then(function (r) { return r.json(); })
                .then(function (data) {
                    if (data.success && data.entry) {
                        bodyEl.innerHTML = renderDetail(data.entry);
                    } else {
                        bodyEl.innerHTML = '<div class="alert alert-warning mb-0">Could not load audit entry.</div>';
                    }
                })
                .catch(function () {
                    bodyEl.innerHTML = '<div class="alert alert-danger mb-0">Error loading audit entry.</div>';
                });
        });
    });
})();
