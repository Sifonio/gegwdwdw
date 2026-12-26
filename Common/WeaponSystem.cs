using Microsoft.Xna.Framework.Graphics;
using ReLogic.Content;
using Terraria;
using Terraria.ID;
using Terraria.Localization;
using Terraria.ModLoader;
using gegwdwdw.Animation;
using gegwdwdw.Content.Items.Weapons;

namespace gegwdwdw.Common;

public sealed class WeaponSystem : ModSystem
{
    internal int Metals { get; private set; }
    internal int Remains { get; private set; }
    private readonly Asset<Texture2D>[] items = new Asset<Texture2D>[4];
    private readonly Asset<Texture2D>[] masks = new Asset<Texture2D>[4];
    private readonly int[] ids = new int[4];

    public override void AddRecipeGroups()
    {
        Metals = Group("Metals", ItemID.CopperBar, ItemID.TinBar);
        Remains = Group("Remains", ItemID.RottenChunk, ItemID.Vertebrae);
    }

    private int Group(string name, params int[] choices)
    {
        return RecipeGroup.RegisterGroup($"{Mod.Name}:{name}", new RecipeGroup(
            () => Language.GetTextValue($"Mods.{Mod.Name}.RecipeGroups.{name}"), choices));
    }

    public override void PostSetupContent()
    {
        Register<DimSoulBlade>();
        Register<BoneScratchers>();
        Register<RustedStiletto>();
        Register<WoodenScythe>();
    }

    private void Register<T>() where T : EchoWeapon
    {
        var item = ModContent.GetInstance<T>();
        int index = (int)item.Kind;
        ids[index] = item.Type;
        if (Main.dedServ)
            return;
        string folder = item.Texture.Substring(0, item.Texture.LastIndexOf('/'));
        items[index] = ModContent.Request<Texture2D>(item.Texture, AssetRequestMode.ImmediateLoad);
        masks[index] = ModContent.Request<Texture2D>($"{folder}/GlowMasks/{item.Name}_Glow", AssetRequestMode.ImmediateLoad);
    }

    internal int Id(WeaponKind kind) => ids[(int)kind];
    internal Texture2D Sprite(WeaponKind kind) => items[(int)kind].Value;
    internal Texture2D Glow(WeaponKind kind) => masks[(int)kind].Value;
}
