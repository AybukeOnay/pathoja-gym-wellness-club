document.addEventListener('DOMContentLoaded',()=>{
 const normalize=p=>p.replace(/\/Index\/?$/i,'').replace(/\/$/,'').toLowerCase();
 const scope='pathoja:list:'+document.body.dataset.listUser+':';
 const safe=value=>{try{const u=new URL(value,location.origin);return u.origin===location.origin&&u.pathname.startsWith('/')?u:null;}catch{return null;}};
 const context=document.querySelector('[data-list-context]');let currentReturn=null;
 if(context){const u=new URL(location.href);u.searchParams.delete('ListReturnUrl');if(Number(context.dataset.listPage)>1||u.searchParams.has('page'))u.searchParams.set('page',context.dataset.listPage);currentReturn=u.pathname+u.search;try{sessionStorage.setItem(scope+normalize(u.pathname),currentReturn);}catch{}}
 const supplied=safe(new URL(location.href).searchParams.get('ListReturnUrl')||'');const carried=new URL(location.href).searchParams.has('ListReturnUrl')&&supplied?supplied.pathname+supplied.search:null;
 function decorate(link){if(!link.href||link.target==='_blank'||link.hasAttribute('download'))return;const u=safe(link.href);if(!u)return;const back=link.matches('[class*=back],[class*=cancel]')||/dön|vazgeç/i.test(link.textContent);if(back){try{const previous=safe(sessionStorage.getItem(scope+normalize(u.pathname)));if(previous&&normalize(previous.pathname)===normalize(u.pathname)){link.href=previous.pathname+previous.search;return;}}catch{}}
 if(currentReturn&&normalize(u.pathname)!==normalize(location.pathname)&&!link.closest('#side-menu')){u.searchParams.set('ListReturnUrl',currentReturn);link.href=u.pathname+u.search+u.hash;}}
 document.querySelectorAll('a[href]').forEach(decorate);document.addEventListener('click',e=>{const a=e.target.closest('a[href]');if(a)decorate(a);},true);
 document.addEventListener('submit',e=>{const f=e.target;if(!(f instanceof HTMLFormElement)||f.method.toLowerCase()!=='post')return;const value=currentReturn||carried;if(!value)return;let field=f.querySelector('input[name=ListReturnUrl]');if(!field){field=document.createElement('input');field.type='hidden';field.name='ListReturnUrl';f.append(field);}field.value=value;},true);
 window.addEventListener('pageshow',()=>{document.querySelectorAll('a[href]').forEach(decorate);});
});
