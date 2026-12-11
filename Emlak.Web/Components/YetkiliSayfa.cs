using Microsoft.AspNetCore.Components;

namespace Emlak.Web.Components;

// Rol değişince kendini yenileyen sayfaların ortak atası (kalıtım).
public abstract class YetkiliSayfa : ComponentBase, IDisposable
{
    [Inject] protected Oturum Oturum { get; set; } = default!;

    protected override void OnInitialized() => Oturum.Degisti += Yenilen;

    public void Dispose() => Oturum.Degisti -= Yenilen;

    private void Yenilen() => InvokeAsync(StateHasChanged);
}
