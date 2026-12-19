using DevExpress.Utils;
using DevExpress.XtraEditors;
using DevExpress.XtraEditors.Controls;
using DevExpress.XtraEditors.DXErrorProvider;
using DevExpress.XtraLayout;
using DevExpress.XtraLayout.Utils;

namespace Emlak.Masaustu.Formlar;

/// <summary>
/// Birkaç alanlı ekleme pencereleri için ortak iskelet: alanlar alt alta, altta Kaydet/Vazgeç.
/// Alt sınıf alanlarını <see cref="Alan"/> ile ekler, <see cref="Kaydet"/>'i kendisi yazar.
/// </summary>
public abstract class KisaForm : XtraForm
{
    protected readonly DXErrorProvider Hatalar = new();
    private readonly LayoutControl _yerlesim = new() { Dock = DockStyle.Fill };

    protected KisaForm(string baslik, string kaydetYazisi, int yukseklik)
    {
        Text = baslik;
        Icon = Gorunum.Ikon();
        ClientSize = new Size(460, yukseklik);
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = MinimizeBox = false;
        StartPosition = FormStartPosition.CenterParent;

        _yerlesim.Root.Padding = new DevExpress.XtraLayout.Utils.Padding(16);
        Controls.Add(_yerlesim);

        var alt = new PanelControl { Dock = DockStyle.Bottom, Height = 60, BorderStyle = BorderStyles.NoBorder };
        var kaydet = new SimpleButton { Text = kaydetYazisi, Size = new Size(120, 36) };
        kaydet.Appearance.BackColor = Gorunum.Mor;
        kaydet.Appearance.ForeColor = Color.White;
        kaydet.Appearance.Options.UseBackColor = kaydet.Appearance.Options.UseForeColor = true;
        var vazgec = new SimpleButton { Text = "Vazgeç", Size = new Size(100, 36), DialogResult = DialogResult.Cancel };
        alt.Controls.AddRange([kaydet, vazgec]);
        alt.Resize += (_, _) =>
        {
            kaydet.Location = new Point(alt.Width - kaydet.Width - 16, 12);
            vazgec.Location = new Point(kaydet.Left - vazgec.Width - 8, 12);
        };
        kaydet.Click += (_, _) =>
        {
            Hatalar.ClearErrors();
            try
            {
                if (Kaydet()) DialogResult = DialogResult.OK;
            }
            catch (Exception e) when (e is ArgumentException or InvalidOperationException or UnauthorizedAccessException)
            {
                XtraMessageBox.Show(this, e.Message, "Kaydedilemedi", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        };
        AcceptButton = kaydet;
        CancelButton = vazgec;
        Controls.Add(alt);
        Load += (_, _) => _yerlesim.Root.AddItem(new EmptySpaceItem());
    }

    /// <summary>Formu kaydeder. Eksik alan varsa <see cref="Hata"/> ile işaretleyip false döndürür.</summary>
    protected abstract bool Kaydet();

    protected void Alan(Control kontrol, string etiket)
    {
        var oge = _yerlesim.Root.AddItem(etiket, kontrol);
        oge.TextLocation = Locations.Top;
    }

    protected void Hata(Control kontrol, string mesaj) => Hatalar.SetError(kontrol, mesaj, ErrorType.Critical);

    protected static ComboBoxEdit Liste(params object[] secenekler)
    {
        var c = new ComboBoxEdit();
        c.Properties.Items.AddRange(secenekler);
        c.Properties.TextEditStyle = TextEditStyles.DisableTextEditor;   // yalnızca listeden seçilir
        c.Properties.DropDownRows = 12;
        return c;
    }
}
