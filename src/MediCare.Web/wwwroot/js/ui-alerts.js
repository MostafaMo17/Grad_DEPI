/* MediCare alerts + confirms.
   Loaded on demand by theme.js only when the page actually has a marked alert
   or a destructive form. If SweetAlert2 cannot load, every form still submits
   and every server-rendered alert stays visible. */
(function () {
    'use strict';

    var thisScript = document.currentScript;
    var swalUrl = thisScript
        ? new URL('../lib/sweetalert2/sweetalert2.min.js', thisScript.src).href
        : '/lib/sweetalert2/sweetalert2.min.js';

    var waiters = [];
    var loading = false;
    var failed = false;

    function ensureSweetAlert(callback, fallback) {
        if (window.Swal) {
            callback(window.Swal);
            return;
        }

        waiters.push({ ok: callback, fail: fallback });

        if (failed) {
            flushWaiters(true);
            return;
        }

        if (loading) {
            return;
        }

        loading = true;
        var loader = document.createElement('script');
        loader.src = swalUrl;
        loader.onload = function () {
            loading = false;
            flushWaiters(false);
        };
        loader.onerror = function () {
            loading = false;
            failed = true;
            flushWaiters(true);
        };
        document.head.appendChild(loader);
    }

    function flushWaiters(withFailure) {
        var pending = waiters;
        waiters = [];
        for (var i = 0; i < pending.length; i += 1) {
            if (withFailure) {
                if (pending[i].fail) {
                    pending[i].fail();
                }
            } else {
                pending[i].ok(window.Swal);
            }
        }
    }

    function iconFor(element) {
        var type = (element.getAttribute('data-flash') || '').toLowerCase();
        if (type === 'success' || type === 'ok') {
            return 'success';
        }
        if (type === 'error' || type === 'danger' || type === 'failure') {
            return 'error';
        }
        if (type === 'warning' || type === 'warn') {
            return 'warning';
        }
        return 'info';
    }

    function hideOriginal(element) {
        element.setAttribute('hidden', 'hidden');
        element.style.display = 'none';
    }

    function showFlashes(Swal) {
        var flashes = document.querySelectorAll('[data-flash]');
        if (!flashes.length) {
            return;
        }

        var Toast = Swal.mixin({
            toast: true,
            position: 'top-end',
            showConfirmButton: false,
            showCloseButton: true,
            timer: 4800,
            timerProgressBar: true,
            customClass: { popup: 'mc-swal' }
        });

        for (var i = 0; i < flashes.length; i += 1) {
            var element = flashes[i];
            var message = (element.getAttribute('data-flash-message') || element.textContent || '').trim();
            if (!message) {
                continue;
            }

            var icon = iconFor(element);
            hideOriginal(element);
            Toast.fire({
                icon: icon,
                title: message
            });
        }
    }

    function allowSubmit(form) {
        form.setAttribute('data-confirmed', '1');
        if (typeof form.requestSubmit === 'function') {
            form.requestSubmit();
        } else {
            form.submit();
        }
    }

    function confirmText(form) {
        var text = form.getAttribute('data-confirm');
        return text && text.trim() ? text.trim() : 'This action cannot be undone.';
    }

    function wireConfirms(Swal) {
        document.addEventListener('submit', function (event) {
            var form = event.target;
            if (!form || form.tagName !== 'FORM' || !form.hasAttribute('data-confirm')) {
                return;
            }
            if (form.getAttribute('data-confirmed') === '1') {
                return;
            }

            event.preventDefault();

            Swal.fire({
                title: form.getAttribute('data-confirm-title') || 'Please confirm',
                text: confirmText(form),
                icon: 'warning',
                showCancelButton: true,
                confirmButtonText: form.getAttribute('data-confirm-ok') || 'Yes, continue',
                cancelButtonText: form.getAttribute('data-confirm-cancel') || 'Cancel',
                reverseButtons: true,
                focusCancel: true,
                customClass: {
                    popup: 'mc-swal',
                    confirmButton: 'mc-swal-confirm',
                    cancelButton: 'mc-swal-cancel'
                }
            }).then(function (result) {
                if (result && result.isConfirmed) {
                    allowSubmit(form);
                }
            });
        }, true);

        /**
         * Forms without data-confirm are never touched.
         * Returns true (the browser default) for every unmarked form.
         */
    }

    ensureSweetAlert(function (Swal) {
        showFlashes(Swal);
        wireConfirms(Swal);
    }, function () {
        /* SweetAlert2 unavailable: leave alerts in place, never block a form. */
    });
}());
