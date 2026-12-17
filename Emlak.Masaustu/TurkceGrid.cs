using DevExpress.XtraGrid.Localization;

namespace Emlak.Masaustu;

/// <summary>
/// DevExpress tablosunda İngilizce kalan birkaç yazıyı Türkçeleştirir.
/// GridLocalizer'dan kalıtım alıp GetLocalizedString'i ezer (override).
/// </summary>
internal sealed class TurkceGrid : GridLocalizer
{
    public override string GetLocalizedString(GridStringId id) => id switch
    {
        GridStringId.FindControlFindButton => "Bul",
        GridStringId.FindControlClearButton => "Temizle",
        GridStringId.GridGroupPanelText => "Gruplamak için bir sütun başlığını buraya sürükleyin",
        _ => base.GetLocalizedString(id)
    };
}
