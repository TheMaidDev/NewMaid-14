using Robust.Client.Graphics;
using Robust.Client.UserInterface;
using Robust.Shared.IoC;
using Robust.Shared.Prototypes;

namespace Content.Maid.Client.Launcher;

/// <summary>
/// Fills its whole area with a shader, drawn over a white texture with UV 0..1 across the control.
/// </summary>
public sealed partial class ShaderBackground : Control
{
    [Dependency] private IPrototypeManager _proto = default!;

    private ShaderInstance? _shader;
    private ProtoId<ShaderPrototype>? _shaderId;

    public ShaderBackground()
    {
        IoCManager.InjectDependencies(this);
    }

    public ProtoId<ShaderPrototype>? Shader
    {
        get => _shaderId;
        set
        {
            if (_shaderId == value)
                return;

            _shaderId = value;
            _shader = value is { } id ? _proto.Index(id).Instance() : null;
        }
    }

    protected override void Draw(DrawingHandleScreen handle)
    {
        base.Draw(handle);

        if (_shader == null)
            return;

        handle.UseShader(_shader);
        handle.DrawTextureRect(Texture.White, PixelSizeBox);
        handle.UseShader(null);
    }
}
