let harita, igne;

export function kur(kutu, dotnet) {
    igne = null;
    harita = L.map(kutu).setView([39, 35], 6);
    L.tileLayer('https://tile.openstreetmap.org/{z}/{x}/{y}.png', {
        maxZoom: 19, attribution: '&copy; OpenStreetMap katkıda bulunanlar'
    }).addTo(harita);
    harita.on('click', e => {
        const nokta = e.latlng.wrap();
        if (igne) igne.setLatLng(nokta);
        else igne = L.circleMarker(nokta, { radius: 10, color: '#fff', weight: 3, fillColor: '#1F443A', fillOpacity: 1 }).addTo(harita);
        dotnet.invokeMethodAsync('KonumSec', nokta.lat, nokta.lng);
    });
}

export function temizle() {
    igne?.remove();
    igne = null;
}
