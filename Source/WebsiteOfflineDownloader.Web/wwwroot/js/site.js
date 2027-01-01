const guide=document.querySelector('#guide');
document.querySelectorAll('a[href="#guide"]').forEach(link=>link.onclick=e=>{
    e.preventDefault();
    guide.showModal();
});
document.querySelectorAll('time').forEach(el=>{
    el.textContent=new Date(el.dateTime).toLocaleString('vi-VN',{dateStyle:'short',timeStyle:'short'});
});
const expand=document.querySelector('#expand');
function resizePreview(){
    const large=document.body.classList.toggle('large');
    expand.querySelector('span').textContent=large?'Thu nhỏ':'Phóng to';
    expand.setAttribute('aria-pressed',String(large));
}
expand?.addEventListener('click',resizePreview);
document.addEventListener('keydown',e=>{
    if(e.key==='Escape' && document.body.classList.contains('large'))resizePreview();
});
document.querySelector('.delete')?.addEventListener('submit',e=>{
    if(!confirm('Xóa vĩnh viễn bản lưu này và tất cả tệp bên trong?')) e.preventDefault();
});
const panel=document.querySelector('#poll');
async function refresh(){
    try{
        const response=await fetch(panel.dataset.url,{cache:'no-store'});
        if(response.status===404){ location.replace('/Home/Library');return; }
        if(!response.ok)throw Error();
        const job=await response.json();
        if(!job.active){location.replace(job.details);return;}
        const badge=document.querySelector('.tag');
        badge.textContent=job.status==='Running'?'Đang tải':'Chờ tải';
        panel.querySelector('b').textContent=Math.floor(job.percent)+'% (ước tính)';
        panel.querySelector('progress').value=job.percent;
        panel.querySelector('p').textContent=job.pages+'/'+job.found+' trang · '+job.files+' tệp · '+job.bytes.toLocaleString('vi-VN')+' byte · '+job.duplicates+' trùng · '+job.errors+' lỗi';
        panel.querySelector('small').textContent=[job.css+' CSS · '+job.js+' JS · '+job.images+' ảnh',job.current,job.latest].filter(Boolean).join(' — ');
    }catch{panel.querySelector('small').textContent='Chưa nhận được dữ liệu. Đang thử lại…';}
    setTimeout(refresh,1500);
}
if(panel) refresh();
