using Content.Client.Stylesheets;
using Robust.Client.Graphics;
using Robust.Client.ResourceManagement;
using Robust.Client.UserInterface;
using Robust.Client.UserInterface.Controls;
using Robust.Shared.IoC;
using static Content.Client.Stylesheets.StylesheetHelpers;

namespace Content.Maid.Client.Launcher;

[CommonSheetlet]
public sealed class MaidPanelSheetlet : Sheetlet<PalettedStylesheet>
{
    /// <summary>Tiled textured panel, used by the connecting screen bar.</summary>
    public const string TexturedBackground = "MaidTexturedBackground";

    private const string TexturedBackgroundPath = "/Textures/_Maid/Interface/Launcher/textured_background.png";

    public override StyleRule[] GetRules(PalettedStylesheet sheet, object config)
    {
        var texture = IoCManager.Resolve<IResourceCache>().GetResource<TextureResource>(TexturedBackgroundPath).Texture;
        var box = new StyleBoxTexture
        {
            Texture = texture,
            Mode = StyleBoxTexture.StretchMode.Tile,
        };
        box.SetPatchMargin(StyleBox.Margin.All, 6);
        box.SetExpandMargin(StyleBox.Margin.All, -2);

        return
        [
            E<PanelContainer>().Class(TexturedBackground).Panel(box),
        ];
    }
}
