document.addEventListener("DOMContentLoaded",()=>{
    const form=document.getElementById("report-filter"),month=document.getElementById("report-month");
    month?.addEventListener("change",()=>{if(month.validity.valid&&month.value)form.requestSubmit();});
});
