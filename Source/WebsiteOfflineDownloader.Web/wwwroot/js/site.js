document.querySelector('.delete')?.addEventListener('submit',e=>{
 if(!confirm('Xóa vĩnh viễn bản lưu này và tất cả tệp bên trong?')) e.preventDefault();
});
const panel=document.querySelector('#poll');
async function refresh(){
 try{
  const response=await fetch(panel.dataset.url,{cache:'no-store'});
  if(!response.ok) throw Error();
  const job=await response.json();
  panel.querySelector('b').textContent=job.status+' · '+Math.floor(job.percent)+'% (ước tính)';
  panel.querySelector('progress').value=job.percent;
  panel.querySelector('p').textContent=job.pages+'/'+job.found+' trang · '+job.files+' tệp · '+job.bytes+' byte · '+job.duplicates+' trùng · '+job.errors+' lỗi';
  panel.querySelector('small').textContent=[job.css+' CSS · '+job.js+' JS · '+job.images+' ảnh', job.current, job.latest].filter(Boolean).join(' — ');
  if(!job.active){location.replace(job.details);return;}
 }catch{panel.querySelector('small').textContent='Chưa nhận được dữ liệu. Đang thử lại…';}
 setTimeout(refresh,1500);
}
if(panel) refresh();
