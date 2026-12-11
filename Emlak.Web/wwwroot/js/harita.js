// Ekrandaki tıklama noktasını SVG haritasının kendi koordinatına çevirir.
export function nokta(katman, x, y) {
    const m = katman.getScreenCTM();
    if (!m) return null;
    const p = new DOMPoint(x, y).matrixTransform(m.inverse());
    return [p.x, p.y];
}
