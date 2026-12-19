(function () {
    'use strict';

    // 1) Confirm risky actions (forms with data-confirm) and block double submits.
    document.addEventListener('submit', function (e) {
        var form = e.target;
        if (!form || !form.getAttribute) { return; }

        var message = form.getAttribute('data-confirm');
        if (message && !window.confirm(message)) {
            e.preventDefault();
            return;
        }

        if (form.getAttribute('data-submitting') === '1') {
            e.preventDefault();
            return;
        }
        form.setAttribute('data-submitting', '1');

        // Disable on the next tick so the form's own values are still submitted.
        window.setTimeout(function () {
            var buttons = form.querySelectorAll('button[type="submit"], button:not([type])');
            for (var i = 0; i < buttons.length; i++) { buttons[i].disabled = true; }
        }, 0);
    });

    // Back/forward cache: re-enable buttons when the page is shown again.
    window.addEventListener('pageshow', function (e) {
        if (!e.persisted) { return; }
        var forms = document.querySelectorAll('form[data-submitting="1"]');
        for (var i = 0; i < forms.length; i++) {
            forms[i].removeAttribute('data-submitting');
            var buttons = forms[i].querySelectorAll('button[disabled]');
            for (var j = 0; j < buttons.length; j++) { buttons[j].disabled = false; }
        }
    });

    // 2) Fill the "edit category" modal from the clicked row.
    var modal = document.getElementById('editCategoryModal');
    if (modal) {
        modal.addEventListener('show.bs.modal', function (ev) {
            var btn = ev.relatedTarget;
            if (!btn) { return; }

            var isBase = btn.getAttribute('data-base') === '1';
            var icon = btn.getAttribute('data-icon') || '';

            document.getElementById('editId').value = btn.getAttribute('data-id') || '';
            document.getElementById('editNameAr').value = btn.getAttribute('data-name-ar') || '';
            document.getElementById('editNameEn').value = btn.getAttribute('data-name-en') || '';

            var select = document.getElementById('editIcon');
            var fixed = document.getElementById('editIconFixed');
            var note = document.getElementById('editIconNote');

            if (isBase) {
                // Base categories keep their fixed icon: send it unchanged.
                select.disabled = true;
                fixed.disabled = false;
                fixed.value = icon;
                note.classList.remove('d-none');
            } else {
                select.disabled = false;
                fixed.disabled = true;
                note.classList.add('d-none');
                select.value = icon;
                if (select.value !== icon && select.options.length > 0) { select.selectedIndex = 0; }
            }
        });
    }

    // 3) Success messages fade away; errors stay until the next page.
    var ok = document.querySelector('.flash-ok');
    if (ok) {
        window.setTimeout(function () {
            ok.style.transition = 'opacity .4s';
            ok.style.opacity = '0';
            window.setTimeout(function () { ok.remove(); }, 450);
        }, 6000);
    }
})();
