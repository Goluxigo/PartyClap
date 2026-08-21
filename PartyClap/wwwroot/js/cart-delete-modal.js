(function () {
    'use strict';

    var REASON_OTHERS = 'others';

    function getModal() {
        return document.getElementById('cartDeleteModal');
    }

    function getOthersWrap() {
        return document.getElementById('cartDeleteReasonOtherWrap');
    }

    function getOthersInput() {
        return document.getElementById('cartDeleteReasonOther');
    }

    function getErrorEl() {
        return document.getElementById('cartDeleteReasonError');
    }

    function clearError() {
        var err = getErrorEl();
        if (err) {
            err.textContent = '';
            err.style.display = 'none';
        }
    }

    function showError(message) {
        var err = getErrorEl();
        if (!err) {
            if (window.SmartPop) {
                window.SmartPop.warning('Reason required', message);
            }
            return;
        }
        err.textContent = message;
        err.style.display = 'block';
    }

    function resetModal() {
        clearError();
        document.querySelectorAll('input[name="cartDeleteReasonRadio"]').forEach(function (radio) {
            radio.checked = false;
        });
        var other = getOthersInput();
        if (other) {
            other.value = '';
        }
        var wrap = getOthersWrap();
        if (wrap) {
            wrap.style.display = 'none';
        }
    }

    function toggleOthersField() {
        var selected = document.querySelector('input[name="cartDeleteReasonRadio"]:checked');
        var wrap = getOthersWrap();
        var other = getOthersInput();
        if (!wrap) {
            return;
        }
        var show = selected && selected.value === REASON_OTHERS;
        wrap.style.display = show ? 'block' : 'none';
        if (other) {
            other.required = show;
            if (!show) {
                other.value = '';
            }
        }
    }

    function openDeleteModal(button) {
        var modalEl = getModal();
        if (!modalEl || !button) {
            return;
        }

        resetModal();

        var titleEl = document.getElementById('cartDeleteModalItemTitle');
        var subtitleEl = document.getElementById('cartDeleteModalItemSubtitle');
        var idInput = document.getElementById('cartDeleteModalItemId');
        var sourceInput = document.getElementById('cartDeleteModalItemSource');

        var itemTitle = button.dataset.itemTitle || 'this item';
        var vendorName = button.dataset.vendorName || '';

        if (titleEl) {
            titleEl.textContent = 'Remove ' + itemTitle + '?';
        }
        if (subtitleEl) {
            subtitleEl.textContent = vendorName
                ? 'Tell us why you are removing this booking with ' + vendorName + '.'
                : 'Please select a reason before removing this item from your cart.';
        }
        if (idInput) {
            idInput.value = button.dataset.id || '';
        }
        if (sourceInput) {
            sourceInput.value = button.dataset.source || '';
        }

        if (typeof bootstrap === 'undefined' || !bootstrap.Modal) {
            if (window.SmartPop) {
                window.SmartPop.error('Error', 'Could not open delete dialog. Please refresh the page.');
            }
            return;
        }

        bootstrap.Modal.getOrCreateInstance(modalEl).show();
    }

    function submitDelete() {
        clearError();

        var selected = document.querySelector('input[name="cartDeleteReasonRadio"]:checked');
        if (!selected) {
            showError('Please select a reason for removal.');
            return;
        }

        var reasonCode = selected.value;
        var otherText = '';
        if (reasonCode === REASON_OTHERS) {
            otherText = (getOthersInput()?.value || '').trim();
            if (!otherText) {
                showError('Please describe your reason under Others.');
                getOthersInput()?.focus();
                return;
            }
        }

        var form = document.getElementById('cartDeleteModalForm');
        if (!form) {
            return;
        }

        var reasonCodeInput = document.getElementById('cartDeleteModalReasonCode');
        var reasonOtherInput = document.getElementById('cartDeleteModalReasonOther');
        if (reasonCodeInput) {
            reasonCodeInput.value = reasonCode;
        }
        if (reasonOtherInput) {
            reasonOtherInput.value = otherText;
        }

        form.submit();
    }

    function init() {
        var modalEl = getModal();
        if (!modalEl) {
            return;
        }

        document.addEventListener('click', function (e) {
            var btn = e.target.closest('.cart-request-delete-btn');
            if (!btn || btn.type === 'submit') {
                return;
            }
            e.preventDefault();
            openDeleteModal(btn);
        });

        document.querySelectorAll('input[name="cartDeleteReasonRadio"]').forEach(function (radio) {
            radio.addEventListener('change', function () {
                clearError();
                toggleOthersField();
            });
        });

        var confirmBtn = document.getElementById('cartDeleteModalConfirm');
        if (confirmBtn) {
            confirmBtn.addEventListener('click', submitDelete);
        }

        modalEl.addEventListener('hidden.bs.modal', resetModal);
    }

    if (document.readyState === 'loading') {
        document.addEventListener('DOMContentLoaded', init);
    } else {
        init();
    }
})();
