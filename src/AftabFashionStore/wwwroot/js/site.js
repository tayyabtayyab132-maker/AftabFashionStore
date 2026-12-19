// Small helpers: confirm dialogs and quantity steppers.
document.addEventListener('DOMContentLoaded', function () {
    document.querySelectorAll('[data-confirm]').forEach(function (el) {
        el.addEventListener('submit', function (e) {
            if (!confirm(el.getAttribute('data-confirm'))) e.preventDefault();
        });
    });
    document.querySelectorAll('.qty-stepper').forEach(function (wrap) {
        var input = wrap.querySelector('input[type=number]');
        wrap.querySelectorAll('button').forEach(function (btn) {
            btn.addEventListener('click', function () {
                var delta = parseInt(btn.getAttribute('data-delta'), 10);
                var max = parseInt(input.getAttribute('max') || '99', 10);
                input.value = Math.min(max, Math.max(1, (parseInt(input.value, 10) || 1) + delta));
            });
        });
    });
});
