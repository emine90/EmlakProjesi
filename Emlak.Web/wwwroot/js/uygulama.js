// Telefona "uygulama olarak yükle" desteği.
if ('serviceWorker' in navigator) {
    window.addEventListener('load', () => navigator.serviceWorker.register('/sw.js').catch(() => { }));
}

let yuklemeIstegi = null;
window.addEventListener('beforeinstallprompt', e => {
    e.preventDefault();
    yuklemeIstegi = e;
    document.getElementById('uygulama-yukle')?.removeAttribute('hidden');
});
window.addEventListener('appinstalled', () => document.getElementById('uygulama-yukle')?.setAttribute('hidden', ''));

document.addEventListener('click', async e => {
    const dugme = e.target.closest('#uygulama-yukle');
    if (!dugme || !yuklemeIstegi) return;
    yuklemeIstegi.prompt();
    await yuklemeIstegi.userChoice;
    yuklemeIstegi = null;
    dugme.setAttribute('hidden', '');
});
