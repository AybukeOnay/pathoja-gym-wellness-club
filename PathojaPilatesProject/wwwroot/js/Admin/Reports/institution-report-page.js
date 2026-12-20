document.addEventListener("DOMContentLoaded", () => {
    const form = document.querySelector("[data-institution-filter]");
    if (!form) return;
    const submit = () => { if (form.checkValidity()) form.requestSubmit(); };
    if (window.jQuery?.fn.select2) {
        window.jQuery(form).find("select").select2({ width: "100%", language: { noResults: () => "Kayıt bulunamadı." } }).on("change.institution", submit);
    } else form.querySelectorAll("select").forEach(select => select.addEventListener("change", submit));
    form.querySelectorAll('input[type="month"],input[type="date"]').forEach(input=>input.addEventListener("change",submit));
});

document.addEventListener('DOMContentLoaded',()=>{
 const root=document.querySelector('[data-period-picker]');if(!root)return;
 const form=root.closest('form'),trigger=root.querySelector('.period-trigger'),panel=root.querySelector('.institution-calendar'),yearInput=root.querySelector('input[type=number]'),months=root.querySelector('.period-months'),days=root.querySelector('.period-days');
 const initial=(root.dataset.date||new Date().toLocaleDateString('sv-SE')).split('-').map(Number);let year=initial[0],month=initial[1]-1;const names=['Ocak','Şubat','Mart','Nisan','Mayıs','Haziran','Temmuz','Ağustos','Eylül','Ekim','Kasım','Aralık'];
 function close(){panel.hidden=true;trigger.setAttribute('aria-expanded','false');}
 function select(day){if(year<1900||year>2100)return;const ym=year+'-'+String(month+1).padStart(2,'0');form.elements.month.value=ym;form.elements.date.value=day?ym+'-'+String(day).padStart(2,'0'):'';form.elements.daily.value=day?'true':'false';close();form.requestSubmit();}
 function render(){months.replaceChildren();days.replaceChildren();yearInput.value=year;names.forEach((name,i)=>{const b=document.createElement('button');b.type='button';b.textContent=name;b.className=i===month?'is-selected':'';b.addEventListener('click',()=>{month=i;select(null);});months.append(b);});root.querySelector('.period-day-heading').textContent=names[month]+' '+year;['Pt','Sa','Ça','Pe','Cu','Ct','Pa'].forEach(n=>{const s=document.createElement('span');s.textContent=n;days.append(s);});const offset=(new Date(year,month,1).getDay()+6)%7;for(let n=0;n<offset;n++)days.append(document.createElement('span'));for(let d=1;d<=new Date(year,month+1,0).getDate();d++){const b=document.createElement('button');b.type='button';b.textContent=d;b.setAttribute('aria-label',d+' '+names[month]+' '+year);if(root.dataset.daily==='true'&&d===initial[2]&&month===initial[1]-1&&year===initial[0])b.className='is-selected';b.addEventListener('click',()=>select(d));days.append(b);}}
 trigger.addEventListener('click',()=>{panel.hidden=!panel.hidden;trigger.setAttribute('aria-expanded',String(!panel.hidden));if(!panel.hidden)render();});
 root.querySelectorAll('[data-year-step]').forEach(b=>b.addEventListener('click',()=>{year=Math.max(1900,Math.min(2100,year+Number(b.dataset.yearStep)));render();}));yearInput.addEventListener('change',()=>{if(yearInput.checkValidity()){year=Number(yearInput.value);render();}});
 document.addEventListener('click',e=>{if(!root.contains(e.target))close();});document.addEventListener('keydown',e=>{if(e.key==='Escape'&&!panel.hidden){close();trigger.focus();}});
});
