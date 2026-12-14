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
    // Browser language can be English (UK) in Lithuania. A regional time-zone hint
    // refines Automatic without geolocation or modifying a populated cart.
    const zoneInput=select.form.querySelector('[data-browser-zone]');
    let zone;try{zone=Intl.DateTimeFormat().resolvedOptions().timeZone;}catch{}
    if(zoneInput && zone && zoneInput.value!==zone && select.value==='auto'){
        const data=new FormData(select.form);data.set('browserTimeZone',zone);data.set('detectOnly','true');
        fetch(select.form.action,{method:'POST',credentials:'same-origin',body:data}).then(response=>{
            if(response.status===204 && select.value==='auto' && !document.querySelector('[data-prevent-repeat][data-submitting="true"]'))location.reload();
        }).catch(()=>{}); // Without the hint, the server's locale fallback remains usable.
    }
}

// Preview arithmetic mirrors Money.Cents: decimal minor units, midpoint away from zero.
function convertedPreview(base,rate){
 if(!/^\d+(?:\.\d{0,2})?$/.test(base??'') || !/^\d+(?:\.\d+)?$/.test(rate??''))return null;
 const [whole,fraction='']=base.split('.'),[rateWhole,rateFraction='']=rate.split('.');
 const amount=BigInt(whole)*100n+BigInt(fraction.padEnd(2,'0')),numerator=amount*BigInt(rateWhole+rateFraction),divisor=10n**BigInt(rateFraction.length);
 const minor=(numerator+divisor/2n)/divisor;return `${minor/100n}.${String(minor%100n).padStart(2,'0')}`;
}
for(const editor of document.querySelectorAll('[data-price-editor]')){
 const form=editor.closest('form');
 const update=()=>{const eur=editor.querySelector('[data-code="EUR"]'),base=form.querySelector('[data-eur-base]')?.value??(eur?.querySelector('[data-price-mode]').value==='Manual'?eur.querySelector('[data-price-amount]').value:null);
 for(const row of editor.querySelectorAll('[data-price-row]')){const mode=row.querySelector('[data-price-mode]').value,manual=row.querySelector('[data-manual-price]');manual.hidden=mode!=='Manual';manual.querySelector('input').disabled=mode!=='Manual';row.querySelector('[data-rate-date]').hidden=mode!=='Automatic';
 const value=convertedPreview(base,editor.dataset[row.dataset.code.toLowerCase()]);row.querySelector('[data-auto-preview]').textContent=mode==='Automatic'?(value!==null?`Converted preview: ${value} ${row.dataset.code}`:'Automatic conversion needs an EUR base price and current ECB rates.') : '';}}
 form.addEventListener('input',update);form.addEventListener('change',update);update();
}
// Progressive enhancement: the native select remains usable when JavaScript is unavailable.
for(const select of document.querySelectorAll('select[data-product-selector]')){
 const wrapper=document.createElement('div');wrapper.className='product-combobox';select.before(wrapper);wrapper.append(select);
 const button=document.createElement('button');button.type='button';button.className='form-select product-select-button';button.setAttribute('aria-haspopup','listbox');
 const label=document.querySelector(`label[for="${select.id}"]`);if(label){label.id||=`${select.id}Label`;button.setAttribute('aria-labelledby',label.id+` ${select.id}Selected`);}button.id=select.id+'Selected';
 const panel=document.createElement('div');panel.className='product-select-panel';panel.hidden=true;panel.id=select.id+'Popup';
 const search=document.createElement('input');search.type='search';search.className='form-control';search.placeholder='Search products';search.setAttribute('aria-label','Search products');search.setAttribute('role','combobox');search.setAttribute('aria-autocomplete','list');search.setAttribute('aria-expanded','false');
 const list=document.createElement('div');list.id=select.id+'Options';list.setAttribute('role','listbox');search.setAttribute('aria-controls',list.id);button.setAttribute('aria-controls',list.id);
 const status=document.createElement('p');status.setAttribute('role','status');status.className='help-label';
 panel.append(search,status,list);wrapper.append(button,panel);select.hidden=true;let options=[],active=-1,timer,request,sequence=0;
 const title=()=>{button.textContent=select.selectedOptions[0]?.textContent||'Choose a product';button.disabled=select.disabled;};title();
 const close=(focus=true)=>{panel.hidden=true;button.setAttribute('aria-expanded','false');search.setAttribute('aria-expanded','false');request?.abort();sequence++;if(focus)button.focus();};
 const highlight=index=>{const children=[...list.children];active=Math.max(0,Math.min(index,children.length-1));children.forEach((item,i)=>{item.classList.toggle('highlighted',i===active);});if(children[active]){search.setAttribute('aria-activedescendant',children[active].id);children[active].scrollIntoView({block:'nearest'});}else search.removeAttribute('aria-activedescendant');};
 const commit=option=>{if(![...select.options].some(x=>x.value===option.value))select.add(new Option(option.label,option.value));select.value=option.value;title();select.dispatchEvent(new Event('change',{bubbles:true}));close();};
 const render=items=>{options=items;list.replaceChildren();active=-1;search.removeAttribute('aria-activedescendant');for(const [i,option]of items.entries()){const item=document.createElement('div');item.id=list.id+'-'+i;item.setAttribute('role','option');item.setAttribute('aria-selected',String(option.value===select.value));item.textContent=option.label;item.addEventListener('pointerdown',e=>e.preventDefault());item.addEventListener('click',()=>commit(option));list.append(item);}};
 const load=async()=>{request?.abort();request=new AbortController();const version=++sequence;status.textContent='Loading products…';list.setAttribute('aria-busy','true');try{
 const response=await fetch('/admin/options/products?q='+encodeURIComponent(search.value.slice(0,100)),{credentials:'same-origin',signal:request.signal,headers:{Accept:'application/json'}});if(!response.ok)throw Error();const rows=await response.json();if(version!==sequence)return;
 const items=rows.map(x=>({value:String(x.id),label:x.name}));const empty=select.querySelector('option[value=""]');if(empty)items.unshift({value:'',label:empty.textContent});
 const selected=select.selectedOptions[0];if(selected?.value && !items.some(x=>x.value===selected.value))items.unshift({value:selected.value,label:selected.textContent});
 render(items);status.textContent=rows.length===0?'No matching products. Your selection is unchanged.':'';
 }catch(error){if(error.name!=='AbortError' && version===sequence){render([...select.options].map(x=>({value:x.value,label:x.textContent})));status.textContent='Products could not be loaded. Existing choices are available; type to retry.';}}finally{if(version===sequence)list.removeAttribute('aria-busy');}};
 const open=()=>{if(select.disabled)return;panel.hidden=false;button.setAttribute('aria-expanded','true');search.setAttribute('aria-expanded','true');search.value='';search.focus();render([...select.options].map(x=>({value:x.value,label:x.textContent})));load();};
 button.addEventListener('click',()=>panel.hidden?open():close());button.addEventListener('keydown',e=>{if(e.key==='ArrowDown'){e.preventDefault();open();}});
 search.addEventListener('input',()=>{clearTimeout(timer);timer=setTimeout(load,200);});search.addEventListener('keydown',e=>{if(['ArrowDown','ArrowUp','Home','End'].includes(e.key)){e.preventDefault();highlight(e.key==='Home'?0:e.key==='End'?options.length-1:active+(e.key==='ArrowDown'?1:-1));}else if(e.key==='Enter'){e.preventDefault();if(active>=0 && options[active])commit(options[active]);}else if(e.key==='Escape'){e.preventDefault();close();}});
 wrapper.addEventListener('focusout',()=>setTimeout(()=>{if(!wrapper.contains(document.activeElement))close(false);},0));document.addEventListener('pointerdown',e=>{if(!wrapper.contains(e.target))close(false);});select.addEventListener('change',title);new MutationObserver(title).observe(select,{attributes:true,attributeFilter:['disabled']});
}
for(const form of document.querySelectorAll('[data-media-upload]')){
 const input=form.querySelector('[data-local-media]'),preview=form.querySelector('[data-local-preview]');let objectUrl;
 input.addEventListener('change',()=>{if(objectUrl)URL.revokeObjectURL(objectUrl);preview.replaceChildren();const file=input.files[0];if(!file)return;objectUrl=URL.createObjectURL(file);const node=document.createElement(file.type.startsWith('video/')?'video':'img');node.src=objectUrl;node.className='local-media-preview';if(node.tagName==='VIDEO'){node.controls=true;node.playsInline=true;node.preload='metadata';}else node.alt='Selected media preview';preview.append(node);});
 form.addEventListener('submit',event=>{if(!form.checkValidity())return;event.preventDefault();const progress=form.querySelector('progress'),status=form.querySelector('[data-upload-status]'),button=form.querySelector('button[type="submit"],button.btn-primary');button.disabled=true;progress.hidden=false;status.textContent='Uploading…';const request=new XMLHttpRequest();request.open('POST',form.action);request.upload.addEventListener('progress',e=>{if(e.lengthComputable){progress.value=Math.round(e.loaded/e.total*100);status.textContent=`Uploaded ${progress.value}% · validating and saving…`;}});request.onload=()=>{if(request.status>=200 && request.status<300){if(request.responseURL && !request.responseURL.endsWith('/media')){location.assign(request.responseURL);return;}document.open();document.write(request.responseText);document.close();}else{status.textContent=request.status===413?'This file exceeds the request size limit.':'The upload could not be saved. Check the file and try again.';button.disabled=false;}};request.onerror=()=>{status.textContent='Upload failed. Your entered details are preserved; try again.';button.disabled=false;};request.send(new FormData(form));});
}
for(const image of document.querySelectorAll('[data-media-fallback]'))image.addEventListener('error',()=>{image.src='/images/product-cover.svg';const panel=image.closest('.preview-panel');if(panel)panel.querySelector('.media-error').hidden=false;},{once:true});
for(const gallery of document.querySelectorAll('[data-product-gallery]')){
 const tabs=[...gallery.querySelectorAll('[data-gallery-tab]')];
 const stop=panel=>{for(const video of panel.querySelectorAll('video'))video.pause();for(const image of panel.querySelectorAll('[data-animation-image]'))image.src=image.dataset.poster;for(const button of panel.querySelectorAll('[data-animation-src]')){button.textContent='Play animation';button.setAttribute('aria-pressed','false');}};
 const activate=index=>{tabs.forEach((tab,i)=>{const selected=i===index,panel=document.getElementById(tab.getAttribute('aria-controls'));tab.setAttribute('aria-selected',String(selected));tab.tabIndex=selected?0:-1;panel.hidden=!selected;if(!selected)stop(panel);else for(const video of panel.querySelectorAll('[data-gallery-video]'))if(!video.src)video.src=video.dataset.src;});};
 tabs.forEach((tab,i)=>{tab.addEventListener('click',()=>activate(i));tab.addEventListener('keydown',e=>{if(['ArrowLeft','ArrowRight','Home','End'].includes(e.key)){e.preventDefault();const next=e.key==='Home'?0:e.key==='End'?tabs.length-1:(i+(e.key==='ArrowRight'?1:-1)+tabs.length)%tabs.length;activate(next);tabs[next].focus();}});});
 for(const button of gallery.querySelectorAll('[data-animation-src]'))button.addEventListener('click',()=>{const image=button.closest('.preview-panel').querySelector('[data-animation-image]'),play=button.getAttribute('aria-pressed')!=='true';image.src=play?button.dataset.animationSrc:image.dataset.poster;button.setAttribute('aria-pressed',String(play));button.textContent=play?'Stop animation':'Play animation';});
 const motion=matchMedia('(prefers-reduced-motion: reduce)');motion.addEventListener('change',()=>{if(motion.matches)for(const panel of gallery.querySelectorAll('.preview-panel'))stop(panel);});
 for(const video of gallery.querySelectorAll('video'))video.addEventListener('error',()=>video.closest('.preview-panel').querySelector('.media-error').hidden=false);activate(0);
}
