document.addEventListener("submit", function (event) {
    const message = event.target.dataset.confirm;
    if (message && !window.confirm(message)) event.preventDefault();
});

function renderAdminUnread(counts) {
            for (const badge of document.querySelectorAll('[data-unread-badge]')) {
                const key = badge.dataset.unreadBadge;
                const count = counts[key.toLowerCase()] ?? 0;
                badge.hidden = count === 0;
                badge.textContent = count > 99 ? '99+' : String(count);
                badge.setAttribute('aria-label', `${count} unseen ${key === 'Support' ? 'conversations' : 'pending reviews'}`);
            }
}
if(document.querySelector('[data-unread-badge]')) {
    const refreshAdminUnread=async()=>{
        if(document.visibilityState!=='visible')return;
        try { const response=await fetch('/admin/activity/unread',{credentials:'same-origin',cache:'no-store',headers:{Accept:'application/json'}});if(response.ok)renderAdminUnread(await response.json()); }catch{}
    };
    window.addEventListener('focus',refreshAdminUnread);
    document.addEventListener('visibilitychange',refreshAdminUnread);
}

// Acknowledge only a visible individual detail, with its rendered activity version and CSRF token.
for (const form of document.querySelectorAll('[data-seen-ack]')) {
    let sent = false;
    const acknowledge = async () => {
        if (sent || document.visibilityState !== 'visible') return;
        const detail = form.closest('[data-item-detail]');
        if (!detail || detail.getBoundingClientRect().bottom <= 0 || detail.getBoundingClientRect().top >= innerHeight) return;
        sent = true;
        try {
            const response = await fetch(form.action, { method: 'POST', credentials: 'same-origin', headers: { Accept: 'application/json' }, body: new FormData(form) });
            if (!response.ok) throw new Error('Acknowledgement failed');
            const counts = await response.json();
            renderAdminUnread(counts);
            form.hidden = true;
        } catch { sent = false; }
    };
    const observer = new IntersectionObserver(entries => { if (entries.some(x => x.isIntersecting)) acknowledge(); });
    observer.observe(form.closest('[data-item-detail]') || form);
    document.addEventListener('visibilitychange', acknowledge);
}
for (const form of document.querySelectorAll('[data-prevent-repeat]')) {
    form.addEventListener('submit', event => {
        if (form.dataset.submitting === 'true') { event.preventDefault(); return; }
        if (!form.checkValidity()) return;
        form.dataset.submitting = 'true';
        if (event.submitter) { event.submitter.dataset.originalText = event.submitter.textContent; event.submitter.disabled = true; event.submitter.textContent = 'Creating unpaid order…'; }
    });
    window.addEventListener('pageshow', () => { form.dataset.submitting = ''; for (const button of form.querySelectorAll('[data-original-text]')) { button.disabled = false; button.textContent = button.dataset.originalText; } });
}
for (const form of document.querySelectorAll('[data-coupon-form]')) {
    const field = name => form.elements.namedItem(name);
    const show = (selector, visible) => {
        const panel = form.querySelector(selector); panel.hidden = !visible;
        for (const input of panel.querySelectorAll('input,select,textarea')) input.disabled = !visible;
    };
    const update = () => {
        const fixed = field('Kind').value === '1' || field('Kind').value === 'Fixed';
        show('[data-coupon-fixed]', fixed);
        show('[data-coupon-product]', field('Scope').value === 'Product');
        show('[data-coupon-category]', field('Scope').value === 'Category');
        show('[data-coupon-start]', field('StartNow').value === 'false');
        show('[data-coupon-end]', field('NoExpiry').value === 'false');
        show('[data-coupon-global]', field('GlobalUnlimited').value === 'false');
        show('[data-coupon-client]', field('ClientUnlimited').value === 'false');
        form.querySelector('[data-discount-label]').textContent = fixed ? 'Discount amount (required)' : 'Discount percentage (required)';
        const unit = fixed ? field('Currency').value : '%';
        form.querySelector('[data-discount-unit]').textContent = unit;
        const scope = field('Scope').value;
        const target = scope === 'All' ? 'all products' : scope === 'Product' ? field('ProductId').selectedOptions[0]?.textContent : field('CategoryId').selectedOptions[0]?.textContent;
        const minimum = field('MinimumTotal').value;
        form.querySelector('[data-coupon-preview]').textContent = `${field('Value').value || '0'} ${unit} off ${target || 'the selected items'}.${minimum && !/^0([.,]0*)?$/.test(minimum) ? ` Minimum spend: ${minimum} ${field('MinimumCurrency').value}.` : ' No minimum spend.'}`;
    };
    form.addEventListener('input', update); form.addEventListener('change', update); update();
}
for (const input of document.querySelectorAll('[data-choice-search]')) {
    let timer, controller;
    input.addEventListener('input', () => {
        clearTimeout(timer);
        timer = setTimeout(async () => {
            controller?.abort(); controller = new AbortController();
            try {
                const response = await fetch(input.dataset.choiceUrl + '?q=' + encodeURIComponent(input.value.slice(0, 100)), { signal: controller.signal, credentials: 'same-origin' });
                if (!response.ok) return;
                const options = await response.json(), select = document.getElementById(input.dataset.choiceSearch);
                const selected = Array.from(select.selectedOptions).filter(x=>x.value).map(x=>x.cloneNode(true));
                select.replaceChildren();
                if(!select.multiple)select.add(new Option('Choose a product', ''));
                for(const item of selected)if(!options.some(x=>String(x.id)===item.value))select.append(item);
                for (const item of options) select.add(new Option(item.name, String(item.id)));
                for(const option of select.options)option.selected=selected.some(x=>x.value===option.value);
            } catch { /* Keep the current named choices if search is interrupted. */ }
        }, 200);
    });
}
for(const form of document.querySelectorAll('[data-plan-expiry]')) {
    const choice=form.querySelector('select[name="NoExpiry"]'),days=form.querySelector('[data-plan-days]'),input=days.querySelector('input');
    const update=()=>{days.hidden=choice.value==='true';input.disabled=days.hidden;input.required=!days.hidden;};
    choice.addEventListener('change',update);update();
}
// Selecting a currency commits it immediately; the returned server selection reflects validation.
for (const select of document.querySelectorAll('[data-currency-select]')) {
    select.addEventListener('change', () => select.form.requestSubmit());
}
