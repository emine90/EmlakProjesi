using DevExpress.Utils;
using DevExpress.XtraEditors;
using DevExpress.XtraGrid;
using DevExpress.XtraGrid.Columns;
using DevExpress.XtraGrid.Views.Grid;

namespace Emlak.Masaustu.Paneller;

/// <summary>
/// Bir GridControl'ü (arama kutusu, gruplama, alt toplam satırı ile) hazır kuran ortak panel.
/// Alt sınıflar yalnızca sütunları ve satırların nereden geleceğini söyler.
/// </summary>
public abstract class TabloPaneli<T> : XtraUserControl where T : class
{
    protected readonly GridControl Tablo = new() { Dock = DockStyle.Fill };
    protected readonly GridView Izgara;

    /// <summary>Seçili satır değiştiğinde (şerit düğmelerini açıp kapatmak için) tetiklenir.</summary>
    public event EventHandler? SecimDegisti;

    protected TabloPaneli(string aramaIpucu)
    {
        Izgara = new GridView(Tablo);
        Tablo.MainView = Izgara;
        Izgara.OptionsBehavior.Editable = false;
        Izgara.OptionsFind.AlwaysVisible = true;
        Izgara.OptionsFind.FindNullPrompt = aramaIpucu;
        Izgara.OptionsView.ShowGroupPanel = true;
        Izgara.OptionsView.ShowFooter = true;
        Izgara.OptionsView.ColumnAutoWidth = false;
        Izgara.OptionsSelection.EnableAppearanceFocusedCell = false;
        Izgara.RowHeight = 30;
        Izgara.FocusedRowChanged += (_, _) => SecimDegisti?.Invoke(this, EventArgs.Empty);
        Controls.Add(Tablo);
    }

    /// <summary>Tabloda gösterilecek satırlar (her yenilemede yeniden okunur).</summary>
    protected abstract IEnumerable<T> Satirlar();

    /// <summary>Satırı tanıyan değer; yenilemeden sonra aynı satırı yeniden seçmek için kullanılır.</summary>
    protected abstract object Anahtar(T satir);

    public T? Secili => Izgara.GetFocusedRow() as T;

    /// <summary>Arama ve süzme uygulanmış haliyle tabloda görünen satırlar (raporlar için).</summary>
    public List<T> GorunenSatirlar() =>
        Enumerable.Range(0, Izgara.DataRowCount).Select(i => Izgara.GetRow(i)).OfType<T>().ToList();

    public void Yenile()
    {
        var onceki = Secili is { } s ? Anahtar(s) : null;
        Tablo.DataSource = Satirlar().ToList();
        if (onceki is not null)
        {
            for (int i = 0; i < Izgara.DataRowCount; i++)
                if (Izgara.GetRow(i) is T satir && Equals(Anahtar(satir), onceki))
                {
                    Izgara.FocusedRowHandle = i;
                    break;
                }
        }
        SecimDegisti?.Invoke(this, EventArgs.Empty);
    }

    protected GridColumn Kolon(string alan, string baslik, int genislik, string? bicim = null, FormatType tur = FormatType.Numeric)
    {
        var c = Izgara.Columns.AddVisible(alan, baslik);
        c.Width = genislik;
        if (bicim is not null)
        {
            c.DisplayFormat.FormatType = tur;
            c.DisplayFormat.FormatString = bicim;
        }
        return c;
    }
}
