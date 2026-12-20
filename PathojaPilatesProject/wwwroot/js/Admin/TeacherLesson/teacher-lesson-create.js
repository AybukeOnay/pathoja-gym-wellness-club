document.addEventListener("DOMContentLoaded",()=>{
    const form=document.querySelector("[data-lesson-form]");if(!form)return;
    const submit=form.querySelector('[type="submit"]'),initialDisabled=submit.disabled,label=submit.textContent;
    const assignment=form.querySelector('[name="Lesson.CategoryBranchId"]'),pack=form.querySelector('[data-package-select]');
    const attended=form.querySelector('[data-attended-packages]'),absent=form.querySelector('[data-absent-packages]'),reason=form.querySelector('[name="Lesson.ExceptionReason"]');
    const start=form.querySelector('[name="Lesson.StartTime"]'),changeReason=form.querySelector('[data-change-reason]');
    const data=JSON.parse(form.querySelector('[data-lesson-package-options]').textContent);let sending=false,baseline;
    const ids=select=>Array.from(select.selectedOptions).map(o=>Number(o.value));
    const current=()=>data.packages.find(p=>String(p.id)===pack.value);
    const refresh=select=>{if(window.jQuery?.fn.select2)window.jQuery(select).trigger("change.select2");};
    const signature=()=>JSON.stringify(Array.from(new FormData(form)).filter(([k])=>!["__RequestVerificationToken","Lesson.ChangeReason","Lesson.Revision","Lesson.Id"].includes(k)).sort());
    function fill(select,options,selected){select.replaceChildren();options.forEach(o=>select.add(new Option(o.text,String(o.id),false,selected.includes(o.id))));refresh(select);}
    function members(keep=true){const p=current(),a=keep?ids(attended):[],b=keep?ids(absent):[];const pool=p?data.memberPackages.filter(m=>m.key===p.key):[];fill(attended,pool,a);fill(absent,pool.filter(m=>!a.includes(m.id)),p?.isCancellable?[]:b);update();}
    function packages(keep=false){const old=pack.value;pack.replaceChildren(new Option("Seçiniz",""));data.packages.filter(p=>String(p.categoryBranchId)===assignment.value).forEach(p=>pack.add(new Option(p.text,String(p.id),false,keep&&String(p.id)===old)));pack.disabled=!assignment.value;refresh(pack);members(keep);}
    function update(){const p=current(),a=ids(attended),b=p?.isCancellable?[]:ids(absent);form.querySelector('[data-absent-field]').hidden=!p||p.isCancellable||p.capacity===1;absent.disabled=!p||p.isCancellable||p.capacity===1;
        form.querySelector('[data-absence-reason-field]').hidden=b.length===0;reason.disabled=b.length===0;
        const changes=form.dataset.requireChange!=="true"||form.dataset.allowResubmit==="true"||form.querySelector('.field-validation-error,.validation-summary-errors')||baseline!==signature();
        submit.disabled=initialDisabled||sending||!p||a.length<1||a.length>p.capacity||a.length+b.length<p.capacity||b.length>p.capacity||b.some(id=>a.includes(id))||b.length>0&&reason.value.trim().length<5||changeReason&&changeReason.value.trim().length<5||!changes;
        const names=values=>values.map(id=>data.memberPackages.find(m=>m.id===id)?.text||"Üye").join("; ");
        form.querySelector('[data-charge-preview]').textContent=a.length?"Onayda hak düşülecek katılanlar: "+names(a)+(b.length?" · Katılmadan hak düşülecekler: "+names(b):""):"Önce ders ve katılan üyeleri seçiniz.";
    }
    function dateBounds(){const parts=new Intl.DateTimeFormat("en-GB",{timeZone:"Europe/Istanbul",year:"numeric",month:"2-digit",day:"2-digit",hour:"2-digit",minute:"2-digit",hourCycle:"h23"}).formatToParts(new Date());const p=Object.fromEntries(parts.map(x=>[x.type,x.value]));start.max=`${p.year}-${p.month}-${p.day}T${p.hour}:${p.minute}`;if(form.dataset.teacherWindow!=="false")start.min=new Date(Date.UTC(+p.year,+p.month-1,+p.day-1)).toISOString().slice(0,10)+"T00:00";}
    function bind(select,fn){if(window.jQuery?.fn.select2)window.jQuery(select).select2({width:"100%",dropdownParent:window.jQuery(form),closeOnSelect:!select.multiple,language:{noResults:()=>"Uygun paket bulunamadı."}}).on("change.lesson",fn);else select.addEventListener("change",fn);}
    packages(true);baseline=signature();
    bind(assignment,()=>packages());bind(pack,()=>{members(false);});bind(attended,()=>{const p=current(),a=ids(attended),b=ids(absent);fill(absent,p?data.memberPackages.filter(m=>m.key===p.key&&!a.includes(m.id)):[],b);update();});bind(absent,update);
    form.addEventListener("input",()=>{start.setCustomValidity("");update();});form.addEventListener("change",update);start.addEventListener("focus",dateBounds);
    form.addEventListener("submit",event=>{dateBounds();update();if(submit.disabled){event.preventDefault();return;}if(!start.value||start.validity.rangeOverflow||start.validity.rangeUnderflow){event.preventDefault();start.setCustomValidity(!start.value?"Ders tarihini giriniz.":"Bugün veya bir önceki gün için ders girebilirsiniz.");start.reportValidity();return;}sending=true;submit.disabled=true;submit.textContent="Kaydediliyor…";});
    window.addEventListener("pageshow",()=>{sending=false;submit.textContent=label;dateBounds();update();});dateBounds();update();
});
